using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.DddSample.Domain;

namespace CoreFrameWebAPI.DddSample.Application;

/// <summary>下单入参。</summary>
public class PlaceOrderRequest
{
    /// <summary>业务单号。</summary>
    public string OrderNo { get; set; }

    /// <summary>金额。</summary>
    public decimal Amount { get; set; }

    /// <summary>币种，缺省 CNY。</summary>
    public string Currency { get; set; } = "CNY";
}

/// <summary>
/// 订单应用服务接口。Service 必须有接口，Autofac 按 AsImplementedInterfaces 注册。
/// </summary>
public interface IOrderAppService
{
    /// <summary>下单。</summary>
    Task<ResultModel> Place(PlaceOrderRequest request);

    /// <summary>支付。</summary>
    Task<ResultModel> Pay(string orderId);

    /// <summary>分页查询订单。</summary>
    Task<ResultModel> Get(BasicSearchModel searchModel);

    /// <summary>查询某订单的审计记录（验证事件处理器写了什么）。</summary>
    Task<ResultModel> GetAudit(string orderId);
}

/// <summary>
/// 订单应用服务：只负责编排「事务 + 落库 + 登记聚合根 + 提交」，
/// 业务规则和事件登记都在聚合根里，应用层不写 if/else 规则。
/// </summary>
public class OrderAppService : IOrderAppService
{
    private readonly IDbContext<Order> _orderDal;
    private readonly IDbContext<OrderAuditLog> _auditDal;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIntegrationEventPublisher _publisher;
    private readonly ILogger<OrderAppService> _logger;

    /// <summary>构造。</summary>
    public OrderAppService(
        IDbContext<Order> orderDal,
        IDbContext<OrderAuditLog> auditDal,
        IUnitOfWork unitOfWork,
        IIntegrationEventPublisher publisher,
        ILogger<OrderAppService> logger)
    {
        _orderDal = orderDal;
        _auditDal = auditDal;
        _unitOfWork = unitOfWork;
        _publisher = publisher;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ResultModel> Place(PlaceOrderRequest request)
    {
        var result = new ResultModel();

        try
        {
            // 1. 规则校验全部在聚合根内部，构造失败直接抛，事务都不开
            var order = Order.Place(request?.OrderNo, new Money(request?.Amount ?? 0m, request?.Currency ?? "CNY"));

            // 2. 开事务 → 落库 → 登记聚合根 → 提交时派发事件
            _unitOfWork.BeginTran();
            if (!await _orderDal.Insert(order))
            {
                throw new InvalidOperationException("订单写入失败");
            }

            _unitOfWork.Stage(order);
            await _unitOfWork.CommitTranAsync();

            result.Data = order;

            // 3. 跨服务事件在提交成功之后发，避免下游收到“上游最终回滚了”的事件
            await PublishIntegrationEventAsync(() => _publisher.PublishAsync(new OrderPlacedIntegrationEvent(order.Id, order.OrderNo)));
        }
        catch (Exception ex)
        {
            TryRollback();
            result.ResultCode = "10001";
            result.ResultMsg = ex.Message;
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ResultModel> Pay(string orderId)
    {
        var result = new ResultModel();

        try
        {
            var order = (await _orderDal.Query(x => x.Id == orderId)).FirstOrDefault();
            if (order is null)
            {
                result.ResultCode = "10001";
                result.ResultMsg = $"订单不存在：{orderId}";
                return result;
            }

            // 状态迁移 + 业务规则 + 事件登记，全在聚合根里完成
            order.Pay();

            _unitOfWork.BeginTran();
            await _orderDal.Update(order);
            _unitOfWork.Stage(order);

            // 提交链路：派发 OrderPaidEvent（写审计）→ 全部成功才提交 → 清空事件
            await _unitOfWork.CommitTranAsync();

            result.Data = order;

            await PublishIntegrationEventAsync(() => _publisher.PublishAsync(new OrderPaidIntegrationEvent(order.Id, order.OrderNo)));
        }
        catch (Exception ex)
        {
            TryRollback();
            result.ResultCode = "10001";
            result.ResultMsg = ex.Message;
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ResultModel> Get(BasicSearchModel searchModel)
    {
        var result = new ResultModel();
        try
        {
            var pageIndex = searchModel?.PageIndex > 0 ? searchModel.PageIndex : 1;
            var pageSize = searchModel?.PageSize > 0 ? searchModel.PageSize : 100;
            var list = await _orderDal.QueryPage(x => x.Id != null, pageIndex, pageSize);

            result.Data = new ReturnPageModel<Order>
            {
                List = list,
                Count = list.Count,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }
        catch (Exception ex)
        {
            result.ResultCode = "10001";
            result.ResultMsg = ex.Message;
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<ResultModel> GetAudit(string orderId)
    {
        var result = new ResultModel();
        try
        {
            var list = await _auditDal.Query(x => x.OrderId == orderId);
            result.Data = list.OrderBy(x => x.CrtDatetime).ToList();
        }
        catch (Exception ex)
        {
            result.ResultCode = "10001";
            result.ResultMsg = ex.Message;
        }

        return result;
    }

    /// <summary>
    /// 集成事件发布失败不影响已经提交的业务，只记日志。
    /// 需要「要么都成、要么都不成」就得换成 Outbox/CAP，而不是在这里抛异常。
    /// </summary>
    private async Task PublishIntegrationEventAsync(Func<Task> publish)
    {
        try
        {
            await publish();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "集成事件发布失败，业务数据已提交");
        }
    }

    /// <summary>提交链路内部已回滚，插入阶段异常时才需要这里兜底；重复回滚的异常忽略。</summary>
    private void TryRollback()
    {
        try
        {
            _unitOfWork.RollbackTran();
        }
        catch
        {
            // 事务可能已随 CommitTranAsync 回滚，忽略
        }
    }
}
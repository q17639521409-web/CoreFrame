using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.DddSample.Application;
using Microsoft.AspNetCore.Mvc;

namespace CoreFrameWebAPI.DddSample.WebApi;

/// <summary>
/// 订单接口。动词沿用框架约定：POST 查 / POST 增 / PUT 改 / DELETE 删。
/// </summary>
[ApiController]
[Route("api/[controller]/[action]")]
public class OrderController : ControllerBase
{
    private readonly IOrderAppService _service;

    /// <summary>构造。</summary>
    public OrderController(IOrderAppService service) => _service = service;

    /// <summary>下单：插入 → 登记 → 提交（派发 OrderPlacedEvent）。</summary>
    [HttpPost]
    public async Task<IActionResult> Place([FromBody] PlaceOrderRequest request)
        => Ok(await _service.Place(request));

    /// <summary>支付：状态迁移 → 更新 → 提交（派发 OrderPaidEvent）。</summary>
    [HttpPost]
    public async Task<IActionResult> Pay([FromQuery] string orderId)
        => Ok(await _service.Pay(orderId));

    /// <summary>分页查询订单。</summary>
    [HttpPost]
    public async Task<IActionResult> Get([FromBody] BasicSearchModel searchModel)
        => Ok(await _service.Get(searchModel));

    /// <summary>查询某订单被事件处理器写入的审计记录。</summary>
    [HttpPost]
    public async Task<IActionResult> GetAudit([FromQuery] string orderId)
        => Ok(await _service.GetAudit(orderId));

    /// <summary>演示开关：打开后支付事件的第二个处理器会失败，用来观察整笔回滚。</summary>
    [HttpPost]
    public IActionResult SetFailureDemo([FromQuery] bool enabled)
    {
        DemoSwitches.FailOnPaidHandler = enabled;
        return Ok(new ResultModel
        {
            Data = new { FailOnPaidHandler = DemoSwitches.FailOnPaidHandler }
        });
    }
}
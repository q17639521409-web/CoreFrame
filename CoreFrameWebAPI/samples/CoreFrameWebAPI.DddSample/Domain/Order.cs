using CoreFrameWebAPI.Abstractions;
using SqlSugar;

namespace CoreFrameWebAPI.DddSample.Domain;

/// <summary>
/// 订单聚合根。所有状态变化只能通过 <see cref="Place"/> / <see cref="Pay"/> 这类方法发生，
/// 属性 setter 一律私有 —— 外部改不动状态，也就不会绕过领域事件。
/// </summary>
[SugarTable("demo_order")]
public class Order : AggregateRoot<string>
{
    /// <summary>主键。</summary>
    [SugarColumn(IsPrimaryKey = true, ColumnName = "order_id")]
    public override string Id { get; set; }

    /// <summary>业务单号。</summary>
    [SugarColumn(ColumnName = "order_no")]
    public string OrderNo { get; private set; }

    /// <summary>金额（<see cref="Money"/> 按列拆开持久化）。</summary>
    [SugarColumn(ColumnName = "amount")]
    public decimal Amount { get; private set; }

    /// <summary>币种。</summary>
    [SugarColumn(ColumnName = "currency")]
    public string Currency { get; private set; }

    /// <summary>状态，取值见 <see cref="OrderStatuses"/>。</summary>
    [SugarColumn(ColumnName = "order_status")]
    public string Status { get; private set; }

    /// <summary>创建时间（只在插入时写）。</summary>
    [SugarColumn(ColumnName = "crt_datetime", IsOnlyIgnoreUpdate = true)]
    public DateTime? CrtDatetime { get; set; }

    /// <summary>修改时间（不参与插入，所以列必须可空：<c>IsOnlyIgnoreInsert</c> 要和 <c>IsNullable</c> 一起用）。</summary>
    [SugarColumn(ColumnName = "mod_datetime", IsOnlyIgnoreInsert = true, IsNullable = true)]
    public DateTime? ModDatetime { get; set; }

    /// <summary>
    /// 计算属性必须 <c>IsIgnore</c>，否则 SqlSugar 会把它当成表字段去查/写。
    /// </summary>
    [SugarColumn(IsIgnore = true)]
    public Money Total => new Money(Amount, Currency ?? "CNY");

    /// <summary>下单：生成主键、校验入参、登记领域事件。</summary>
    public static Order Place(string orderNo, Money amount)
    {
        if (string.IsNullOrWhiteSpace(orderNo))
        {
            throw new ArgumentException("单号不能为空", nameof(orderNo));
        }

        if (amount is null)
        {
            throw new ArgumentNullException(nameof(amount));
        }

        var order = new Order
        {
            Id = Guid.NewGuid().ToString("N"),
            OrderNo = orderNo.Trim(),
            Amount = amount.Amount,
            Currency = amount.Currency,
            Status = OrderStatuses.Pending,
            CrtDatetime = DateTime.Now
        };

        order.AddDomainEvent(new OrderPlacedEvent(order.Id, order.OrderNo, order.Amount, order.Currency));
        return order;
    }

    /// <summary>
    /// 支付：业务规则在聚合内部校验，通过后改状态并登记领域事件。
    /// 规则不通过时直接抛异常，事务不会开启，业务也不会落库。
    /// </summary>
    public void Pay()
    {
        if (Status == OrderStatuses.Paid)
        {
            throw new InvalidOperationException($"订单 {OrderNo} 已支付，不能重复支付");
        }

        if (Status == OrderStatuses.Cancelled)
        {
            throw new InvalidOperationException($"订单 {OrderNo} 已取消，不能支付");
        }

        Status = OrderStatuses.Paid;
        ModDatetime = DateTime.Now;
        AddDomainEvent(new OrderPaidEvent(Id, OrderNo, Amount, Currency));
    }
}
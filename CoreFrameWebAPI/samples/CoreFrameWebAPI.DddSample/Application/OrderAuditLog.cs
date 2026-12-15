using SqlSugar;

namespace CoreFrameWebAPI.DddSample.Application;

/// <summary>
/// 订单审计记录。由领域事件处理器写入，用来证明「处理器写库与业务写库在同一事务」。
/// </summary>
[SugarTable("demo_order_audit")]
public class OrderAuditLog
{
    /// <summary>主键。</summary>
    [SugarColumn(IsPrimaryKey = true, ColumnName = "log_id")]
    public string Id { get; set; }

    /// <summary>所属订单。</summary>
    [SugarColumn(ColumnName = "order_id")]
    public string OrderId { get; set; }

    /// <summary>动作，PLACED / PAID。</summary>
    [SugarColumn(ColumnName = "action")]
    public string Action { get; set; }

    /// <summary>明细。</summary>
    [SugarColumn(ColumnName = "detail")]
    public string Detail { get; set; }

    /// <summary>发生时间。</summary>
    [SugarColumn(ColumnName = "crt_datetime")]
    public DateTime? CrtDatetime { get; set; }
}
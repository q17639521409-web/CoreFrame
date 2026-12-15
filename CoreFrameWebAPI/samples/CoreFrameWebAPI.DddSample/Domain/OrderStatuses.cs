namespace CoreFrameWebAPI.DddSample.Domain;

/// <summary>
/// 订单状态取值。落库为字符串，便于直接看库定位问题。
/// </summary>
public static class OrderStatuses
{
    /// <summary>待支付。</summary>
    public const string Pending = "PENDING";

    /// <summary>已支付。</summary>
    public const string Paid = "PAID";

    /// <summary>已取消。</summary>
    public const string Cancelled = "CANCELLED";
}
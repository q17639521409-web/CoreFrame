namespace CoreFrameWebAPI.DddSample.Application;

/// <summary>
/// 演示开关。用接口把它打开，就能复现「处理器抛异常 → 整笔业务回滚」。
/// 真实项目里不会存在这种开关，这里只为了把回滚过程变得可观察。
/// </summary>
public static class DemoSwitches
{
    /// <summary>为 true 时，支付事件的第二个处理器会抛异常。</summary>
    public static volatile bool FailOnPaidHandler;
}
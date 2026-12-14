namespace CoreFrameWebAPI.AspNetCore;

/// <summary>
/// 跨服务事件路由配置，对应配置节 <c>IntegrationEvents</c>。
/// </summary>
public class IntegrationEventOptions
{
    /// <summary>路由列表。未配置路由的事件只走进程内，不跨服务。</summary>
    public List<IntegrationEventRoute> Routes { get; set; } = new();
}

/// <summary>
/// 单条跨服务事件路由。
/// </summary>
public class IntegrationEventRoute
{
    /// <summary>事件 CLR 类名，精确匹配（区分大小写）。</summary>
    public string EventType { get; set; }

    /// <summary>目标服务名，必须是 <c>ServiceEndpoints</c> 中已有的键。</summary>
    public string TargetService { get; set; }

    /// <summary>接收端相对路径，必须以 / 开头，如 <c>/api/IntegrationEvents/Receive</c>。</summary>
    public string Path { get; set; }
}
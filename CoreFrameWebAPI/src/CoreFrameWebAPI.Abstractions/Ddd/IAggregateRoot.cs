namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 聚合根契约：可收集待派发的领域事件，由 <see cref="IUnitOfWork.Stage"/> 登记。
/// </summary>
public interface IAggregateRoot
{
    /// <summary>待派发的领域事件。</summary>
    IReadOnlyList<IEvent> DomainEvents { get; }

    /// <summary>清空领域事件。</summary>
    void ClearDomainEvents();
}
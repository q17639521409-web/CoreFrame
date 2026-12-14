namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 实体基类。子类必须 <c>override Id</c> 并打 <c>[SugarColumn]</c> 映射列名。
/// </summary>
/// <typeparam name="TKey">主键类型。</typeparam>
public abstract class Entity<TKey>
{
    /// <summary>主键。</summary>
    public virtual TKey Id { get; set; }
}
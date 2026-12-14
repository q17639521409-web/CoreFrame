namespace CoreFrameWebAPI.Abstractions;

/// <summary>
/// 值对象基类：按 <see cref="GetAtomicValues"/> 返回的原子值逐项比较。
/// 简单值对象优先直接用 <c>record</c>；需要继承体系或构造校验时才继承本类。
/// 子类必须不可变（属性只读、构造时校验）。
/// </summary>
public abstract class ValueObject
{
    /// <summary>
    /// 返回参与相等性比较的原子值，顺序必须稳定。
    /// </summary>
    protected abstract IEnumerable<object> GetAtomicValues();

    /// <inheritdoc />
    public override bool Equals(object obj)
    {
        if (obj is not ValueObject other || GetType() != other.GetType())
        {
            return false;
        }

        return GetAtomicValues().SequenceEqual(other.GetAtomicValues());
    }

    /// <inheritdoc />
    public override int GetHashCode()
        => GetAtomicValues().Aggregate(17, (hash, value) => hash * 31 + (value?.GetHashCode() ?? 0));

    /// <summary>相等运算符。</summary>
    public static bool operator ==(ValueObject left, ValueObject right)
        => left is null ? right is null : left.Equals(right);

    /// <summary>不等运算符。</summary>
    public static bool operator !=(ValueObject left, ValueObject right)
        => !(left == right);
}
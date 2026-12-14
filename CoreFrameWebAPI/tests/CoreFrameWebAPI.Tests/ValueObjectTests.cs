using CoreFrameWebAPI.Abstractions;
using Xunit;

namespace CoreFrameWebAPI.Tests;

public class ValueObjectTests
{
    [Fact(DisplayName = "A01 相同原子值相等，不同原子值不等")]
    public void A01_SameAtomicValues_AreEqual()
    {
        var left = new Money(10m, "CNY");
        var right = new Money(10m, "CNY");
        var other = new Money(10m, "USD");

        Assert.True(left.Equals(right));
        Assert.True(left == right);
        Assert.False(left != right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());

        Assert.False(left.Equals(other));
        Assert.True(left != other);
    }

    [Fact(DisplayName = "A02 类型不同则即使原子值相同也不相等")]
    public void A02_DifferentTypes_AreNotEqual()
    {
        var money = new Money(10m, "CNY");
        var alias = new MoneyAlias(10m, "CNY");

        Assert.False(money.Equals(alias));
        Assert.True(money != (ValueObject)alias);
    }

    [Fact(DisplayName = "ValueObject 构造函数校验生效")]
    public void ValueObject_ValidatesOnConstruction()
    {
        Assert.Throws<ArgumentException>(() => new Money(-1m, "CNY"));
    }
}
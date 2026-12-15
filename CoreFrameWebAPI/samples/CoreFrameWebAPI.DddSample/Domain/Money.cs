using CoreFrameWebAPI.Abstractions;

namespace CoreFrameWebAPI.DddSample.Domain;

/// <summary>
/// 值对象示例：金额 + 币种。
/// 不可变、构造即校验，相等性按两个原子值比较（同业币种同金额即相等）。
/// </summary>
public sealed class Money : ValueObject
{
    /// <summary>构造时校验：金额必须为正、币种非空。</summary>
    public Money(decimal amount, string currency)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "金额必须大于 0");
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("币种不能为空", nameof(currency));
        }

        Amount = decimal.Round(amount, 2);
        Currency = currency.Trim().ToUpperInvariant();
    }

    /// <summary>金额（两位小数）。</summary>
    public decimal Amount { get; }

    /// <summary>币种（大写，如 CNY）。</summary>
    public string Currency { get; }

    /// <summary>同币种相加，返回新的值对象（自身不变）。</summary>
    public Money Add(Money other)
    {
        if (other is null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        if (!string.Equals(other.Currency, Currency, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"币种不一致，不能相加：{Currency} / {other.Currency}");
        }

        return new Money(Amount + other.Amount, Currency);
    }

    /// <inheritdoc />
    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Amount;
        yield return Currency;
    }

    /// <inheritdoc />
    public override string ToString() => $"{Currency} {Amount:0.00}";
}
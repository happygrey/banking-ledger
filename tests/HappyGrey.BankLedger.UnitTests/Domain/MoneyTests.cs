using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;

namespace HappyGrey.BankLedger.UnitTests.Domain;

public class MoneyTests
{
    [Fact]
    public void Add_WithSameCurrency_SumsAmounts()
    {
        var a = new Money(10m, Currency.Usd);
        var b = new Money(5m, Currency.Usd);

        var result = a + b;

        result.Amount.Should().Be(15m);
        result.Currency.Should().Be(Currency.Usd);
    }

    [Fact]
    public void Add_WithDifferentCurrencies_ThrowsCurrencyMismatchException()
    {
        var a = new Money(10m, Currency.Usd);
        var b = new Money(5m, Currency.Eur);

        var act = () => a + b;

        act.Should().Throw<CurrencyMismatchException>();
    }

    [Fact]
    public void Subtract_WithDifferentCurrencies_ThrowsCurrencyMismatchException()
    {
        var a = new Money(10m, Currency.Usd);
        var b = new Money(5m, Currency.Gbp);

        var act = () => a - b;

        act.Should().Throw<CurrencyMismatchException>();
    }

    [Fact]
    public void Comparison_WithDifferentCurrencies_ThrowsCurrencyMismatchException()
    {
        var a = new Money(10m, Currency.Usd);
        var b = new Money(5m, Currency.Eur);

        var act = () => a > b;

        act.Should().Throw<CurrencyMismatchException>();
    }

    [Fact]
    public void Zero_ReturnsZeroAmountInGivenCurrency()
    {
        var zero = Money.Zero(Currency.Gbp);

        zero.Amount.Should().Be(0m);
        zero.Currency.Should().Be(Currency.Gbp);
    }

    [Fact]
    public void Equality_IsValueBased()
    {
        var a = new Money(10m, Currency.Usd);
        var b = new Money(10m, Currency.Usd);

        a.Should().Be(b);
    }
}

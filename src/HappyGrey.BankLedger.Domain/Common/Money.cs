using HappyGrey.BankLedger.Domain.Exceptions;

namespace HappyGrey.BankLedger.Domain.Common;

public readonly record struct Money(decimal Amount, Currency Currency)
{
    public static Money Zero(Currency currency) => new(0m, currency);

    public static Money operator +(Money left, Money right) =>
        Combine(left, right, static (a, b) => a + b);

    public static Money operator -(Money left, Money right) =>
        Combine(left, right, static (a, b) => a - b);

    public static bool operator >(Money left, Money right) => Compare(left, right) > 0;
    public static bool operator <(Money left, Money right) => Compare(left, right) < 0;
    public static bool operator >=(Money left, Money right) => Compare(left, right) >= 0;
    public static bool operator <=(Money left, Money right) => Compare(left, right) <= 0;

    private static Money Combine(Money left, Money right, Func<decimal, decimal, decimal> operation)
    {
        EnsureSameCurrency(left, right);
        return new Money(operation(left.Amount, right.Amount), left.Currency);
    }

    private static int Compare(Money left, Money right)
    {
        EnsureSameCurrency(left, right);
        return left.Amount.CompareTo(right.Amount);
    }

    private static void EnsureSameCurrency(Money left, Money right)
    {
        if (left.Currency != right.Currency)
            throw new CurrencyMismatchException(left.Currency, right.Currency);
    }

    public override string ToString() => $"{Amount} {Currency}";
}

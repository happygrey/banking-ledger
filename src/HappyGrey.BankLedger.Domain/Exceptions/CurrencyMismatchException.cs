using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>BR-2: transfers (and any other multi-leg posting) must not mix currencies.</summary>
public sealed class CurrencyMismatchException : DomainException
{
    public Currency Expected { get; }
    public Currency Actual { get; }

    public CurrencyMismatchException(Currency expected, Currency actual)
        : base($"Currency mismatch: expected '{expected}' but got '{actual}'.")
    {
        Expected = expected;
        Actual = actual;
    }
}

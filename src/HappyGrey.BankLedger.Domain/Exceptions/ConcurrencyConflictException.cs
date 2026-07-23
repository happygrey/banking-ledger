namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>Raised when an optimistic-concurrency check (Account.Version) fails on save.</summary>
public sealed class ConcurrencyConflictException : DomainException
{
    public ConcurrencyConflictException(string message) : base(message)
    {
    }
}

namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>BR-5: a reused Idempotency-Key with a different request payload is a conflict, not a replay.</summary>
public sealed class IdempotencyKeyConflictException : DomainException
{
    public string IdempotencyKey { get; }

    public IdempotencyKeyConflictException(string idempotencyKey)
        : base($"Idempotency key '{idempotencyKey}' was already used with a different request payload.")
    {
        IdempotencyKey = idempotencyKey;
    }
}

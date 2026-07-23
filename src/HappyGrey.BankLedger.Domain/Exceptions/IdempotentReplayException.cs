namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>
/// Thrown on an idempotent-key replay of a request that originally failed with a domain rule
/// violation (BR-5: the retry must see the same rejection, not be reprocessed). Carries the simple
/// type name of the original exception so the API's error mapper can still pick the right HTTP status.
/// </summary>
public sealed class IdempotentReplayException : DomainException
{
    public string OriginalExceptionType { get; }

    public IdempotentReplayException(string originalExceptionType, string message) : base(message)
    {
        OriginalExceptionType = originalExceptionType;
    }
}

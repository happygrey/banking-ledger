using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Domain.Exceptions;

public sealed class TransactionAlreadyReversedException : DomainException
{
    public TransactionId TransactionId { get; }

    public TransactionAlreadyReversedException(TransactionId transactionId)
        : base($"Transaction '{transactionId}' has already been reversed, or is itself a reversal and cannot be reversed.")
    {
        TransactionId = transactionId;
    }
}

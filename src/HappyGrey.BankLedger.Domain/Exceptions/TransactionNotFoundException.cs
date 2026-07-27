using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Domain.Exceptions;

public sealed class TransactionNotFoundException : DomainException
{
    public TransactionId TransactionId { get; }

    public TransactionNotFoundException(TransactionId transactionId)
        : base($"Transaction '{transactionId}' was not found.")
    {
        TransactionId = transactionId;
    }
}

using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Domain.Transactions.Events;

public sealed record TransactionReversed(TransactionId TransactionId, TransactionId OriginalTransactionId, DateTimeOffset PostedAt) : DomainEvent;

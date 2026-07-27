using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Domain.Transactions.Events;

/// <summary>Raised for every posted transaction, regardless of type.</summary>
public sealed record TransactionPosted(TransactionId TransactionId, TransactionType TransactionType, DateTimeOffset PostedAt) : DomainEvent;

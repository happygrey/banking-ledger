using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Application.Transactions.Queries.GetTransactionHistory;

/// <summary>One row per journal entry touching the queried account (bank-statement-style history).</summary>
public sealed record TransactionHistoryItemDto(
    TransactionId TransactionId,
    TransactionType TransactionType,
    JournalDirection Direction,
    decimal Amount,
    Currency Currency,
    DateTimeOffset CreatedAt,
    TransactionId? ReversalOfTransactionId);

using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Domain.Transactions;

/// <summary>
/// An immutable, append-only ledger line (BR-4). Only a <see cref="Transaction"/> in this same
/// assembly can create one, so entries can never be constructed or mutated independently.
/// </summary>
public sealed class JournalEntry
{
    public JournalEntryId Id { get; private set; }
    public TransactionId TransactionId { get; private set; }
    public AccountId AccountId { get; private set; }
    public JournalDirection Direction { get; private set; }
    public Money Amount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private JournalEntry()
    {
        // EF Core materialization.
    }

    internal JournalEntry(TransactionId transactionId, AccountId accountId, JournalDirection direction, Money amount, DateTimeOffset createdAt)
    {
        if (amount.Amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount.Amount, "Journal entry amount must be positive.");

        Id = JournalEntryId.New();
        TransactionId = transactionId;
        AccountId = accountId;
        Direction = direction;
        Amount = amount;
        CreatedAt = createdAt;
    }

    internal static JournalEntry Debit(TransactionId transactionId, AccountId accountId, Money amount, DateTimeOffset createdAt) =>
        new(transactionId, accountId, JournalDirection.Debit, amount, createdAt);

    internal static JournalEntry Credit(TransactionId transactionId, AccountId accountId, Money amount, DateTimeOffset createdAt) =>
        new(transactionId, accountId, JournalDirection.Credit, amount, createdAt);
}

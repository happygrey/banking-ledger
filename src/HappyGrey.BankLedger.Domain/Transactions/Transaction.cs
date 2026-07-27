using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;
using HappyGrey.BankLedger.Domain.Transactions.Events;

namespace HappyGrey.BankLedger.Domain.Transactions;

/// <summary>
/// Aggregate root for a posted ledger transaction. Only reachable through the static factories
/// below; the constructor enforces BR-3 (Σ debits == Σ credits) so an unbalanced transaction can
/// never exist in memory, and <see cref="Entries"/> exposes no mutator after construction (BR-4).
/// </summary>
public sealed class Transaction : AggregateRoot
{
    private readonly List<JournalEntry> _entries = [];

    public TransactionId Id { get; private set; }
    public TransactionType Type { get; private set; }
    public TransactionId? ReversalOfTransactionId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<JournalEntry> Entries => _entries.AsReadOnly();

    private Transaction()
    {
        // EF Core materialization.
    }

    private Transaction(TransactionId id, TransactionType type, IReadOnlyCollection<JournalEntry> entries, TransactionId? reversalOfTransactionId, DateTimeOffset createdAt)
    {
        EnsureBalanced(entries);

        Id = id;
        Type = type;
        ReversalOfTransactionId = reversalOfTransactionId;
        CreatedAt = createdAt;
        _entries.AddRange(entries);
    }

    public static Transaction Deposit(AccountId customerAccountId, AccountId suspenseAccountId, Money amount, DateTimeOffset postedAt)
    {
        var id = TransactionId.New();
        JournalEntry[] entries =
        [
            JournalEntry.Debit(id, suspenseAccountId, amount, postedAt),
            JournalEntry.Credit(id, customerAccountId, amount, postedAt),
        ];

        var transaction = new Transaction(id, TransactionType.Deposit, entries, null, postedAt);
        transaction.Raise(new TransactionPosted(id, TransactionType.Deposit, postedAt));
        transaction.Raise(new FundsDeposited(id, customerAccountId, amount, postedAt));
        return transaction;
    }

    public static Transaction Withdraw(AccountId customerAccountId, AccountId suspenseAccountId, Money amount, DateTimeOffset postedAt)
    {
        var id = TransactionId.New();
        JournalEntry[] entries =
        [
            JournalEntry.Debit(id, customerAccountId, amount, postedAt),
            JournalEntry.Credit(id, suspenseAccountId, amount, postedAt),
        ];

        var transaction = new Transaction(id, TransactionType.Withdrawal, entries, null, postedAt);
        transaction.Raise(new TransactionPosted(id, TransactionType.Withdrawal, postedAt));
        transaction.Raise(new FundsWithdrawn(id, customerAccountId, amount, postedAt));
        return transaction;
    }

    /// <summary>BR-2: the caller passes both accounts' currencies so a mismatch is rejected before any entries are built.</summary>
    public static Transaction Transfer(
        AccountId sourceAccountId,
        Currency sourceCurrency,
        AccountId destinationAccountId,
        Currency destinationCurrency,
        Money amount,
        DateTimeOffset postedAt)
    {
        if (sourceCurrency != destinationCurrency)
            throw new CurrencyMismatchException(sourceCurrency, destinationCurrency);

        var id = TransactionId.New();
        JournalEntry[] entries =
        [
            JournalEntry.Debit(id, sourceAccountId, amount, postedAt),
            JournalEntry.Credit(id, destinationAccountId, amount, postedAt),
        ];

        var transaction = new Transaction(id, TransactionType.Transfer, entries, null, postedAt);
        transaction.Raise(new TransactionPosted(id, TransactionType.Transfer, postedAt));
        transaction.Raise(new FundsTransferred(id, sourceAccountId, destinationAccountId, amount, postedAt));
        return transaction;
    }

    /// <summary>
    /// Never mutates <paramref name="original"/> — posts a brand-new transaction with mirrored legs.
    /// "Already reversed" is a derived fact (whether some other transaction's
    /// <see cref="ReversalOfTransactionId"/> already points at <paramref name="original"/>), not
    /// stored state on the original, so the original stays fully immutable per BR-4; the caller is
    /// responsible for that check (backed by a DB unique index on ReversalOfTransactionId for the
    /// race-free guarantee — see ReverseTransactionCommandHandler).
    /// </summary>
    public static Transaction Reverse(Transaction original, DateTimeOffset postedAt)
    {
        if (original.Type == TransactionType.Reversal)
            throw new TransactionAlreadyReversedException(original.Id);

        var id = TransactionId.New();
        var mirrored = original._entries
            .Select(e => new JournalEntry(id, e.AccountId, e.Direction.Opposite(), e.Amount, postedAt))
            .ToArray();

        var transaction = new Transaction(id, TransactionType.Reversal, mirrored, original.Id, postedAt);

        transaction.Raise(new TransactionPosted(id, TransactionType.Reversal, postedAt));
        transaction.Raise(new TransactionReversed(id, original.Id, postedAt));
        return transaction;
    }

    private static void EnsureBalanced(IReadOnlyCollection<JournalEntry> entries)
    {
        if (entries.Count == 0)
            throw new UnbalancedTransactionException(0m, 0m);

        var currency = entries.First().Amount.Currency;
        var debitTotal = Money.Zero(currency);
        var creditTotal = Money.Zero(currency);

        foreach (var entry in entries)
        {
            if (entry.Amount.Currency != currency)
                throw new CurrencyMismatchException(currency, entry.Amount.Currency);

            if (entry.Direction == JournalDirection.Debit)
                debitTotal += entry.Amount;
            else
                creditTotal += entry.Amount;
        }

        if (debitTotal != creditTotal)
            throw new UnbalancedTransactionException(debitTotal.Amount, creditTotal.Amount);
    }
}

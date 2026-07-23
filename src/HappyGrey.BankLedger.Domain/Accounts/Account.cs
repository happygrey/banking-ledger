using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;

namespace HappyGrey.BankLedger.Domain.Accounts;

public sealed class Account : AggregateRoot
{
    public AccountId Id { get; private set; }
    public Currency Currency { get; private set; }
    public AccountType Type { get; private set; }
    public AccountStatus Status { get; private set; }
    public bool AllowNegativeBalance { get; private set; }
    public int Version { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Account()
    {
        // EF Core materialization.
    }

    private Account(AccountId id, Currency currency, AccountType type, bool allowNegativeBalance, DateTimeOffset createdAt)
    {
        Id = id;
        Currency = currency;
        Type = type;
        AllowNegativeBalance = allowNegativeBalance;
        Status = AccountStatus.Active;
        Version = 0;
        CreatedAt = createdAt;
    }

    public static Account CreateCustomer(Currency currency, DateTimeOffset createdAt) =>
        new(AccountId.New(), currency, AccountType.Customer, allowNegativeBalance: false, createdAt);

    public static Account CreateSystemSuspense(Currency currency, DateTimeOffset createdAt) =>
        new(SystemSuspenseAccountIds.For(currency), currency, AccountType.SystemSuspense, allowNegativeBalance: true, createdAt);

    /// <summary>BR-7: disabled (closed) accounts reject all new transactions, in either direction.</summary>
    public void EnsureCanBeCredited()
    {
        if (Status == AccountStatus.Disabled)
            throw new AccountNotActiveException(Id, Status);
    }

    /// <summary>BR-6 + BR-7: frozen accounts additionally reject debits.</summary>
    public void EnsureCanBeDebited()
    {
        EnsureCanBeCredited();

        if (Status == AccountStatus.Frozen)
            throw new AccountNotActiveException(Id, Status);
    }

    public void Freeze()
    {
        if (Status == AccountStatus.Disabled)
            throw new AccountNotActiveException(Id, Status);

        Status = AccountStatus.Frozen;
        IncrementVersion();
    }

    public void Disable()
    {
        if (Status == AccountStatus.Disabled)
            return;

        Status = AccountStatus.Disabled;
        IncrementVersion();
    }

    /// <summary>
    /// Called by command handlers whenever a transaction posts a leg against this account, so that
    /// Account.Version (the BRD's named optimistic-concurrency token) also guards concurrent
    /// balance-affecting postings, not just status changes.
    /// </summary>
    public void IncrementVersion() => Version++;
}

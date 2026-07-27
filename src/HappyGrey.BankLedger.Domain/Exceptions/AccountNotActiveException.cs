using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>BR-6: frozen accounts cannot be debited. BR-7: closed/disabled accounts reject all new transactions.</summary>
public sealed class AccountNotActiveException : DomainException
{
    public AccountId AccountId { get; }
    public AccountStatus Status { get; }

    public AccountNotActiveException(AccountId accountId, AccountStatus status)
        : base($"Account '{accountId}' cannot accept this operation while in status '{status}'.")
    {
        AccountId = accountId;
        Status = status;
    }
}

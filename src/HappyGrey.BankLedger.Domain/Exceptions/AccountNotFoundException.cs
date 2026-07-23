using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>BR-1: accounts must exist before posting transactions.</summary>
public sealed class AccountNotFoundException : DomainException
{
    public AccountId AccountId { get; }

    public AccountNotFoundException(AccountId accountId)
        : base($"Account '{accountId}' was not found.")
    {
        AccountId = accountId;
    }
}

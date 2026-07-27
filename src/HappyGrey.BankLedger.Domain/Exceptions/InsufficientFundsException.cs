using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>BR-8: negative balances may be disallowed depending on account type.</summary>
public sealed class InsufficientFundsException : DomainException
{
    public AccountId AccountId { get; }

    public InsufficientFundsException(AccountId accountId)
        : base($"Account '{accountId}' has insufficient funds for this operation.")
    {
        AccountId = accountId;
    }
}

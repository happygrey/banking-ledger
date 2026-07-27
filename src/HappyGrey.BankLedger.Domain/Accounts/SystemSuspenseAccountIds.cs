using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Domain.Accounts;

/// <summary>
/// Deterministic, seeded identities for the per-currency system suspense accounts (see
/// <see cref="AccountType.SystemSuspense"/>). Seeding fixed accounts at migration time — rather
/// than lazily provisioning them on first use — sidesteps a create-race between concurrent first
/// deposits/withdrawals in a currency that has never been used before.
/// </summary>
public static class SystemSuspenseAccountIds
{
    public static AccountId For(Currency currency) => currency switch
    {
        Currency.Usd => new AccountId(Guid.Parse("00000000-0000-0000-0000-000000000001")),
        Currency.Eur => new AccountId(Guid.Parse("00000000-0000-0000-0000-000000000002")),
        Currency.Gbp => new AccountId(Guid.Parse("00000000-0000-0000-0000-000000000003")),
        _ => throw new ArgumentOutOfRangeException(nameof(currency), currency, null),
    };
}

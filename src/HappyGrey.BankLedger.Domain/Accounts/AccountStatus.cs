namespace HappyGrey.BankLedger.Domain.Accounts;

public enum AccountStatus
{
    Active = 0,
    Frozen = 1,

    /// <summary>Terminal — BRD's "disable account" operation and BR-7's "closed accounts" are the
    /// same concept in this system; there is no separate close operation.</summary>
    Disabled = 2,
}

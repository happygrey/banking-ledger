namespace HappyGrey.BankLedger.Domain.Accounts;

public enum AccountType
{
    /// <summary>A regular customer-owned ledger account.</summary>
    Customer = 0,

    /// <summary>
    /// A per-currency, system-provisioned account that takes the offsetting leg of deposits and
    /// withdrawals so every transaction stays double-entry-balanced against the outside world.
    /// Always allows a negative balance.
    /// </summary>
    SystemSuspense = 1,
}

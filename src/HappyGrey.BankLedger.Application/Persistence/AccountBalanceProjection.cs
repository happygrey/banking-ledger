using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Application.Persistence;

/// <summary>
/// The CQRS read model for "current balance". Kept in the same Postgres transaction as every
/// ledger write (see BR-8 and the read/write-split rationale) so balance reads stay read-your-writes
/// consistent and BR-8's negative-balance check is an O(1) lookup instead of re-summing the journal.
/// </summary>
public sealed class AccountBalanceProjection
{
    public AccountId AccountId { get; set; }
    public Currency Currency { get; set; }
    public decimal Balance { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

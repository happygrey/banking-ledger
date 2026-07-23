using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;

namespace HappyGrey.BankLedger.Application.Transactions;

/// <summary>
/// Shared same-transaction projection maintenance used by every command that posts journal
/// entries. Centralizing it keeps BR-8 (negative-balance rejection) enforced identically for every
/// debit, regardless of which command triggered it.
/// </summary>
internal static class LedgerPosting
{
    public static async Task ApplyDebitAsync(IApplicationDbContext dbContext, Account account, Money amount, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var projection = await dbContext.AccountBalanceProjections.FindAsync([account.Id], cancellationToken)
            ?? throw new InvalidOperationException($"Balance projection for account '{account.Id}' is missing.");

        var newBalance = projection.Balance - amount.Amount;
        if (newBalance < 0 && !account.AllowNegativeBalance)
            throw new InsufficientFundsException(account.Id);

        projection.Balance = newBalance;
        projection.UpdatedAt = now;
    }

    public static async Task ApplyCreditAsync(IApplicationDbContext dbContext, Account account, Money amount, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var projection = await dbContext.AccountBalanceProjections.FindAsync([account.Id], cancellationToken)
            ?? throw new InvalidOperationException($"Balance projection for account '{account.Id}' is missing.");

        projection.Balance += amount.Amount;
        projection.UpdatedAt = now;
    }
}

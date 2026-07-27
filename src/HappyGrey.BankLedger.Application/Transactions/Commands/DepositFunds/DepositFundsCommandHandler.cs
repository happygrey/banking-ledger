using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.DepositFunds;

public sealed class DepositFundsCommandHandler(IApplicationDbContext dbContext, IDateTimeProvider clock)
    : ICommandHandler<DepositFundsCommand, TransactionId>
{
    public async Task<TransactionId> HandleAsync(DepositFundsCommand command, CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts.FindAsync([command.AccountId], cancellationToken)
            ?? throw new AccountNotFoundException(command.AccountId);

        if (account.Currency != command.Currency)
            throw new CurrencyMismatchException(account.Currency, command.Currency);

        account.EnsureCanBeCredited();

        var suspenseAccountId = SystemSuspenseAccountIds.For(account.Currency);
        var suspenseAccount = await dbContext.Accounts.FindAsync([suspenseAccountId], cancellationToken)
            ?? throw new InvalidOperationException($"System suspense account for '{account.Currency}' is missing; did migrations/seed data run?");

        suspenseAccount.EnsureCanBeDebited();

        var amount = new Money(command.Amount, account.Currency);
        var now = clock.UtcNow;
        var transaction = Transaction.Deposit(account.Id, suspenseAccount.Id, amount, now);

        await LedgerPosting.ApplyCreditAsync(dbContext, account, amount, now, cancellationToken);
        await LedgerPosting.ApplyDebitAsync(dbContext, suspenseAccount, amount, now, cancellationToken);

        account.IncrementVersion();
        suspenseAccount.IncrementVersion();

        dbContext.Transactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}

using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Exceptions;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.TransferFunds;

public sealed class TransferFundsCommandHandler(IApplicationDbContext dbContext, IDateTimeProvider clock)
    : ICommandHandler<TransferFundsCommand, TransactionId>
{
    public async Task<TransactionId> HandleAsync(TransferFundsCommand command, CancellationToken cancellationToken)
    {
        var source = await dbContext.Accounts.FindAsync([command.SourceAccountId], cancellationToken)
            ?? throw new AccountNotFoundException(command.SourceAccountId);

        var destination = await dbContext.Accounts.FindAsync([command.DestinationAccountId], cancellationToken)
            ?? throw new AccountNotFoundException(command.DestinationAccountId);

        if (source.Currency != command.Currency)
            throw new CurrencyMismatchException(source.Currency, command.Currency);

        // BR-2: transfers between different currencies are rejected — checked here (fast, no FX
        // support at all) and again inside Transaction.Transfer as a domain-level invariant.
        if (destination.Currency != source.Currency)
            throw new CurrencyMismatchException(source.Currency, destination.Currency);

        source.EnsureCanBeDebited();
        destination.EnsureCanBeCredited();

        var amount = new Money(command.Amount, command.Currency);
        var now = clock.UtcNow;
        var transaction = Transaction.Transfer(source.Id, source.Currency, destination.Id, destination.Currency, amount, now);

        await LedgerPosting.ApplyDebitAsync(dbContext, source, amount, now, cancellationToken);
        await LedgerPosting.ApplyCreditAsync(dbContext, destination, amount, now, cancellationToken);

        source.IncrementVersion();
        destination.IncrementVersion();

        dbContext.Transactions.Add(transaction);
        await dbContext.SaveChangesAsync(cancellationToken);

        return transaction.Id;
    }
}

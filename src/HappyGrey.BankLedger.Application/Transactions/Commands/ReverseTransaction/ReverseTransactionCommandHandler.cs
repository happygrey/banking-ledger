using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Exceptions;
using HappyGrey.BankLedger.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.ReverseTransaction;

public sealed class ReverseTransactionCommandHandler(IApplicationDbContext dbContext, IDateTimeProvider clock)
    : ICommandHandler<ReverseTransactionCommand, TransactionId>
{
    public async Task<TransactionId> HandleAsync(ReverseTransactionCommand command, CancellationToken cancellationToken)
    {
        var original = await dbContext.Transactions
            .Include(t => t.Entries)
            .FirstOrDefaultAsync(t => t.Id == command.TransactionId, cancellationToken)
            ?? throw new TransactionNotFoundException(command.TransactionId);

        // Fast-path check; the actual race-free guard is the unique index on
        // Transactions.ReversalOfTransactionId (a concurrent duplicate reversal fails at SaveChanges
        // instead, and is translated to the same exception — see the catch below).
        var alreadyReversed = await dbContext.Transactions
            .AnyAsync(t => t.ReversalOfTransactionId == original.Id, cancellationToken);
        if (alreadyReversed)
            throw new TransactionAlreadyReversedException(original.Id);

        var now = clock.UtcNow;
        var reversal = Transaction.Reverse(original, now);

        var accountIds = reversal.Entries.Select(e => e.AccountId).Distinct().ToArray();
        var accounts = await dbContext.Accounts
            .Where(a => accountIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);

        foreach (var entry in reversal.Entries)
        {
            var account = accounts[entry.AccountId];

            if (entry.Direction == JournalDirection.Debit)
            {
                account.EnsureCanBeDebited();
                await LedgerPosting.ApplyDebitAsync(dbContext, account, entry.Amount, now, cancellationToken);
            }
            else
            {
                account.EnsureCanBeCredited();
                await LedgerPosting.ApplyCreditAsync(dbContext, account, entry.Amount, now, cancellationToken);
            }

            account.IncrementVersion();
        }

        dbContext.Transactions.Add(reversal);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (dbContext.IsUniqueConstraintViolation(ex))
        {
            throw new TransactionAlreadyReversedException(original.Id);
        }

        return reversal.Id;
    }
}

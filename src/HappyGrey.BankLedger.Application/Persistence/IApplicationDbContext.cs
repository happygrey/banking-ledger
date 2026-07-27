using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace HappyGrey.BankLedger.Application.Persistence;

/// <summary>
/// The write-side persistence seam. Exposes only DbSets + SaveChanges/transaction control — no
/// generic IRepository/IUnitOfWork on top, since DbContext already fills that role.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Account> Accounts { get; }
    DbSet<Transaction> Transactions { get; }
    DbSet<JournalEntry> JournalEntries { get; }
    DbSet<AccountBalanceProjection> AccountBalanceProjections { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
    DbSet<IdempotencyKey> IdempotencyKeys { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Technology-specific classification kept behind this seam so the Application-layer command
    /// dispatcher can detect a concurrent-duplicate idempotency-key race without depending on Npgsql.
    /// </summary>
    bool IsUniqueConstraintViolation(DbUpdateException exception);
}

using FluentAssertions;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HappyGrey.BankLedger.UnitTests.Persistence;

/// <summary>
/// Deterministic proof of Account.Version as an EF Core concurrency token — two DbContext
/// instances load the same row, the first SaveChanges wins, the second must fail. This is the
/// primary concurrency test (see BRD NFR "optimistic concurrency"); a Task.WhenAll-based HTTP test
/// in IntegrationTests is a supplementary, best-effort demonstration, not the proof.
/// </summary>
public class AccountConcurrencyTests
{
    [Fact]
    public async Task SecondSaveChanges_AfterConcurrentModificationOfSameAccount_ThrowsDbUpdateConcurrencyException()
    {
        var databaseName = Guid.NewGuid().ToString();
        DbContextOptions<BankLedgerDbContext> Options() =>
            new DbContextOptionsBuilder<BankLedgerDbContext>().UseInMemoryDatabase(databaseName).Options;

        AccountId accountId;
        await using (var seedContext = new BankLedgerDbContext(Options()))
        {
            var account = Account.CreateCustomer(Currency.Usd, DateTimeOffset.UtcNow);
            accountId = account.Id;
            seedContext.Accounts.Add(account);
            await seedContext.SaveChangesAsync(CancellationToken.None);
        }

        await using var contextA = new BankLedgerDbContext(Options());
        await using var contextB = new BankLedgerDbContext(Options());

        var accountA = await contextA.Accounts.SingleAsync(a => a.Id == accountId);
        var accountB = await contextB.Accounts.SingleAsync(a => a.Id == accountId);

        accountA.Freeze();
        await contextA.SaveChangesAsync(CancellationToken.None);

        accountB.Disable();
        var act = async () => await contextB.SaveChangesAsync(CancellationToken.None);

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }
}

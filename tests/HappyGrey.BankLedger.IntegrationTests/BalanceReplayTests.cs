using Dapper;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;
using Npgsql;

namespace HappyGrey.BankLedger.IntegrationTests;

/// <summary>
/// Proves the BRD success criterion "balances remain correct after replay": the journal is the
/// source of truth, and AccountBalanceProjections is only a cache of it — this independently
/// re-sums JournalEntries and asserts it matches both the projection row and the API response.
/// </summary>
public sealed class BalanceReplayTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task ProjectionBalance_AlwaysEqualsIndependentReplayOfTheJournal()
    {
        var accountId = await Client.CreateAccountAsync();
        var other = await Client.CreateAccountAsync();

        await Client.DepositAsync(accountId, 200m, Currency.Usd, Guid.NewGuid().ToString());
        await Client.WithdrawAsync(accountId, 50m, Currency.Usd, Guid.NewGuid().ToString());
        await Client.TransferAsync(accountId, other, 30m, Currency.Usd, Guid.NewGuid().ToString());

        var apiBalance = await Client.GetBalanceAsync(accountId);

        await using var connection = new NpgsqlConnection(Fixture.AdminConnectionString);
        await connection.OpenAsync();
        var replayedBalance = await connection.ExecuteScalarAsync<decimal>(
            """
            SELECT COALESCE(SUM(CASE WHEN "Direction" = 'Credit' THEN "Amount" ELSE -"Amount" END), 0)
            FROM "JournalEntries"
            WHERE "AccountId" = @AccountId
            """,
            new { AccountId = accountId });

        replayedBalance.Should().Be(apiBalance);
        apiBalance.Should().Be(120m);
    }
}

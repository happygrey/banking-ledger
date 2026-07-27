using Dapper;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Infrastructure.Outbox;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace HappyGrey.BankLedger.IntegrationTests;

public sealed class OutboxDispatcherTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task PostingATransaction_WritesUnprocessedOutboxRows_ThatTheDispatcherThenMarksProcessed()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());

        await using var connection = new NpgsqlConnection(Fixture.AdminConnectionString);
        await connection.OpenAsync();

        var unprocessedBefore = await connection.ExecuteScalarAsync<int>(
            """SELECT COUNT(*) FROM "OutboxMessages" WHERE "ProcessedAt" IS NULL""");
        unprocessedBefore.Should().BeGreaterThan(0);

        var dispatcher = Fixture.Factory.Services.GetRequiredService<OutboxDispatcherBackgroundService>();
        await dispatcher.DispatchPendingAsync(CancellationToken.None);

        var unprocessedAfter = await connection.ExecuteScalarAsync<int>(
            """SELECT COUNT(*) FROM "OutboxMessages" WHERE "ProcessedAt" IS NULL""");
        unprocessedAfter.Should().Be(0);
    }

    [Fact]
    public async Task Deposit_RaisesBothTheGenericAndTypeSpecificEvents()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());

        await using var connection = new NpgsqlConnection(Fixture.AdminConnectionString);
        await connection.OpenAsync();

        var types = (await connection.QueryAsync<string>("""SELECT "Type" FROM "OutboxMessages" """)).ToList();

        types.Should().Contain("TransactionPosted");
        types.Should().Contain("FundsDeposited");
    }
}

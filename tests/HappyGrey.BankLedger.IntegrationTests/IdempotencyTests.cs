using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;

namespace HappyGrey.BankLedger.IntegrationTests;

public sealed class IdempotencyTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task IdenticalRetry_WithSameKey_ReturnsSameTransactionId_AndDoesNotDoubleDeposit()
    {
        var accountId = await Client.CreateAccountAsync();
        var key = Guid.NewGuid().ToString();

        var first = await Client.DepositAsync(accountId, 100m, Currency.Usd, key);
        var second = await Client.DepositAsync(accountId, 100m, Currency.Usd, key);

        var firstId = await ReadTransactionIdAsync(first);
        var secondId = await ReadTransactionIdAsync(second);
        firstId.Should().Be(secondId);
        (await Client.GetBalanceAsync(accountId)).Should().Be(100m);
    }

    [Fact]
    public async Task Retry_OfARejectedRequest_ReturnsTheSameRejection_WithoutReprocessing()
    {
        var accountId = await Client.CreateAccountAsync();
        var key = Guid.NewGuid().ToString();

        var first = await Client.WithdrawAsync(accountId, 10_000m, Currency.Usd, key);
        var second = await Client.WithdrawAsync(accountId, 10_000m, Currency.Usd, key);

        first.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        second.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task ReusedKey_WithADifferentPayload_IsRejectedWith409()
    {
        var accountId = await Client.CreateAccountAsync();
        var key = Guid.NewGuid().ToString();

        var first = await Client.DepositAsync(accountId, 10m, Currency.Usd, key);
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await Client.DepositAsync(accountId, 20m, Currency.Usd, key);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ConcurrentIdenticalRetries_WithSameKey_NeverDoubleDeposit()
    {
        // Truly simultaneous duplicates race on Account.Version (optimistic concurrency) before most
        // of them even reach the idempotency-key check. A "loser" of that race gets one of two
        // outcomes: a retryable 409 (it never got as far as the idempotency machinery), or a 201 that
        // replays the actual winner's transaction (it lost the IdempotencyKeys unique-insert race
        // *after* already computing a result). Both are correct — what must hold is that every 201
        // carries the same transaction id, and the deposit only ever lands once.
        var accountId = await Client.CreateAccountAsync();
        var key = Guid.NewGuid().ToString();

        var responses = await Task.WhenAll(Enumerable.Range(0, 10)
            .Select(_ => Client.DepositAsync(accountId, 100m, Currency.Usd, key)));

        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created || r.StatusCode == HttpStatusCode.Conflict);

        var created = responses.Where(r => r.StatusCode == HttpStatusCode.Created).ToList();
        created.Should().NotBeEmpty();
        var transactionIds = await Task.WhenAll(created.Select(ReadTransactionIdAsync));
        transactionIds.Distinct().Should().ContainSingle();

        (await Client.GetBalanceAsync(accountId)).Should().Be(100m);
    }

    [Fact]
    public async Task SequencedRetry_AfterAConcurrentRace_ReplaysTheWinnersTransactionId()
    {
        var accountId = await Client.CreateAccountAsync();
        var key = Guid.NewGuid().ToString();

        var first = await Client.DepositAsync(accountId, 100m, Currency.Usd, key);
        first.StatusCode.Should().Be(HttpStatusCode.Created);
        var firstId = await ReadTransactionIdAsync(first);

        var second = await Client.DepositAsync(accountId, 100m, Currency.Usd, key);
        second.StatusCode.Should().Be(HttpStatusCode.Created);
        var secondId = await ReadTransactionIdAsync(second);

        secondId.Should().Be(firstId);
        (await Client.GetBalanceAsync(accountId)).Should().Be(100m);
    }

    private static async Task<Guid> ReadTransactionIdAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("transactionId").GetGuid();
    }
}

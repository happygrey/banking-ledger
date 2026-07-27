using System.Net;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;

namespace HappyGrey.BankLedger.IntegrationTests;

/// <summary>
/// Best-effort, supplementary demonstration of concurrent-request safety over real HTTP. The
/// deterministic proof of the optimistic-concurrency mechanism itself is
/// AccountConcurrencyTests.SecondSaveChanges_...(in UnitTests) — Task.WhenAll timing here can't
/// guarantee which specific rejection status a loser gets, only that exactly one request wins and
/// the ledger ends up correct either way.
/// </summary>
public sealed class ConcurrencyTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task ConcurrentWithdrawals_ExceedingBalance_OnlyOneSucceeds_AndBalanceStaysCorrect()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 100m, Currency.Usd, Guid.NewGuid().ToString());

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => Client.WithdrawAsync(accountId, 100m, Currency.Usd, Guid.NewGuid().ToString())));

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        (await Client.GetBalanceAsync(accountId)).Should().Be(0m);
    }
}

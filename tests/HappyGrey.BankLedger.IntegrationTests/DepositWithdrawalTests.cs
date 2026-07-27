using System.Net;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;

namespace HappyGrey.BankLedger.IntegrationTests;

public sealed class DepositWithdrawalTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Deposit_IncreasesBalance()
    {
        var accountId = await Client.CreateAccountAsync();

        var response = await Client.DepositAsync(accountId, 100m, Currency.Usd, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await Client.GetBalanceAsync(accountId)).Should().Be(100m);
    }

    [Fact]
    public async Task Withdraw_DecreasesBalance()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 100m, Currency.Usd, Guid.NewGuid().ToString());

        var response = await Client.WithdrawAsync(accountId, 40m, Currency.Usd, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await Client.GetBalanceAsync(accountId)).Should().Be(60m);
    }

    [Fact]
    public async Task Withdraw_MoreThanBalance_IsRejectedWith422_AndBalanceUnchanged()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());

        var response = await Client.WithdrawAsync(accountId, 10000m, Currency.Usd, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Client.GetBalanceAsync(accountId)).Should().Be(10m);
    }

    [Fact]
    public async Task Deposit_ForUnknownAccount_Returns404()
    {
        var response = await Client.DepositAsync(Guid.NewGuid(), 10m, Currency.Usd, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SuspenseAccountBalance_MovesOppositeToCustomerBalance_AndStaysNegativeAllowed()
    {
        // The USD suspense account is seeded at 0; a customer deposit debits it, so it goes negative —
        // proving BR-8's negative-balance rule is genuinely per-account (AllowNegativeBalance), not global.
        var accountId = await Client.CreateAccountAsync();
        var suspenseAccountId = SystemSuspenseAccountIds.For(Currency.Usd).Value;

        await Client.DepositAsync(accountId, 75m, Currency.Usd, Guid.NewGuid().ToString());

        (await Client.GetBalanceAsync(accountId)).Should().Be(75m);
        (await Client.GetBalanceAsync(suspenseAccountId)).Should().Be(-75m);
    }
}

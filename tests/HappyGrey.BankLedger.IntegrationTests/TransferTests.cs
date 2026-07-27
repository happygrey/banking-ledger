using System.Net;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;

namespace HappyGrey.BankLedger.IntegrationTests;

public sealed class TransferTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Transfer_MovesFundsAtomically_BetweenTwoAccounts()
    {
        var source = await Client.CreateAccountAsync();
        var destination = await Client.CreateAccountAsync();
        await Client.DepositAsync(source, 100m, Currency.Usd, Guid.NewGuid().ToString());

        var response = await Client.TransferAsync(source, destination, 30m, Currency.Usd, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await Client.GetBalanceAsync(source)).Should().Be(70m);
        (await Client.GetBalanceAsync(destination)).Should().Be(30m);
    }

    [Fact]
    public async Task Transfer_BetweenDifferentCurrencyAccounts_IsRejectedWith422_AndNeitherBalanceChanges()
    {
        var source = await Client.CreateAccountAsync(Currency.Usd);
        var destination = await Client.CreateAccountAsync(Currency.Eur);
        await Client.DepositAsync(source, 100m, Currency.Usd, Guid.NewGuid().ToString());

        var response = await Client.TransferAsync(source, destination, 10m, Currency.Usd, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Client.GetBalanceAsync(source)).Should().Be(100m);
        (await Client.GetBalanceAsync(destination)).Should().Be(0m);
    }

    [Fact]
    public async Task Transfer_MoreThanSourceBalance_IsRejectedWith422()
    {
        var source = await Client.CreateAccountAsync();
        var destination = await Client.CreateAccountAsync();
        await Client.DepositAsync(source, 5m, Currency.Usd, Guid.NewGuid().ToString());

        var response = await Client.TransferAsync(source, destination, 500m, Currency.Usd, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }
}

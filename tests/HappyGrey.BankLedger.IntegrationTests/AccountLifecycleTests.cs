using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;

namespace HappyGrey.BankLedger.IntegrationTests;

public sealed class AccountLifecycleTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task CreateAccount_ThenGet_ReturnsActiveCustomerAccount()
    {
        var response = await Client.PostAsJsonAsync("/accounts", new { Currency = Currency.Usd }, ApiClientExtensions.JsonOptions);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var accountId = await Client.CreateAccountAsync();
        var getResponse = await Client.GetAsync($"/accounts/{accountId}");

        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var account = await getResponse.Content.ReadFromJsonAsync<AccountResponse>();
        account!.Status.Should().Be("Active");
        account.Type.Should().Be("Customer");
        account.Version.Should().Be(0);
    }

    [Fact]
    public async Task GetAccount_ForUnknownId_Returns404()
    {
        var response = await Client.GetAsync($"/accounts/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Freeze_ThenDebit_IsRejectedWith422_ButCreditStillSucceeds()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 50m, Currency.Usd, Guid.NewGuid().ToString());

        var freezeResponse = await Client.FreezeAsync(accountId);
        freezeResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var debitResponse = await Client.WithdrawAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());
        debitResponse.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var creditResponse = await Client.DepositAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());
        creditResponse.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Disable_ThenAnyTransaction_IsRejectedWith422()
    {
        var accountId = await Client.CreateAccountAsync();

        var disableResponse = await Client.DisableAsync(accountId);
        disableResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var depositResponse = await Client.DepositAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());
        depositResponse.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task CreatingTwoCustomerAccounts_InTheSameCurrency_BothSucceed()
    {
        var first = await Client.CreateAccountAsync();
        var second = await Client.CreateAccountAsync();

        first.Should().NotBe(second);
    }

    private sealed record AccountResponse(string Status, string Type, int Version);
}

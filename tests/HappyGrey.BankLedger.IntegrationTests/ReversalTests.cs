using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;

namespace HappyGrey.BankLedger.IntegrationTests;

public sealed class ReversalTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Reverse_ADeposit_RestoresTheOriginalBalance()
    {
        var accountId = await Client.CreateAccountAsync();
        var depositResponse = await Client.DepositAsync(accountId, 100m, Currency.Usd, Guid.NewGuid().ToString());
        var transactionId = await ReadTransactionIdAsync(depositResponse);

        var reverseResponse = await Client.ReverseAsync(transactionId, Guid.NewGuid().ToString());

        reverseResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        (await Client.GetBalanceAsync(accountId)).Should().Be(0m);
    }

    [Fact]
    public async Task Reverse_TheSameTransactionTwice_IsRejectedWith422_OnSecondAttempt()
    {
        var accountId = await Client.CreateAccountAsync();
        var depositResponse = await Client.DepositAsync(accountId, 50m, Currency.Usd, Guid.NewGuid().ToString());
        var transactionId = await ReadTransactionIdAsync(depositResponse);

        var first = await Client.ReverseAsync(transactionId, Guid.NewGuid().ToString());
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await Client.ReverseAsync(transactionId, Guid.NewGuid().ToString());
        second.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Reverse_AReversal_IsRejectedWith422()
    {
        var accountId = await Client.CreateAccountAsync();
        var depositResponse = await Client.DepositAsync(accountId, 50m, Currency.Usd, Guid.NewGuid().ToString());
        var depositId = await ReadTransactionIdAsync(depositResponse);
        var reversalResponse = await Client.ReverseAsync(depositId, Guid.NewGuid().ToString());
        var reversalId = await ReadTransactionIdAsync(reversalResponse);

        var response = await Client.ReverseAsync(reversalId, Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Reverse_UnknownTransaction_Returns404()
    {
        var response = await Client.ReverseAsync(Guid.NewGuid(), Guid.NewGuid().ToString());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static async Task<Guid> ReadTransactionIdAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("transactionId").GetGuid();
    }
}

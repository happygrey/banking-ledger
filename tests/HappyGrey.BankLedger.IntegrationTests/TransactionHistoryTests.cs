using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.IntegrationTests.Fixtures;
using HappyGrey.BankLedger.IntegrationTests.Helpers;

namespace HappyGrey.BankLedger.IntegrationTests;

public sealed class TransactionHistoryTests(IntegrationTestFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task History_ReturnsOneEntryPerJournalLineTouchingTheAccount()
    {
        var accountId = await Client.CreateAccountAsync();
        var other = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 100m, Currency.Usd, Guid.NewGuid().ToString());
        await Client.WithdrawAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());
        await Client.TransferAsync(accountId, other, 5m, Currency.Usd, Guid.NewGuid().ToString());

        var page = await GetHistoryAsync($"/accounts/{accountId}/transactions");

        page.TotalCount.Should().Be(3);
        page.Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task History_Pagination_SplitsResultsAcrossPages()
    {
        var accountId = await Client.CreateAccountAsync();
        for (var i = 0; i < 5; i++)
            await Client.DepositAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());

        var firstPage = await GetHistoryAsync($"/accounts/{accountId}/transactions?page=1&pageSize=2");
        var secondPage = await GetHistoryAsync($"/accounts/{accountId}/transactions?page=2&pageSize=2");

        firstPage.TotalCount.Should().Be(5);
        firstPage.Items.Should().HaveCount(2);
        secondPage.Items.Should().HaveCount(2);
        firstPage.Items.Select(i => i.TransactionId).Should().NotIntersectWith(secondPage.Items.Select(i => i.TransactionId));
    }

    [Fact]
    public async Task History_FilteredByType_OnlyReturnsThatType()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 100m, Currency.Usd, Guid.NewGuid().ToString());
        await Client.WithdrawAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());

        var page = await GetHistoryAsync($"/accounts/{accountId}/transactions?type=Withdrawal");

        page.Items.Should().OnlyContain(i => i.TransactionType == "Withdrawal");
    }

    [Fact]
    public async Task History_SortedByAmountAscending_IsOrderedCorrectly()
    {
        var accountId = await Client.CreateAccountAsync();
        await Client.DepositAsync(accountId, 30m, Currency.Usd, Guid.NewGuid().ToString());
        await Client.DepositAsync(accountId, 10m, Currency.Usd, Guid.NewGuid().ToString());
        await Client.DepositAsync(accountId, 20m, Currency.Usd, Guid.NewGuid().ToString());

        var page = await GetHistoryAsync($"/accounts/{accountId}/transactions?sortBy=Amount&sortDirection=Ascending");

        page.Items.Select(i => i.Amount).Should().BeInAscendingOrder();
    }

    private async Task<HistoryPage> GetHistoryAsync(string url)
    {
        var response = await Client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        var items = body.GetProperty("items")
            .EnumerateArray()
            .Select(e => new HistoryItem(
                e.GetProperty("transactionId").GetGuid(),
                e.GetProperty("transactionType").GetString()!,
                e.GetProperty("amount").GetDecimal()))
            .ToList();

        return new HistoryPage(items, body.GetProperty("totalCount").GetInt32());
    }

    private sealed record HistoryPage(IReadOnlyList<HistoryItem> Items, int TotalCount);

    private sealed record HistoryItem(Guid TransactionId, string TransactionType, decimal Amount);
}

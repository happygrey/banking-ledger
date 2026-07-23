using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.IntegrationTests.Helpers;

internal static class ApiClientExtensions
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task<Guid> CreateAccountAsync(this HttpClient client, Currency currency = Currency.Usd)
    {
        var response = await client.PostAsJsonAsync("/accounts", new { Currency = currency }, JsonOptions);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    public static Task<HttpResponseMessage> DepositAsync(this HttpClient client, Guid accountId, decimal amount, Currency currency, string idempotencyKey) =>
        client.PostIdempotentAsync("/transactions/deposits", new { AccountId = accountId, Amount = amount, Currency = currency }, idempotencyKey);

    public static Task<HttpResponseMessage> WithdrawAsync(this HttpClient client, Guid accountId, decimal amount, Currency currency, string idempotencyKey) =>
        client.PostIdempotentAsync("/transactions/withdrawals", new { AccountId = accountId, Amount = amount, Currency = currency }, idempotencyKey);

    public static Task<HttpResponseMessage> TransferAsync(this HttpClient client, Guid sourceAccountId, Guid destinationAccountId, decimal amount, Currency currency, string idempotencyKey) =>
        client.PostIdempotentAsync(
            "/transactions/transfers",
            new { SourceAccountId = sourceAccountId, DestinationAccountId = destinationAccountId, Amount = amount, Currency = currency },
            idempotencyKey);

    public static Task<HttpResponseMessage> ReverseAsync(this HttpClient client, Guid transactionId, string idempotencyKey) =>
        client.PostIdempotentAsync($"/transactions/{transactionId}/reversals", null, idempotencyKey);

    public static Task<HttpResponseMessage> FreezeAsync(this HttpClient client, Guid accountId) =>
        client.PostAsync($"/accounts/{accountId}/freeze", null);

    public static Task<HttpResponseMessage> DisableAsync(this HttpClient client, Guid accountId) =>
        client.PostAsync($"/accounts/{accountId}/disable", null);

    public static async Task<decimal> GetBalanceAsync(this HttpClient client, Guid accountId)
    {
        var response = await client.GetAsync($"/accounts/{accountId}/balance");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("balance").GetDecimal();
    }

    private static async Task<HttpResponseMessage> PostIdempotentAsync(this HttpClient client, string url, object? payload, string idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (payload is not null)
            request.Content = JsonContent.Create(payload, options: JsonOptions);
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return await client.SendAsync(request);
    }
}

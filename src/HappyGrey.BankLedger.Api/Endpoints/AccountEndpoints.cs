using HappyGrey.BankLedger.Api.Contracts.Accounts;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Accounts.Commands.CreateAccount;
using HappyGrey.BankLedger.Application.Accounts.Commands.DisableAccount;
using HappyGrey.BankLedger.Application.Accounts.Commands.FreezeAccount;
using HappyGrey.BankLedger.Application.Accounts.Queries.GetAccount;
using HappyGrey.BankLedger.Application.Accounts.Queries.GetAccountBalance;
using HappyGrey.BankLedger.Application.Transactions.Queries.GetTransactionHistory;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace HappyGrey.BankLedger.Api.Endpoints;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/accounts").WithTags("Accounts");

        group.MapPost("/", CreateAccountAsync);
        group.MapGet("/{id:guid}", GetAccountAsync);
        group.MapPost("/{id:guid}/disable", DisableAccountAsync);
        group.MapPost("/{id:guid}/freeze", FreezeAccountAsync);
        group.MapGet("/{id:guid}/balance", GetAccountBalanceAsync);
        group.MapGet("/{id:guid}/transactions", GetTransactionHistoryAsync);

        return app;
    }

    private static async Task<IResult> CreateAccountAsync(
        CreateAccountRequest request,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var accountId = await dispatcher.DispatchAsync(new CreateAccountCommand(request.Currency), cancellationToken);
        return Results.Created($"/accounts/{accountId.Value}", new { Id = accountId });
    }

    private static async Task<IResult> GetAccountAsync(Guid id, IQueryDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var account = await dispatcher.DispatchAsync(new GetAccountQuery(new AccountId(id)), cancellationToken);
        return account is null ? Results.NotFound() : Results.Ok(account);
    }

    private static async Task<IResult> DisableAccountAsync(Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken)
    {
        await dispatcher.DispatchAsync(new DisableAccountCommand(new AccountId(id)), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> FreezeAccountAsync(Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken)
    {
        await dispatcher.DispatchAsync(new FreezeAccountCommand(new AccountId(id)), cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> GetAccountBalanceAsync(Guid id, IQueryDispatcher dispatcher, CancellationToken cancellationToken)
    {
        var balance = await dispatcher.DispatchAsync(new GetAccountBalanceQuery(new AccountId(id)), cancellationToken);
        return balance is null ? Results.NotFound() : Results.Ok(balance);
    }

    private static async Task<IResult> GetTransactionHistoryAsync(
        Guid id,
        IQueryDispatcher dispatcher,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] TransactionType? type = null,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        [FromQuery] TransactionHistorySortBy sortBy = TransactionHistorySortBy.CreatedAt,
        [FromQuery] SortDirection sortDirection = SortDirection.Descending)
    {
        var query = new GetTransactionHistoryQuery(new AccountId(id), page, pageSize, type, from, to, sortBy, sortDirection);
        var result = await dispatcher.DispatchAsync(query, cancellationToken);
        return Results.Ok(result);
    }
}

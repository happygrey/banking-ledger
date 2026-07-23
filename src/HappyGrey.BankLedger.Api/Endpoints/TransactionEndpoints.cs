using HappyGrey.BankLedger.Api.Contracts.Transactions;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Transactions.Commands.DepositFunds;
using HappyGrey.BankLedger.Application.Transactions.Commands.ReverseTransaction;
using HappyGrey.BankLedger.Application.Transactions.Commands.TransferFunds;
using HappyGrey.BankLedger.Application.Transactions.Commands.WithdrawFunds;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Transactions;
using Microsoft.AspNetCore.Mvc;

namespace HappyGrey.BankLedger.Api.Endpoints;

public static class TransactionEndpoints
{
    private const string IdempotencyKeyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapTransactionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/transactions").WithTags("Transactions");

        group.MapPost("/deposits", DepositAsync);
        group.MapPost("/withdrawals", WithdrawAsync);
        group.MapPost("/transfers", TransferAsync);
        group.MapPost("/{id:guid}/reversals", ReverseAsync);

        return app;
    }

    // A non-nullable [FromHeader] parameter is treated as required by minimal API model binding,
    // so a missing Idempotency-Key header already yields a 400 with no extra filter needed.
    private static async Task<IResult> DepositAsync(
        DepositRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string idempotencyKey,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var command = new DepositFundsCommand(new AccountId(request.AccountId), request.Amount, request.Currency, idempotencyKey);
        var transactionId = await dispatcher.DispatchAsync(command, cancellationToken);
        return Results.Created($"/transactions/{transactionId.Value}", new TransactionCreatedResponse(transactionId));
    }

    private static async Task<IResult> WithdrawAsync(
        WithdrawRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string idempotencyKey,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var command = new WithdrawFundsCommand(new AccountId(request.AccountId), request.Amount, request.Currency, idempotencyKey);
        var transactionId = await dispatcher.DispatchAsync(command, cancellationToken);
        return Results.Created($"/transactions/{transactionId.Value}", new TransactionCreatedResponse(transactionId));
    }

    private static async Task<IResult> TransferAsync(
        TransferRequest request,
        [FromHeader(Name = IdempotencyKeyHeader)] string idempotencyKey,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var command = new TransferFundsCommand(
            new AccountId(request.SourceAccountId),
            new AccountId(request.DestinationAccountId),
            request.Amount,
            request.Currency,
            idempotencyKey);
        var transactionId = await dispatcher.DispatchAsync(command, cancellationToken);
        return Results.Created($"/transactions/{transactionId.Value}", new TransactionCreatedResponse(transactionId));
    }

    private static async Task<IResult> ReverseAsync(
        Guid id,
        [FromHeader(Name = IdempotencyKeyHeader)] string idempotencyKey,
        ICommandDispatcher dispatcher,
        CancellationToken cancellationToken)
    {
        var command = new ReverseTransactionCommand(new TransactionId(id), idempotencyKey);
        var reversalId = await dispatcher.DispatchAsync(command, cancellationToken);
        return Results.Created($"/transactions/{reversalId.Value}", new TransactionCreatedResponse(reversalId));
    }
}

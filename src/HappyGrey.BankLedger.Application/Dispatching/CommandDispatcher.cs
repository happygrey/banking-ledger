using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FluentValidation;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HappyGrey.BankLedger.Application.Dispatching;

public sealed class CommandDispatcher(IServiceProvider serviceProvider, IApplicationDbContext dbContext, IDateTimeProvider clock) : ICommandDispatcher
{
    public async Task<TResult> DispatchAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
    {
        await ValidateAsync(command, cancellationToken);

        if (command is IIdempotentCommand idempotentCommand)
            return await DispatchIdempotentlyAsync<TResult>(command, idempotentCommand, cancellationToken);

        return await InvokeHandlerAsync<TResult>(command, cancellationToken);
    }

    private async Task<TResult> DispatchIdempotentlyAsync<TResult>(
        ICommand<TResult> command,
        IIdempotentCommand idempotentCommand,
        CancellationToken cancellationToken)
    {
        var requestHash = ComputeRequestHash(command);

        var existing = await dbContext.IdempotencyKeys.FindAsync([idempotentCommand.IdempotencyKey], cancellationToken);
        if (existing is not null)
            return Replay<TResult>(existing, idempotentCommand.IdempotencyKey, requestHash);

        await using var transaction = await dbContext.BeginTransactionAsync(cancellationToken);

        try
        {
            TResult result;
            try
            {
                result = await InvokeHandlerAsync<TResult>(command, cancellationToken);
            }
            catch (DomainException ex) when (ex is not ConcurrencyConflictException and not IdempotencyKeyConflictException)
            {
                // BR-5: cache the rejection too, so a retry with the same key gets the same rejection
                // instead of being reprocessed against potentially-changed state. ResponseBody is a
                // jsonb column, so the message is JSON-encoded here (and decoded again in Replay)
                // rather than stored as a raw, possibly-invalid-JSON string.
                await RecordOutcomeAsync(idempotentCommand.IdempotencyKey, requestHash, IdempotencyOutcomeType.Failure, ex.GetType().Name, JsonSerializer.Serialize(ex.Message), cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                throw;
            }

            var resultJson = JsonSerializer.Serialize(result);
            await RecordOutcomeAsync(idempotentCommand.IdempotencyKey, requestHash, IdempotencyOutcomeType.Success, null, resultJson, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateException ex) when (dbContext.IsUniqueConstraintViolation(ex))
        {
            // A genuinely concurrent duplicate won the race on the IdempotencyKeys.Key primary key.
            // Discard everything this attempt tentatively wrote and replay the winner's response.
            await transaction.RollbackAsync(cancellationToken);

            var winner = await dbContext.IdempotencyKeys
                .AsNoTracking()
                .SingleOrDefaultAsync(k => k.Key == idempotentCommand.IdempotencyKey, cancellationToken)
                ?? throw new IdempotencyKeyConflictException(idempotentCommand.IdempotencyKey);
            return Replay<TResult>(winner, idempotentCommand.IdempotencyKey, requestHash);
        }
    }

    private async Task RecordOutcomeAsync(
        string key,
        string requestHash,
        IdempotencyOutcomeType outcome,
        string? exceptionType,
        string responseBody,
        CancellationToken cancellationToken)
    {
        dbContext.IdempotencyKeys.Add(new IdempotencyKey
        {
            Key = key,
            RequestHash = requestHash,
            OutcomeType = outcome,
            ExceptionType = exceptionType,
            ResponseBody = responseBody,
            CreatedAt = clock.UtcNow,
        });
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static TResult Replay<TResult>(IdempotencyKey existing, string key, string requestHash)
    {
        if (existing.RequestHash != requestHash)
            throw new IdempotencyKeyConflictException(key);

        if (existing.OutcomeType == IdempotencyOutcomeType.Failure)
            throw new IdempotentReplayException(existing.ExceptionType ?? nameof(DomainException), JsonSerializer.Deserialize<string>(existing.ResponseBody)!);

        return JsonSerializer.Deserialize<TResult>(existing.ResponseBody)!;
    }

    private async Task<TResult> InvokeHandlerAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
        var handler = serviceProvider.GetRequiredService(handlerType);
        var method = handlerType.GetMethod(nameof(ICommandHandler<ICommand<TResult>, TResult>.HandleAsync))!;
        var task = (Task<TResult>)method.Invoke(handler, [command, cancellationToken])!;

        try
        {
            return await task;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Account.Version (or another concurrency-tokened row) changed between load and save.
            // Translated here, in one place, regardless of which handler triggered it.
            throw new ConcurrencyConflictException("The account was modified concurrently; please retry.");
        }
    }

    private async Task ValidateAsync(object command, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(command.GetType());
        if (serviceProvider.GetService(validatorType) is not IValidator validator)
            return;

        var context = new ValidationContext<object>(command);
        var result = await validator.ValidateAsync(context, cancellationToken);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
    }

    private static string ComputeRequestHash(object command)
    {
        var json = JsonSerializer.Serialize(command, command.GetType());
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(hash);
    }
}

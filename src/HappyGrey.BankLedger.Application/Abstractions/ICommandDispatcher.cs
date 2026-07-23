namespace HappyGrey.BankLedger.Application.Abstractions;

/// <summary>
/// Resolves and invokes the handler for a command, running it through a small pipeline:
/// FluentValidation, then (for <see cref="IIdempotentCommand"/>s) the idempotency check, then the handler.
/// </summary>
public interface ICommandDispatcher
{
    Task<TResult> DispatchAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken);
}

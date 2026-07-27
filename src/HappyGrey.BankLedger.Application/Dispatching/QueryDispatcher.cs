using FluentValidation;
using HappyGrey.BankLedger.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace HappyGrey.BankLedger.Application.Dispatching;

public sealed class QueryDispatcher(IServiceProvider serviceProvider) : IQueryDispatcher
{
    public async Task<TResult> DispatchAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken)
    {
        await ValidateAsync(query, cancellationToken);

        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        var handler = serviceProvider.GetRequiredService(handlerType);
        var method = handlerType.GetMethod(nameof(IQueryHandler<IQuery<TResult>, TResult>.HandleAsync))!;
        var task = (Task<TResult>)method.Invoke(handler, [query, cancellationToken])!;
        return await task;
    }

    private async Task ValidateAsync(object query, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(query.GetType());
        if (serviceProvider.GetService(validatorType) is not IValidator validator)
            return;

        var context = new ValidationContext<object>(query);
        var result = await validator.ValidateAsync(context, cancellationToken);
        if (!result.IsValid)
            throw new ValidationException(result.Errors);
    }
}

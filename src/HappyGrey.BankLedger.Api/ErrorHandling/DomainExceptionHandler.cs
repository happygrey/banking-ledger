using FluentValidation;
using HappyGrey.BankLedger.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace HappyGrey.BankLedger.Api.ErrorHandling;

/// <summary>
/// Central mapping from thrown exceptions to HTTP responses, so command/query handlers never
/// touch HTTP concerns. 409 is reserved for conflicting state changes (concurrency + reused
/// idempotency key); 422 is for well-formed requests that violate a business rule.
/// </summary>
public sealed class DomainExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is ValidationException validationException)
            return await WriteValidationProblemAsync(httpContext, validationException, cancellationToken);

        var statusCode = MapToStatusCode(exception);
        if (statusCode is null)
            return false;

        httpContext.Response.StatusCode = statusCode.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = exception.GetType().Name,
                Detail = exception.Message,
            },
        });
    }

    private async ValueTask<bool> WriteValidationProblemAsync(HttpContext httpContext, ValidationException exception, CancellationToken cancellationToken)
    {
        var errors = exception.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new HttpValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
            },
        });
    }

    private static int? MapToStatusCode(Exception exception) => exception switch
    {
        // A missing required [FromHeader]/[FromQuery]/[FromRoute] parameter (e.g. Idempotency-Key)
        // surfaces as this framework exception; it already carries the right status (400).
        Microsoft.AspNetCore.Http.BadHttpRequestException badRequest => badRequest.StatusCode,
        AccountNotFoundException or TransactionNotFoundException => StatusCodes.Status404NotFound,
        ConcurrencyConflictException or IdempotencyKeyConflictException => StatusCodes.Status409Conflict,
        IdempotentReplayException replay => MapReplayedStatusCode(replay.OriginalExceptionType),
        CurrencyMismatchException
            or AccountNotActiveException
            or InsufficientFundsException
            or UnbalancedTransactionException
            or TransactionAlreadyReversedException => StatusCodes.Status422UnprocessableEntity,
        _ => null,
    };

    /// <summary>
    /// BR-5: an idempotent replay of a request that originally failed must return the same status
    /// code the first attempt got — this mirrors <see cref="MapToStatusCode"/>'s business-rule cases
    /// by the original exception's simple type name, since the replayed exception only carries that.
    /// </summary>
    private static int MapReplayedStatusCode(string originalExceptionType) => originalExceptionType switch
    {
        nameof(AccountNotFoundException) or nameof(TransactionNotFoundException) => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status422UnprocessableEntity,
    };
}

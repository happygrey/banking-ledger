using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using Microsoft.Extensions.Logging;

namespace HappyGrey.BankLedger.Infrastructure.Outbox;

/// <summary>
/// Default IEventPublisher: logs instead of publishing to a real broker. Swapping in a
/// Kafka/RabbitMQ implementation later is a pure DI-registration change — nothing else moves.
/// </summary>
public sealed class LoggingEventPublisher(ILogger<LoggingEventPublisher> logger) : IEventPublisher
{
    public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Publishing domain event {EventType} ({EventId}) occurred at {OccurredAt}: {Payload}",
            message.Type,
            message.Id,
            message.OccurredAt,
            message.PayloadJson);

        return Task.CompletedTask;
    }
}

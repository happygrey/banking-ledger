using HappyGrey.BankLedger.Application.Persistence;

namespace HappyGrey.BankLedger.Application.Abstractions;

/// <summary>
/// Publishes a single outbox row to whatever external transport is configured. The default
/// implementation just logs; swapping in Kafka/RabbitMQ later is a pure DI-registration change.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}

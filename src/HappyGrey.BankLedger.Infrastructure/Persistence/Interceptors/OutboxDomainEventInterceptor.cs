using System.Text.Json;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace HappyGrey.BankLedger.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Single choke point for the Outbox pattern: walks every tracked aggregate's pending domain
/// events at SaveChanges time and writes them as OutboxMessages rows in the same transaction, so a
/// handler author can never forget to do it themselves.
/// </summary>
public sealed class OutboxDomainEventInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
            AppendOutboxMessages(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void AppendOutboxMessages(DbContext context)
    {
        var aggregatesWithEvents = context.ChangeTracker.Entries<AggregateRoot>()
            .Select(entry => entry.Entity)
            .Where(aggregate => aggregate.DomainEvents.Count > 0)
            .ToList();

        foreach (var aggregate in aggregatesWithEvents)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                context.Set<OutboxMessage>().Add(new OutboxMessage
                {
                    Id = domainEvent.EventId,
                    Type = domainEvent.GetType().Name,
                    PayloadJson = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
                    OccurredAt = domainEvent.OccurredAt,
                    ProcessedAt = null,
                    RetryCount = 0,
                });
            }

            aggregate.ClearDomainEvents();
        }
    }
}

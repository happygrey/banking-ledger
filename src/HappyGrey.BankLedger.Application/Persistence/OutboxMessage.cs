namespace HappyGrey.BankLedger.Application.Persistence;

/// <summary>
/// A domain event captured transactionally alongside the write that raised it (Outbox pattern).
/// A background dispatcher polls for unprocessed rows and hands them to <see cref="IEventPublisher"/>.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public int RetryCount { get; set; }
    public string? Error { get; set; }
}

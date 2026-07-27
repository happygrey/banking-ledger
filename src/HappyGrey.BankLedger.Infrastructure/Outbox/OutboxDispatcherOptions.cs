namespace HappyGrey.BankLedger.Infrastructure.Outbox;

public sealed class OutboxDispatcherOptions
{
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(2);
    public int BatchSize { get; set; } = 100;
}

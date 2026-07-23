using HappyGrey.BankLedger.Application.Abstractions;

namespace HappyGrey.BankLedger.Infrastructure.Clock;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

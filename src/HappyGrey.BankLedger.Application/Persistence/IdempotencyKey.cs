namespace HappyGrey.BankLedger.Application.Persistence;

/// <summary>
/// BR-5. <see cref="Key"/> is the table's primary key — that uniqueness constraint, not the
/// dispatcher's read-then-write logic, is what actually makes concurrent duplicate requests safe.
/// </summary>
public sealed class IdempotencyKey
{
    public string Key { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public IdempotencyOutcomeType OutcomeType { get; set; }
    public string? ExceptionType { get; set; }
    public string ResponseBody { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

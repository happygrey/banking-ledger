namespace HappyGrey.BankLedger.Domain.Transactions;

/// <summary>Bank-statement convention: a Credit increases an account's balance, a Debit decreases it.</summary>
public enum JournalDirection
{
    Debit = 0,
    Credit = 1,
}

public static class JournalDirectionExtensions
{
    public static JournalDirection Opposite(this JournalDirection direction) => direction switch
    {
        JournalDirection.Debit => JournalDirection.Credit,
        JournalDirection.Credit => JournalDirection.Debit,
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null),
    };
}

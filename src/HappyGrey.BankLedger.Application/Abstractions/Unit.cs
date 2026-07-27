namespace HappyGrey.BankLedger.Application.Abstractions;

/// <summary>Stand-in for "no meaningful result" on commands that don't return a value.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value = new();
}

namespace HappyGrey.BankLedger.Domain.Exceptions;

/// <summary>BR-3: every transaction must balance — Σ(debits) == Σ(credits).</summary>
public sealed class UnbalancedTransactionException : DomainException
{
    public decimal TotalDebits { get; }
    public decimal TotalCredits { get; }

    public UnbalancedTransactionException(decimal totalDebits, decimal totalCredits)
        : base($"Transaction does not balance: total debits {totalDebits} != total credits {totalCredits}.")
    {
        TotalDebits = totalDebits;
        TotalCredits = totalCredits;
    }
}

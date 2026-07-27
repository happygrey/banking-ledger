namespace HappyGrey.BankLedger.Application.Abstractions;

/// <summary>
/// Marks a command as requiring an idempotency check (BR-5). Implemented only by the four
/// transaction-posting commands (Deposit/Withdraw/Transfer/Reverse) — CreateAccount is not
/// idempotent-key-scoped per the BRD's literal wording.
/// </summary>
public interface IIdempotentCommand
{
    string IdempotencyKey { get; }
}

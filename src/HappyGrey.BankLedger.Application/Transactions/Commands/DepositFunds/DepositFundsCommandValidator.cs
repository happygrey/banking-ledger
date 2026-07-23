using FluentValidation;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.DepositFunds;

public sealed class DepositFundsCommandValidator : AbstractValidator<DepositFundsCommand>
{
    public DepositFundsCommandValidator()
    {
        RuleFor(x => x.AccountId.Value).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.Currency).IsInEnum();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

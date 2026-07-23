using FluentValidation;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.WithdrawFunds;

public sealed class WithdrawFundsCommandValidator : AbstractValidator<WithdrawFundsCommand>
{
    public WithdrawFundsCommandValidator()
    {
        RuleFor(x => x.AccountId.Value).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.Currency).IsInEnum();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

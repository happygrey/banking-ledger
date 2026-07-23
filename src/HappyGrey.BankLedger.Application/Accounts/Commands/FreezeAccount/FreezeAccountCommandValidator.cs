using FluentValidation;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.FreezeAccount;

public sealed class FreezeAccountCommandValidator : AbstractValidator<FreezeAccountCommand>
{
    public FreezeAccountCommandValidator()
    {
        RuleFor(x => x.AccountId.Value).NotEmpty();
    }
}

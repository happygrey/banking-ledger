using FluentValidation;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.DisableAccount;

public sealed class DisableAccountCommandValidator : AbstractValidator<DisableAccountCommand>
{
    public DisableAccountCommandValidator()
    {
        RuleFor(x => x.AccountId.Value).NotEmpty();
    }
}

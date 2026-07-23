using FluentValidation;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.CreateAccount;

public sealed class CreateAccountCommandValidator : AbstractValidator<CreateAccountCommand>
{
    public CreateAccountCommandValidator()
    {
        RuleFor(x => x.Currency).IsInEnum();
    }
}

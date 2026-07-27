using FluentValidation;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.TransferFunds;

public sealed class TransferFundsCommandValidator : AbstractValidator<TransferFundsCommand>
{
    public TransferFundsCommandValidator()
    {
        RuleFor(x => x.SourceAccountId.Value).NotEmpty();
        RuleFor(x => x.DestinationAccountId.Value).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.SourceAccountId != x.DestinationAccountId)
            .WithMessage("Source and destination accounts must be different.");
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.Currency).IsInEnum();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

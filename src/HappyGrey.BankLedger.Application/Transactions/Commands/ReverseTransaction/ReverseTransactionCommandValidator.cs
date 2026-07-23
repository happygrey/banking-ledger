using FluentValidation;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.ReverseTransaction;

public sealed class ReverseTransactionCommandValidator : AbstractValidator<ReverseTransactionCommand>
{
    public ReverseTransactionCommandValidator()
    {
        RuleFor(x => x.TransactionId.Value).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

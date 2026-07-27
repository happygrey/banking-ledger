using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Exceptions;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.FreezeAccount;

public sealed class FreezeAccountCommandHandler(IApplicationDbContext dbContext) : ICommandHandler<FreezeAccountCommand, Unit>
{
    public async Task<Unit> HandleAsync(FreezeAccountCommand command, CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts.FindAsync([command.AccountId], cancellationToken)
            ?? throw new AccountNotFoundException(command.AccountId);

        account.Freeze();
        await dbContext.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

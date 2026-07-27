using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Exceptions;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.DisableAccount;

public sealed class DisableAccountCommandHandler(IApplicationDbContext dbContext) : ICommandHandler<DisableAccountCommand, Unit>
{
    public async Task<Unit> HandleAsync(DisableAccountCommand command, CancellationToken cancellationToken)
    {
        var account = await dbContext.Accounts.FindAsync([command.AccountId], cancellationToken)
            ?? throw new AccountNotFoundException(command.AccountId);

        account.Disable();
        await dbContext.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}

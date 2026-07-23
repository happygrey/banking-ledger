using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.CreateAccount;

public sealed class CreateAccountCommandHandler(IApplicationDbContext dbContext, IDateTimeProvider clock)
    : ICommandHandler<CreateAccountCommand, AccountId>
{
    public async Task<AccountId> HandleAsync(CreateAccountCommand command, CancellationToken cancellationToken)
    {
        var account = Account.CreateCustomer(command.Currency, clock.UtcNow);

        dbContext.Accounts.Add(account);
        dbContext.AccountBalanceProjections.Add(new AccountBalanceProjection
        {
            AccountId = account.Id,
            Currency = account.Currency,
            Balance = 0m,
            UpdatedAt = clock.UtcNow,
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        return account.Id;
    }
}

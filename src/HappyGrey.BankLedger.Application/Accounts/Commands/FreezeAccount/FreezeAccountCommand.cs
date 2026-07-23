using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.FreezeAccount;

public sealed record FreezeAccountCommand(AccountId AccountId) : ICommand<Unit>;

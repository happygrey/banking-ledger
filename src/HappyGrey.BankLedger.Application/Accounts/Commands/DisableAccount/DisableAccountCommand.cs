using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.DisableAccount;

public sealed record DisableAccountCommand(AccountId AccountId) : ICommand<Unit>;

using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Application.Accounts.Commands.CreateAccount;

public sealed record CreateAccountCommand(Currency Currency) : ICommand<AccountId>;

using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Application.Accounts.Queries.GetAccountBalance;

public sealed record AccountBalanceDto(AccountId AccountId, Currency Currency, decimal Balance, DateTimeOffset UpdatedAt);

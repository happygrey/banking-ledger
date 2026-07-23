using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Application.Accounts.Queries.GetAccountBalance;

public sealed record GetAccountBalanceQuery(AccountId AccountId) : IQuery<AccountBalanceDto?>;

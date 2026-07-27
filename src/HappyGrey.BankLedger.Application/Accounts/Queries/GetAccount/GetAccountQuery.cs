using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Accounts;

namespace HappyGrey.BankLedger.Application.Accounts.Queries.GetAccount;

public sealed record GetAccountQuery(AccountId AccountId) : IQuery<AccountDto?>;

using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Application.Accounts.Queries.GetAccount;

public sealed record AccountDto(
    AccountId Id,
    Currency Currency,
    AccountStatus Status,
    AccountType Type,
    bool AllowNegativeBalance,
    int Version,
    DateTimeOffset CreatedAt);

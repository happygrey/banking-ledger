using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Api.Contracts.Accounts;

public sealed record CreateAccountRequest(Currency Currency);

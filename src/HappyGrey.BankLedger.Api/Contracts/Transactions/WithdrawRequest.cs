using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Api.Contracts.Transactions;

public sealed record WithdrawRequest(Guid AccountId, decimal Amount, Currency Currency);

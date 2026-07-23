using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Api.Contracts.Transactions;

public sealed record TransferRequest(Guid SourceAccountId, Guid DestinationAccountId, decimal Amount, Currency Currency);

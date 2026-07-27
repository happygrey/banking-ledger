using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Api.Contracts.Transactions;

public sealed record TransactionCreatedResponse(TransactionId TransactionId);

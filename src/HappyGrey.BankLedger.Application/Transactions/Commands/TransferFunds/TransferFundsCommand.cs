using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.TransferFunds;

public sealed record TransferFundsCommand(
    AccountId SourceAccountId,
    AccountId DestinationAccountId,
    decimal Amount,
    Currency Currency,
    string IdempotencyKey) : ICommand<TransactionId>, IIdempotentCommand;

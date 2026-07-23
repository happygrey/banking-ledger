using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Application.Transactions.Commands.ReverseTransaction;

public sealed record ReverseTransactionCommand(TransactionId TransactionId, string IdempotencyKey)
    : ICommand<TransactionId>, IIdempotentCommand;

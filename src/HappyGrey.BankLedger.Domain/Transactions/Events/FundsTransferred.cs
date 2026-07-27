using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Domain.Transactions.Events;

public sealed record FundsTransferred(
    TransactionId TransactionId,
    AccountId SourceAccountId,
    AccountId DestinationAccountId,
    Money Amount,
    DateTimeOffset PostedAt) : DomainEvent;

using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Domain.Transactions.Events;

public sealed record FundsWithdrawn(TransactionId TransactionId, AccountId AccountId, Money Amount, DateTimeOffset PostedAt) : DomainEvent;

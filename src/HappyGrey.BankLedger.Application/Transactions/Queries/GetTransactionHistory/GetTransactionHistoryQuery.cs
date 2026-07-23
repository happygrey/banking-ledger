using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Application.Transactions.Queries.GetTransactionHistory;

public sealed record GetTransactionHistoryQuery(
    AccountId AccountId,
    int Page,
    int PageSize,
    TransactionType? TypeFilter,
    DateTimeOffset? FromDate,
    DateTimeOffset? ToDate,
    TransactionHistorySortBy SortBy,
    SortDirection SortDirection) : IQuery<PagedResult<TransactionHistoryItemDto>>;

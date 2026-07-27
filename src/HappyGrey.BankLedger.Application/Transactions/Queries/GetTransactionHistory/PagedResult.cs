namespace HappyGrey.BankLedger.Application.Transactions.Queries.GetTransactionHistory;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

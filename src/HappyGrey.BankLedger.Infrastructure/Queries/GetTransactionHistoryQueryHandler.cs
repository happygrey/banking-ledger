using Dapper;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Application.Transactions.Queries.GetTransactionHistory;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Domain.Transactions;

namespace HappyGrey.BankLedger.Infrastructure.Queries;

public sealed class GetTransactionHistoryQueryHandler(IDbConnectionFactory connectionFactory)
    : IQueryHandler<GetTransactionHistoryQuery, PagedResult<TransactionHistoryItemDto>>
{
    public async Task<PagedResult<TransactionHistoryItemDto>> HandleAsync(GetTransactionHistoryQuery query, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        // Sort column comes from a closed enum, never raw user input, so it's safe to splice
        // directly into the SQL text — everything else stays parameterized.
        var orderColumn = query.SortBy == TransactionHistorySortBy.Amount ? "je.\"Amount\"" : "je.\"CreatedAt\"";
        var orderDirection = query.SortDirection == SortDirection.Descending ? "DESC" : "ASC";

        var filters = new List<string> { "je.\"AccountId\" = @AccountId" };
        if (query.TypeFilter.HasValue) filters.Add("t.\"Type\" = @TypeFilter");
        if (query.FromDate.HasValue) filters.Add("je.\"CreatedAt\" >= @FromDate");
        if (query.ToDate.HasValue) filters.Add("je.\"CreatedAt\" <= @ToDate");
        var whereSql = string.Join(" AND ", filters);

        var parameters = new
        {
            AccountId = query.AccountId.Value,
            TypeFilter = query.TypeFilter?.ToString(),
            query.FromDate,
            query.ToDate,
            Skip = (query.Page - 1) * query.PageSize,
            Take = query.PageSize,
        };

        var countSql = $"""
            SELECT COUNT(*)
            FROM "JournalEntries" je
            JOIN "Transactions" t ON t."Id" = je."TransactionId"
            WHERE {whereSql}
            """;

        var pageSql = $"""
            SELECT je."TransactionId", t."Type" AS "TransactionType", je."Direction", je."Amount", je."Currency", je."CreatedAt", t."ReversalOfTransactionId"
            FROM "JournalEntries" je
            JOIN "Transactions" t ON t."Id" = je."TransactionId"
            WHERE {whereSql}
            ORDER BY {orderColumn} {orderDirection}
            OFFSET @Skip LIMIT @Take
            """;

        var totalCount = await connection.ExecuteScalarAsync<int>(new CommandDefinition(countSql, parameters, cancellationToken: cancellationToken));
        var rows = await connection.QueryAsync<TransactionHistoryRow>(new CommandDefinition(pageSql, parameters, cancellationToken: cancellationToken));

        var items = rows.Select(r => r.ToDto()).ToList();
        return new PagedResult<TransactionHistoryItemDto>(items, query.Page, query.PageSize, totalCount);
    }

    // Npgsql maps timestamptz to DateTime (Kind=Utc) by default, and Dapper's record materialization
    // requires the constructor parameter types to match the reader's column types exactly — so the
    // row type takes DateTime here and converts to DateTimeOffset when mapping to the DTO.
    private sealed record TransactionHistoryRow(
        Guid TransactionId,
        string TransactionType,
        string Direction,
        decimal Amount,
        string Currency,
        DateTime CreatedAt,
        Guid? ReversalOfTransactionId)
    {
        public TransactionHistoryItemDto ToDto() => new(
            new TransactionId(TransactionId),
            Enum.Parse<TransactionType>(TransactionType),
            Enum.Parse<JournalDirection>(Direction),
            Amount,
            Enum.Parse<Currency>(Currency),
            new DateTimeOffset(CreatedAt, TimeSpan.Zero),
            ReversalOfTransactionId.HasValue ? new TransactionId(ReversalOfTransactionId.Value) : null);
    }
}

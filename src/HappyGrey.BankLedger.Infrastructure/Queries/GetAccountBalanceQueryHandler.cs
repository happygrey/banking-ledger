using Dapper;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Accounts.Queries.GetAccountBalance;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Infrastructure.Queries;

public sealed class GetAccountBalanceQueryHandler(IDbConnectionFactory connectionFactory)
    : IQueryHandler<GetAccountBalanceQuery, AccountBalanceDto?>
{
    public async Task<AccountBalanceDto?> HandleAsync(GetAccountBalanceQuery query, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        const string sql = """
            SELECT "AccountId", "Currency", "Balance", "UpdatedAt"
            FROM "AccountBalanceProjections"
            WHERE "AccountId" = @AccountId
            """;

        var row = await connection.QuerySingleOrDefaultAsync<BalanceRow>(
            new CommandDefinition(sql, new { AccountId = query.AccountId.Value }, cancellationToken: cancellationToken));

        return row?.ToDto();
    }

    // Npgsql maps timestamptz to DateTime (Kind=Utc) by default, and Dapper's record materialization
    // requires the constructor parameter types to match the reader's column types exactly — so the
    // row type takes DateTime here and converts to DateTimeOffset when mapping to the DTO.
    private sealed record BalanceRow(Guid AccountId, string Currency, decimal Balance, DateTime UpdatedAt)
    {
        public AccountBalanceDto ToDto() => new(new AccountId(AccountId), Enum.Parse<Currency>(Currency), Balance, new DateTimeOffset(UpdatedAt, TimeSpan.Zero));
    }
}

using Dapper;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Accounts.Queries.GetAccount;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;

namespace HappyGrey.BankLedger.Infrastructure.Queries;

public sealed class GetAccountQueryHandler(IDbConnectionFactory connectionFactory) : IQueryHandler<GetAccountQuery, AccountDto?>
{
    public async Task<AccountDto?> HandleAsync(GetAccountQuery query, CancellationToken cancellationToken)
    {
        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        const string sql = """
            SELECT "Id", "Currency", "Status", "Type", "AllowNegativeBalance", "Version", "CreatedAt"
            FROM "Accounts"
            WHERE "Id" = @AccountId
            """;

        var row = await connection.QuerySingleOrDefaultAsync<AccountRow>(
            new CommandDefinition(sql, new { AccountId = query.AccountId.Value }, cancellationToken: cancellationToken));

        return row?.ToDto();
    }

    // Npgsql maps timestamptz to DateTime (Kind=Utc) by default, and Dapper's record materialization
    // requires the constructor parameter types to match the reader's column types exactly — so the
    // row type takes DateTime here and converts to DateTimeOffset when mapping to the DTO.
    private sealed record AccountRow(Guid Id, string Currency, string Status, string Type, bool AllowNegativeBalance, int Version, DateTime CreatedAt)
    {
        public AccountDto ToDto() => new(
            new AccountId(Id),
            Enum.Parse<Currency>(Currency),
            Enum.Parse<AccountStatus>(Status),
            Enum.Parse<AccountType>(Type),
            AllowNegativeBalance,
            Version,
            new DateTimeOffset(CreatedAt, TimeSpan.Zero));
    }
}

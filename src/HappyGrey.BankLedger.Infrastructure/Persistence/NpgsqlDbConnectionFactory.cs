using System.Data;
using HappyGrey.BankLedger.Application.Persistence;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace HappyGrey.BankLedger.Infrastructure.Persistence;

public sealed class NpgsqlDbConnectionFactory(IConfiguration configuration) : IDbConnectionFactory
{
    public async Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("BankLedger")
            ?? throw new InvalidOperationException("Connection string 'BankLedger' is not configured.");

        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}

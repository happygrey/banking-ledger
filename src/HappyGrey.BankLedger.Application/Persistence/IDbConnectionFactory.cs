using System.Data;

namespace HappyGrey.BankLedger.Application.Persistence;

/// <summary>Opens ADO.NET connections for the Dapper-based read side. Kept provider-agnostic here;
/// the Npgsql-specific implementation lives in Infrastructure.</summary>
public interface IDbConnectionFactory
{
    Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken);
}

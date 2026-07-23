using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Domain.Accounts;
using HappyGrey.BankLedger.Domain.Common;
using HappyGrey.BankLedger.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Respawn;
using Testcontainers.PostgreSql;

namespace HappyGrey.BankLedger.IntegrationTests.Fixtures;

/// <summary>
/// One Postgres container per test assembly (shared via the collection fixture, not one per test)
/// for CI speed. The app boots through its real startup path (Program.cs applies migrations as the
/// schema-owning role, then serves requests as the least-privilege "bankledger_app" role), so this
/// also exercises the exact same bring-up path `docker compose up` uses.
/// </summary>
public sealed class IntegrationTestFixture : IAsyncLifetime
{
    private PostgreSqlContainer _container = null!;
    private NpgsqlConnection _adminConnection = null!;
    private Respawner _respawner = null!;

    public BankLedgerWebApplicationFactory Factory { get; private set; } = null!;
    public HttpClient Client { get; private set; } = null!;
    public string AdminConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _container = new PostgreSqlBuilder("postgres:16")
            .WithDatabase("bankledger")
            .WithUsername("bankledger")
            .WithPassword("bankledger")
            .Build();
        await _container.StartAsync();

        AdminConnectionString = _container.GetConnectionString();
        var appConnectionString = new NpgsqlConnectionStringBuilder(AdminConnectionString)
        {
            Username = "bankledger_app",
            Password = "bankledger_app",
        }.ConnectionString;

        Factory = new BankLedgerWebApplicationFactory(AdminConnectionString, appConnectionString);
        Client = Factory.CreateClient();

        _adminConnection = new NpgsqlConnection(AdminConnectionString);
        await _adminConnection.OpenAsync();

        _respawner = await Respawner.CreateAsync(_adminConnection, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            SchemasToInclude = ["public"],
            TablesToIgnore = ["__EFMigrationsHistory"],
        });
    }

    /// <summary>Truncates every app table, then re-seeds the per-currency system suspense accounts
    /// the migration originally seeded (Respawn has no notion of "seed data" — it just resets).</summary>
    public async Task ResetAsync()
    {
        await _respawner.ResetAsync(_adminConnection);

        await using var scope = Factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BankLedgerDbContext>();
        var now = DateTimeOffset.UtcNow;

        foreach (var currency in Enum.GetValues<Currency>())
        {
            dbContext.Accounts.Add(Account.CreateSystemSuspense(currency, now));
            dbContext.AccountBalanceProjections.Add(new()
            {
                AccountId = SystemSuspenseAccountIds.For(currency),
                Currency = currency,
                Balance = 0m,
                UpdatedAt = now,
            });
        }

        await dbContext.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
        await _adminConnection.DisposeAsync();
        await _container.DisposeAsync();
    }
}

# HappyGrey.BankLedger.Infrastructure

Everything that talks to PostgreSQL: the EF Core write side, Dapper read side, EF Core migrations,
and the outbox dispatcher. Implements the interfaces `Application` defines; nothing outside this
project (and generated migrations) knows Npgsql or raw SQL exist.

See [docs/ARCHITECTURE.md](../../docs/ARCHITECTURE.md) — particularly
[Database security model](../../docs/ARCHITECTURE.md#database-security-model-br-4) and
[Outbox pattern](../../docs/ARCHITECTURE.md#outbox-pattern) — for the rationale behind what's here.

## Layout

```
Persistence/
  BankLedgerDbContext.cs              Implements IApplicationDbContext; also classifies Npgsql
                                        unique-violation exceptions so the dispatcher can stay Npgsql-agnostic
  NpgsqlDbConnectionFactory.cs         Opens connections for the Dapper read side
  Configurations/                      IEntityTypeConfiguration<T> per entity — value converters,
                                        Money as an EF Core complex type, the Account.Version
                                        concurrency token, seed data for the suspense accounts,
                                        the partial unique index scoping suspense-account uniqueness
                                        to SystemSuspense rows (NOT all accounts)
  Interceptors/OutboxDomainEventInterceptor.cs
                                        SaveChangesInterceptor — the outbox's single write choke point
  Migrations/                          EF Core migrations. InitialCreate's Up() also creates the
                                        least-privilege 'bankledger_app' role and its GRANT/REVOKE —
                                        read it once, it's short and explains BR-4 enforcement in SQL

Queries/
  GetAccountQueryHandler.cs, GetAccountBalanceQueryHandler.cs, GetTransactionHistoryQueryHandler.cs
                                        Dapper implementations of Application's query contracts

Outbox/
  OutboxDispatcherBackgroundService.cs  Polls OutboxMessages (FOR UPDATE SKIP LOCKED) on a timer;
                                         DispatchPendingAsync is public so tests can drive it directly
  OutboxDispatcherOptions.cs             PollInterval, BatchSize — bound from configuration ("Outbox" section)
  LoggingEventPublisher.cs                Default IEventPublisher — logs; swap via DI for a real broker

Clock/SystemDateTimeProvider.cs        The only production IDateTimeProvider implementation
DependencyInjection/InfrastructureServiceCollectionExtensions.cs
                                        AddInfrastructure() — see the note below before changing it
```

## The one thing to know before touching `AddInfrastructure`

The `BankLedgerDbContext` connection string is resolved **lazily**, inside the `AddDbContext`
options-factory lambda, from the request-time `IServiceProvider`'s `IConfiguration` — not captured
once when `AddInfrastructure()` runs. This was a real bug: `WebApplicationFactory`-style
configuration overrides (used by `IntegrationTests`) are layered in *after* `Program.cs`'s
top-level statements start executing, so an eager `configuration.GetConnectionString(...)` call
made at registration time silently keeps using the pre-override value. If you add another
configuration-dependent registration here, resolve it the same way (see `services.AddOptions<OutboxDispatcherOptions>().Configure<IConfiguration>(...)` for the pattern used for `Outbox:PollInterval` too).

## Migrations

Two roles, two connection strings — `ConnectionStrings:BankLedgerMigrations` (schema owner, used
once at startup) and `ConnectionStrings:BankLedger` (the restricted `bankledger_app` role, used for
every request afterwards). To add a migration:

```bash
dotnet ef migrations add <Name> \
  --project src/HappyGrey.BankLedger.Infrastructure \
  --startup-project src/HappyGrey.BankLedger.Api \
  --output-dir Persistence/Migrations
```

Apply it manually against a running Postgres with the **privileged** connection string (the
`bankledger_app` role can't run DDL, by design):

```bash
dotnet ef database update \
  --project src/HappyGrey.BankLedger.Infrastructure \
  --startup-project src/HappyGrey.BankLedger.Api \
  --connection "Host=localhost;Port=5432;Database=bankledger;Username=bankledger;Password=bankledger"
```

In normal operation you don't run this by hand — `Program.cs` calls `MigrateAsync()` on startup
using `ConnectionStrings:BankLedgerMigrations`, which is how `docker compose up` ends up with a
fully-migrated database with no separate step.

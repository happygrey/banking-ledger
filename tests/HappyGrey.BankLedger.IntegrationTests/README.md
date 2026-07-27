# HappyGrey.BankLedger.IntegrationTests

Full-stack tests against a real PostgreSQL container — every test drives the actual HTTP API
(`WebApplicationFactory<Program>`), which in turn runs the actual app startup path: migrations
apply as the schema-owning role, the least-privilege `bankledger_app` role gets created and
granted, and every request is served through that restricted role. If the database security model
in [docs/ARCHITECTURE.md](../../docs/ARCHITECTURE.md#database-security-model-br-4) ever regresses,
it fails here, not in production.

**Requires Docker running** (Testcontainers manages the Postgres container itself — nothing to
start by hand).

```bash
dotnet test tests/HappyGrey.BankLedger.IntegrationTests
```

## Layout

```
Fixtures/
  IntegrationTestFixture.cs        xUnit ICollectionFixture: one Postgres container for the WHOLE
                                    assembly (not one per test — this is what keeps the suite fast).
                                    Also runs Respawn between tests and re-seeds the three system
                                    suspense accounts, since Respawn just truncates and has no
                                    concept of "seed data."
  BankLedgerWebApplicationFactory.cs   Overrides ConnectionStrings:BankLedger / BankLedgerMigrations
                                        to point at the Testcontainers instance; also sets
                                        Outbox:PollInterval to an hour so the background dispatcher
                                        never races a test that's driving it manually
  IntegrationTestCollection.cs, IntegrationTestBase.cs
                                    [Collection("Integration")] wiring + per-test Fixture.ResetAsync()

Helpers/ApiClientExtensions.cs     HttpClient extension methods (CreateAccountAsync, DepositAsync,
                                     WithdrawAsync, TransferAsync, ReverseAsync, ...) so test bodies
                                     read as a sequence of ledger operations, not raw HTTP plumbing

AccountLifecycleTests.cs           Create/get/freeze/disable, and the BR-6/BR-7 status matrix
DepositWithdrawalTests.cs           Including the suspense account's balance moving opposite to the customer's
TransferTests.cs                     Same-currency success, cross-currency rejection (BR-2), overdraft rejection
ReversalTests.cs                     Restores balance, rejects double-reversal and reversing a reversal
IdempotencyTests.cs                  Sequential replay, rejected-request replay, reused-key-different-payload
                                       conflict, and the concurrent-duplicate race (see the note in
                                       ARCHITECTURE.md's Idempotency section for what "correct" means here)
ConcurrencyTests.cs                   Supplementary, best-effort Task.WhenAll HTTP race — the
                                       deterministic proof lives in UnitTests instead
BalanceReplayTests.cs                Independently re-sums JournalEntries via raw SQL and asserts it
                                       matches both the projection and the API response
OutboxDispatcherTests.cs             Drives OutboxDispatcherBackgroundService.DispatchPendingAsync
                                       directly (deterministic) rather than waiting on its timer
TransactionHistoryTests.cs           Pagination, type filtering, sorting
```

## Writing a new test

Inherit `IntegrationTestBase` and add `(IntegrationTestFixture fixture)` to your constructor —
`InitializeAsync` resets the database before every test automatically, so tests don't need to clean
up after themselves or worry about ordering. Use `ApiClientExtensions` for anything that already
has a helper; add a new one there if you're about to write raw `HttpClient` calls for a third time.

For anything that needs to inspect the database directly (see `BalanceReplayTests`,
`OutboxDispatcherTests`), open a fresh `NpgsqlConnection` against `Fixture.AdminConnectionString` —
the admin role can read everything, including the tables the app's own runtime role can't write to.

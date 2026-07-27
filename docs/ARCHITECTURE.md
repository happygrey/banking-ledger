# Architecture

This document explains how the Banking Ledger is put together and, more importantly, *why* — the
trade-offs behind each non-obvious decision. Pair it with the [C4 diagrams](c4/README.md) for the
visual shape of the system, and with each project's own `README.md` for file-level detail.

## Layering

```
Api  →  Infrastructure  →  Application  →  Domain
```

Standard clean/onion architecture. `Domain` has zero package dependencies. `Application` depends
only on `Domain` (plus EF Core's abstractions, for reasons explained below). `Infrastructure`
implements `Application`'s persistence interfaces against PostgreSQL. `Api` wires everything
together in `Program.cs` and exposes it over HTTP. Dependencies only point inward; nothing in
`Domain` or `Application` knows that Postgres, EF Core, or ASP.NET Core exist.

## Domain model

**Money** (`Domain/Common/Money.cs`) is a value type — `decimal Amount` + a closed `Currency` enum
(no FX in this system, so a closed enum is more honest than a free-text ISO code). Arithmetic and
comparison operators throw `CurrencyMismatchException` on a currency mismatch, so a bug that mixes
currencies fails loudly at the point of the mistake instead of producing a silently wrong number.

**Account** (`Domain/Accounts/Account.cs`) is an aggregate root with a private constructor reachable
only through `CreateCustomer` / `CreateSystemSuspense`. Its `Freeze()` / `Disable()` /
`EnsureCanBeCredited()` / `EnsureCanBeDebited()` methods are the single place BR-6 and BR-7 are
enforced — every command handler that touches an account calls these before doing anything else.

**Transaction** (`Domain/Transactions/Transaction.cs`) is the more interesting aggregate. Its
constructor is `private` and asserts `Σ(debits) == Σ(credits)` before returning — the only public
entry points are the static factories `Deposit`, `Withdraw`, `Transfer`, `Reverse`, and every one
of them always produces a balanced set of entries by construction. **An unbalanced `Transaction`
cannot exist in memory** — BR-3 isn't a check you could forget to call, it's a type-level
guarantee. `Entries` is `IReadOnlyCollection<JournalEntry>` with no public mutator, and
`JournalEntry`'s constructors are `internal` — only a `Transaction` in the same assembly can create
one, so the journal is append-only by construction (BR-4), reinforced at the database level (see
[Database security model](#database-security-model-br-4) below).

**Double-entry bookkeeping without a chart of accounts.** A deposit or withdrawal only involves one
customer account, but double-entry accounting requires two legs. Rather than special-casing
single-leg postings, every currency has a system-owned **suspense account**
(`AccountType.SystemSuspense`, seeded at migration time with deterministic IDs — see
`SystemSuspenseAccountIds`) that takes the offsetting leg:

| Operation | Debit | Credit |
|---|---|---|
| Deposit | Suspense | Customer |
| Withdrawal | Customer | Suspense |
| Transfer | Source | Destination |
| Reversal | (mirrors the original, direction flipped) |

Convention: a **Credit increases** an account's balance, a **Debit decreases** it (bank-statement
semantics). The suspense account is the only account type allowed a negative balance
(`AllowNegativeBalance = true`) — it represents "money entering/leaving the system," and BR-8's
negative-balance rule is enforced per-account, not globally.

**Reversal never mutates the original transaction.** Early in development, `Transaction.Reverse`
set a `Status = Reversed` flag on the *original* transaction — which is a BR-4 violation (the
journal is supposed to be append-only) and, concretely, broke the moment the database-level
UPDATE/DELETE revocation (below) was wired up, since the app's runtime role can't UPDATE
`Transactions`. "Already reversed" is now a **derived fact**: whether some *other* transaction's
`ReversalOfTransactionId` already points at this one. The real, race-free guard is a unique index
on `Transactions.ReversalOfTransactionId` (Postgres treats each `NULL` as distinct, so this only
constrains rows that actually reference an original) — a concurrent double-reversal attempt fails
the unique constraint at `SaveChanges`, which `ReverseTransactionCommandHandler` translates back
into the same `TransactionAlreadyReversedException` a sequential check would have thrown.

## CQRS and the command dispatcher

`Application/Abstractions` defines `ICommand<TResult>` / `ICommandHandler<,>` and
`IQuery<TResult>` / `IQueryHandler<,>`. There's no MediatR dependency — `CommandDispatcher` and
`QueryDispatcher` (`Application/Dispatching/`) are a small, explicit, hand-rolled mediator that
resolves the right handler via reflection over the registered `IServiceProvider`. This was a
deliberate choice: it's a well-understood pattern to reimplement, and it sidesteps MediatR's
commercial licensing question entirely for what is a portfolio/reference project.

The command pipeline (`CommandDispatcher.DispatchAsync`) is exactly two steps:

1. **Validate.** If an `IValidator<TCommand>` is registered (FluentValidation), run it; a failure
   throws `FluentValidation.ValidationException`, mapped to `400` at the API edge.
2. **Idempotency**, only for commands implementing `IIdempotentCommand` (the four
   transaction-posting commands — `CreateAccount` is not scoped to an idempotency key). See below.
3. Otherwise, invoke the handler directly.

`DbUpdateConcurrencyException` from any handler's `SaveChangesAsync` is caught in exactly one
place — `CommandDispatcher.InvokeHandlerAsync` — and translated to `ConcurrencyConflictException`
(→ `409`), so no individual handler needs to know optimistic concurrency exists.

**Write side vs. read side.** Command handlers only touch `IApplicationDbContext` (EF Core) — no
raw SQL. Query handlers (`Infrastructure/Queries/`) are Dapper against Npgsql directly. The
*contracts* for queries (the `IQuery<T>` record and its result DTO) live in `Application`,
technology-agnostic; the SQL-specific *implementation* lives in `Infrastructure`. This is why
`AddHandlersFromAssembly` (in `Application`) is reused by `Infrastructure`'s DI registration to
find `IQueryHandler<,>` implementations there — the registration mechanism doesn't care which
assembly a handler lives in.

## Why one Postgres database, not a replicated read store

`AccountBalanceProjections` is a real table, updated **synchronously, in the same transaction** as
every ledger write — not an async, outbox-driven projection. Two reasons:

- The BRD's latency targets (balance reads < 20ms) require read-your-writes consistency: a GET
  immediately after a POST must reflect it. An async projection would risk exactly the race a
  reviewer would probe first.
- BR-8 (negative-balance rejection) needs the *current* balance at write time to decide whether a
  debit is allowed. Re-summing the entire journal on every debit is O(n) and gets slower as the
  ledger grows; reading one indexed projection row is O(1). The projection earns its keep on the
  write side, not just the read side.

The outbox (below) is a separate, purely additive concern for external event publishing — nothing
to do with maintaining this projection. "Balances stay correct" is a testable invariant, not an
architectural promise: `BalanceReplayTests` independently re-sums `JournalEntries` and asserts it
equals both the projection row and the API's response.

## Idempotency (BR-5)

`IdempotencyKeys.Key` is the **primary key** — that constraint, not the read-then-write logic
around it, is what actually makes concurrent duplicates safe. The flow
(`CommandDispatcher.DispatchIdempotentlyAsync`):

1. `SELECT` by key. A hit with a matching request hash (SHA-256 of the serialized command) returns
   the cached response — including a cached *rejection* (BR-5 means a retry of a request that was
   rejected must see the same rejection, not be reprocessed against possibly-changed state). A hit
   with a *different* hash is a genuine conflict (`409`) — same key, different payload.
2. A miss runs the handler inside an explicit transaction, then inserts the outcome row and commits
   both together.
3. If a truly concurrent duplicate raced past step 1 before either committed, the `INSERT` in step
   2 hits a Postgres unique-violation (`23505`). The whole transaction — including the tentative
   ledger write — rolls back, and the loser re-reads and replays the winner's now-committed row.

Under *genuinely simultaneous* duplicates, most contention actually happens earlier, on
`Account.Version` (optimistic concurrency on the account row itself) rather than on the
idempotency key — see `IdempotencyTests.ConcurrentIdenticalRetries_...` for the resulting,
slightly subtle guarantee: at most one deposit ever lands, every successful response carries the
same transaction id, and a *sequenced* retry (issued after the race has settled) reliably replays
it. A client that gets `409` is expected to retry, same as any optimistic-concurrency API.

## Optimistic concurrency (NFR)

`Account.Version` is a plain, app-visible `int` (an EF Core `IsConcurrencyToken()`, manually
incremented via `Account.IncrementVersion()`) rather than Npgsql's opaque `xmin` — the BRD names
`Version` as a field returned by `GET /accounts/{id}`, so it has to be a real, readable value.
Every command handler that posts a transaction against an account calls `IncrementVersion()` on
each account it touches, so `Version` guards concurrent *balance-affecting postings*, not just
`Freeze`/`Disable`. The deterministic proof lives in
`UnitTests/Persistence/AccountConcurrencyTests`: two `DbContext` instances load the same row, the
first `SaveChanges` wins, the second throws `DbUpdateConcurrencyException` — fast and
timing-independent, unlike an HTTP-level `Task.WhenAll` race (which `IntegrationTests/ConcurrencyTests`
also has, as a supplementary, best-effort demonstration).

## Outbox pattern

`OutboxDomainEventInterceptor` (an EF Core `SaveChangesInterceptor`) is the single choke point:
at `SavingChangesAsync`, it walks every tracked `AggregateRoot` with pending domain events and
writes them as `OutboxMessages` rows in the *same* `SaveChanges` call, then clears the events. A
handler author cannot forget to publish an event, because publishing isn't their job — raising the
event on the aggregate is enough.

`OutboxDispatcherBackgroundService` polls every few seconds (configurable via `Outbox:PollInterval`)
with `SELECT ... FOR UPDATE SKIP LOCKED`, inside its own transaction, and hands each row to
`IEventPublisher`. The default publisher just logs. Swapping in a real Kafka/RabbitMQ publisher
later is a pure DI-registration change — the interceptor, the dispatcher, and the schema don't
move. `SKIP LOCKED` costs nothing at this scale but means the dispatcher is already safe to run as
multiple instances without double-publishing, if this ever needs to scale horizontally.

## Database security model (BR-4)

"Journal entries are immutable" is enforced by more than just not writing an `UPDATE` code path.
The runtime database role (`bankledger_app`) is granted `SELECT, INSERT` on `Transactions` and
`JournalEntries` — **`UPDATE` and `DELETE` are never granted**. If application code ever tried to
mutate a posted transaction, it would fail at the database, not just fail code review.

This is why there are **two connection strings** (`ConnectionStrings:BankLedger` and
`ConnectionStrings:BankLedgerMigrations`): migrations run once at startup as the schema-owning role
(which also creates the `bankledger_app` role and its grants, in the `InitialCreate` migration's
`Up()`), and every request afterwards is served through the DI-registered `BankLedgerDbContext`,
which only ever uses the restricted role. `docker compose` and the integration-test fixture both
wire this up the same way. This is also why `CommandDispatcher.InvokeHandlerAsync`'s job of
translating EF Core exceptions matters — a stray `UPDATE` attempt surfaces as a Postgres permission
error, not silently.

## Error mapping

Handlers throw plain `DomainException` subtypes; there's no `Result<T>` monad. `DomainExceptionHandler`
(`Api/ErrorHandling/`, an ASP.NET Core `IExceptionHandler`) is the single place exceptions become
HTTP responses:

| Exception | Status | Meaning |
|---|---|---|
| `AccountNotFoundException`, `TransactionNotFoundException` | 404 | Not found |
| `FluentValidation.ValidationException` | 400 | Malformed request |
| `BadHttpRequestException` (e.g. missing `Idempotency-Key` header) | its own `StatusCode` | Framework-level binding failure |
| `ConcurrencyConflictException`, `IdempotencyKeyConflictException` | 409 | Conflicting state change |
| `CurrencyMismatchException`, `AccountNotActiveException`, `InsufficientFundsException`, `UnbalancedTransactionException`, `TransactionAlreadyReversedException` | 422 | Well-formed request, business-rule violation |
| `IdempotentReplayException` | mirrors the *original* exception's status, by type name | BR-5: a replay must return the same status the first attempt got |

## Business rules — where each one is enforced

| Rule | Enforced in |
|---|---|
| BR-1 Account must exist before posting | Command handlers load the account via `IApplicationDbContext`; `null` → `AccountNotFoundException` |
| BR-2 Currencies must match for transfers | `TransferFundsCommandHandler` (fast check) and `Transaction.Transfer` (domain invariant) |
| BR-3 Every transaction balances | `Transaction`'s private constructor — see [Domain model](#domain-model) |
| BR-4 Journal entries immutable | `JournalEntry`'s `internal` constructors + no mutator on `Transaction.Entries` + [database-level `REVOKE`](#database-security-model-br-4) |
| BR-5 Duplicate idempotency key → original response | [Idempotency](#idempotency-br-5) |
| BR-6 Frozen accounts cannot be debited | `Account.EnsureCanBeDebited()` |
| BR-7 Closed/disabled accounts reject new transactions | `Account.EnsureCanBeCredited()` / `EnsureCanBeDebited()` — "closed" and "disabled" are the same status in this system, see the note in `AccountStatus.cs` |
| BR-8 Negative balances may be disallowed per account type | `Account.AllowNegativeBalance`, checked in `LedgerPosting.ApplyDebitAsync` |

## Testing strategy

- **`UnitTests`**: pure `Domain` behavior (no I/O), FluentValidation validator rules, the
  `CommandDispatcher` pipeline against a substituted `IApplicationDbContext`, and the deterministic
  EF Core concurrency-token test (against the `InMemory` provider — acceptable here because what's
  under test is EF Core's generic concurrency mechanism, not Postgres-specific SQL).
- **`IntegrationTests`**: one Testcontainers Postgres per test *assembly* (not per test — this
  matters for CI speed), with the app started through its real `WebApplicationFactory` boot path
  (so migrations, role creation, and grants all run for real). Respawn truncates all tables between
  tests and the fixture re-seeds the suspense accounts, since Respawn has no notion of "seed data."
  Never uses the EF Core `InMemory` provider here — unique constraints, `jsonb`, role permissions,
  and `FOR UPDATE SKIP LOCKED` are exactly what's under test.

Three real bugs were only caught by running against a real Postgres under this test suite (and one
round of manual end-to-end poking before it existed): a unique index that accidentally constrained
*all* accounts to one-per-currency instead of just suspense accounts; the reversal-mutates-the-original
issue described above; and a missing `DbUpdateConcurrencyException → ConcurrencyConflictException`
translation that only showed up under genuine concurrent load. All three are exactly the class of
bug a portfolio project's test suite exists to catch.

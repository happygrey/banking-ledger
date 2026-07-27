# HappyGrey.BankLedger.UnitTests

Fast, no-I/O(-ish) tests: pure `Domain` behavior, `Application` validators and the dispatcher
pipeline, and one deterministic persistence-level concurrency test. No Docker required — this
project runs in milliseconds.

```bash
dotnet test tests/HappyGrey.BankLedger.UnitTests
```

## Layout

```
Domain/
  MoneyTests.cs           Currency-checked arithmetic, equality
  AccountTests.cs          Freeze/Disable transitions, EnsureCanBeCredited/Debited per status
  TransactionTests.cs       Deposit/Withdraw/Transfer entry shapes, domain events, reversal
                             (mirrors entries, doesn't mutate the original, rejects reversing a reversal)

Application/
  Validators/               One test class per FluentValidation validator that has a non-trivial rule
                             (e.g. TransferFundsCommandValidator's "source != destination")
  Dispatching/CommandDispatcherTests.cs
                             Exercises the pipeline (validate -> handler) against a throwaway
                             ServiceCollection + a substituted IApplicationDbContext — deliberately
                             does NOT cover idempotency/concurrency here, since those need a real
                             database; see IntegrationTests for those

Persistence/
  AccountConcurrencyTests.cs   The primary proof of optimistic concurrency: two DbContext instances
                                (EF Core InMemory provider) load the same Account, the first
                                SaveChanges wins, the second throws DbUpdateConcurrencyException.
                                Deterministic and fast — no HTTP timing race involved.
```

## Why `InMemory` here, when `docs/ARCHITECTURE.md` says never to use it

`IntegrationTests` avoids EF Core's `InMemory` provider because it can't exercise
Postgres-specific behavior (unique constraints, `jsonb`, role permissions, `FOR UPDATE SKIP
LOCKED`). `AccountConcurrencyTests` is different: it's testing EF Core's own generic
concurrency-token mechanism (`IsConcurrencyToken()` → `DbUpdateConcurrencyException`), which
`InMemory` genuinely implements the same way relational providers do. Using it here trades a
tiny bit of realism for a test that runs in milliseconds instead of needing a container — the
right trade for what's actually being verified.

## Adding a test

- New domain behavior → `Domain/`, no mocking, construct real aggregates.
- New validator → `Application/Validators/`, one `[Fact]`/`[Theory]` per rule that could plausibly
  regress.
- Something involving the database, HTTP, or true concurrency → that's `IntegrationTests`, not here.

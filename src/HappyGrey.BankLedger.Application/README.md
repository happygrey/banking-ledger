# HappyGrey.BankLedger.Application

The CQRS layer: commands, queries, the dispatcher pipeline, and the persistence *interfaces* that
`Infrastructure` implements. Depends only on `Domain` (plus `Microsoft.EntityFrameworkCore`, for
the `IApplicationDbContext` seam — see below) and `FluentValidation`.

See [docs/ARCHITECTURE.md](../../docs/ARCHITECTURE.md#cqrs-and-the-command-dispatcher) for the
design rationale behind the hand-rolled dispatcher and the write/read split.

## Layout

```
Abstractions/
  ICommand.cs, ICommandHandler.cs, ICommandDispatcher.cs
  IQuery.cs, IQueryHandler.cs, IQueryDispatcher.cs
  IIdempotentCommand.cs             Marker for the four transaction-posting commands
  IEventPublisher.cs, IDateTimeProvider.cs, Unit.cs

Dispatching/
  CommandDispatcher.cs               Validate -> idempotency -> handler; the interesting file in this project
  QueryDispatcher.cs                  Validate -> handler

Persistence/
  IApplicationDbContext.cs           DbSets + SaveChanges/transaction control — the write-side seam
  IDbConnectionFactory.cs             Opens ADO.NET connections for the Dapper read side
  AccountBalanceProjection.cs, OutboxMessage.cs, IdempotencyKey.cs, IdempotencyOutcomeType.cs
                                       Persistence-only models (not domain aggregates — plain POCOs)

Accounts/
  Commands/CreateAccount/, FreezeAccount/, DisableAccount/    Command + Handler + Validator, one folder each
  Queries/GetAccount/, GetAccountBalance/                       Query + DTO (implementation lives in Infrastructure)

Transactions/
  LedgerPosting.cs                    Shared debit/credit projection update + BR-8 check, used by every posting command
  Commands/DepositFunds/, WithdrawFunds/, TransferFunds/, ReverseTransaction/
  Queries/GetTransactionHistory/       Query + paging/sorting types + DTO

DependencyInjection/
  ApplicationServiceCollectionExtensions.cs   AddApplication(); also exposes AddHandlersFromAssembly,
                                                reused by Infrastructure to register its query handlers
```

## Why `IApplicationDbContext` references `Microsoft.EntityFrameworkCore`

This is the one place `Application` isn't purely "Domain + nothing." `IApplicationDbContext`
exposes `DbSet<T>` properties and `SaveChangesAsync`/`BeginTransactionAsync` — a well-known,
pragmatic Clean Architecture pattern (the same one Jason Taylor's Clean Architecture template
uses): `Application` stays agnostic of *which* relational database or provider is behind it
(Postgres, SQL Server, whatever), but accepts a dependency on EF Core itself as the persistence
abstraction. There is deliberately **no** generic `IRepository<T>`/`IUnitOfWork` layered on top —
`DbContext` already *is* both.

## Reading order

1. `Abstractions/ICommand.cs` + `ICommandHandler.cs` — the whole CQRS contract is about ten lines.
2. `Dispatching/CommandDispatcher.cs` — read `DispatchAsync` and `DispatchIdempotentlyAsync`
   together; this is the most load-bearing file in the project.
3. Pick one full vertical slice, e.g. `Transactions/Commands/DepositFunds/` (Command + Validator +
   Handler) — every other command follows the same three-file shape.
4. `Transactions/LedgerPosting.cs` — shared by Deposit/Withdraw/Transfer/Reverse; this is where
   BR-8 actually lives.

## Adding a new command or query

1. New folder under the right aggregate (`Accounts/Commands/...` or `Transactions/Queries/...`).
2. `{Name}Command.cs` (or `Query.cs`) — a `sealed record` implementing `ICommand<TResult>` /
   `IQuery<TResult>`. Implement `IIdempotentCommand` too if it posts a transaction.
3. `{Name}CommandValidator.cs` — optional but expected; the dispatcher finds it via DI, you don't
   wire it up manually.
4. `{Name}CommandHandler.cs` implementing `ICommandHandler<TCommand, TResult>` — for queries, the
   handler is a Dapper implementation and lives in `Infrastructure/Queries/` instead, since SQL is
   an infrastructure concern.

No manual DI registration is needed for any of the above — `AddHandlersFromAssembly` finds every
`ICommandHandler<,>`/`IQueryHandler<,>` implementation by reflection, and FluentValidation's
`AddValidatorsFromAssembly` does the same for validators.

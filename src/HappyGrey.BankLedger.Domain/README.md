# HappyGrey.BankLedger.Domain

The domain model. Zero package dependencies — no EF Core, no ASP.NET Core, nothing but the .NET
BCL. If you're trying to understand *what the ledger actually guarantees*, start here; everything
else in the solution exists to move data in and out of these types safely.

See [docs/ARCHITECTURE.md](../../docs/ARCHITECTURE.md#domain-model) for the design rationale
(why `Transaction`'s constructor is private, why there's a system suspense account, why reversal
doesn't mutate the original). This file is the map of *where things are*.

## Layout

```
Accounts/
  Account.cs                    Aggregate root: status, version, behavior (Freeze/Disable/EnsureCanBe*)
  AccountId.cs                  Value object wrapping Guid
  AccountStatus.cs               Active | Frozen | Disabled
  AccountType.cs                  Customer | SystemSuspense
  SystemSuspenseAccountIds.cs    Deterministic per-currency IDs for the seeded suspense accounts

Transactions/
  Transaction.cs                 Aggregate root: private ctor + Deposit/Withdraw/Transfer/Reverse factories
  JournalEntry.cs                 Immutable ledger line; internal constructors (only Transaction can create one)
  JournalEntryId.cs, TransactionId.cs   Value objects
  TransactionType.cs               Deposit | Withdrawal | Transfer | Reversal
  JournalDirection.cs               Debit | Credit (+ Opposite() extension, used by Reverse)
  Events/                           TransactionPosted, FundsDeposited, FundsWithdrawn, FundsTransferred, TransactionReversed

Common/
  Money.cs                        Value type: decimal Amount + Currency, currency-checked arithmetic
  Currency.cs                      Closed enum (Usd, Eur, Gbp) — no FX in this system
  AggregateRoot.cs                  Base class: DomainEvents collection, Raise/ClearDomainEvents
  IDomainEvent.cs, DomainEvent.cs    Event marker interface + base record (EventId, OccurredAt)

Exceptions/
  DomainException.cs               Base type for everything below
  AccountNotFoundException.cs, TransactionNotFoundException.cs
  CurrencyMismatchException.cs, AccountNotActiveException.cs, InsufficientFundsException.cs
  UnbalancedTransactionException.cs, TransactionAlreadyReversedException.cs
  ConcurrencyConflictException.cs, IdempotencyKeyConflictException.cs, IdempotentReplayException.cs
```

## Reading order for a new contributor

1. `Common/Money.cs` — the simplest value object, sets the pattern for the rest.
2. `Accounts/Account.cs` — small aggregate, shows the private-constructor-plus-static-factory shape.
3. `Transactions/Transaction.cs` — the interesting one. Read `EnsureBalanced` and the four factory
   methods together; that's BR-2 and BR-3 in about 40 lines.
4. `Transactions/JournalEntry.cs` — note the `internal` constructors before assuming you can build
   one directly from another project (you can't; `Application`/`Infrastructure` only ever read
   entries off a `Transaction`).

## Conventions

- **Value objects are `readonly record struct`** (`Money`, `AccountId`, `TransactionId`,
  `JournalEntryId`) — cheap, immutable, structural equality for free.
- **Aggregates are `sealed class`** with `private set` properties and a private materialization
  constructor for EF Core, plus named static factories for every way a valid instance can come
  into existence. There is no public parameterless constructor and no public property setter
  anywhere in this project.
- **Exceptions carry the data needed to explain themselves** (e.g. `AccountNotActiveException` has
  both the `AccountId` and the `AccountStatus`) rather than just a message string, so a catch site
  further up the stack (see `Api/ErrorHandling/DomainExceptionHandler.cs`) can make decisions
  without string-parsing.
- `[assembly: InternalsVisibleTo("HappyGrey.BankLedger.UnitTests")]` (`AssemblyInfo.cs`) exists
  solely so unit tests can exercise `JournalEntry`'s internal factories directly; nothing in
  `Application` or `Infrastructure` gets extra access.

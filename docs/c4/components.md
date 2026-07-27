# Level 3 — Component

Inside the API container. Solid arrows are synchronous in-process calls on the request path;
the outbox dispatcher runs on its own timer, independent of any request.

```mermaid
C4Component
    title Component diagram — Banking Ledger API container

    Person(consumer, "API Consumer")

    Container_Boundary(api, "Banking Ledger API") {
        Component(endpoints, "Minimal API Endpoints", "Api/Endpoints", "Account & Transaction HTTP endpoints; binds requests, extracts Idempotency-Key")
        Component(errorHandler, "DomainExceptionHandler", "Api/ErrorHandling (IExceptionHandler)", "Maps DomainException subtypes to ProblemDetails responses")

        Component(cmdDispatch, "CommandDispatcher", "Application/Dispatching", "Validate -> Idempotency check -> Handler; translates DbUpdateConcurrencyException")
        Component(qryDispatch, "QueryDispatcher", "Application/Dispatching", "Validate -> Handler")
        Component(validators, "FluentValidation Validators", "Application/**/Commands, Queries", "One per command/query")

        Component(cmdHandlers, "Command Handlers", "Application/Accounts, Transactions/Commands", "CreateAccount, Freeze, Disable, Deposit, Withdraw, Transfer, Reverse")
        Component(qryHandlers, "Query Handlers", "Infrastructure/Queries (Dapper)", "GetAccount, GetAccountBalance, GetTransactionHistory")

        Component(domain, "Domain Model", "Domain", "Account, Transaction, JournalEntry, Money aggregates & value objects; business rule invariants")

        Component(dbContext, "BankLedgerDbContext", "Infrastructure/Persistence (EF Core)", "Write-side persistence; runs as the least-privilege 'bankledger_app' role")
        Component(interceptor, "OutboxDomainEventInterceptor", "Infrastructure/Persistence/Interceptors", "Writes pending domain events as OutboxMessages in the same SaveChanges call")
        Component(outbox, "OutboxDispatcherBackgroundService", "Infrastructure/Outbox", "Polls unprocessed OutboxMessages (FOR UPDATE SKIP LOCKED) on a timer")
        Component(publisher, "IEventPublisher", "Infrastructure/Outbox", "Default: logs. Swappable for a real broker via DI.")
    }

    ContainerDb(db, "PostgreSQL")
    System_Ext(consumers, "Event Consumers")

    Rel(consumer, endpoints, "HTTPS/JSON")
    Rel(endpoints, cmdDispatch, "Dispatches commands")
    Rel(endpoints, qryDispatch, "Dispatches queries")
    Rel(endpoints, errorHandler, "Unhandled exceptions", "IExceptionHandler pipeline")

    Rel(cmdDispatch, validators, "Resolves & runs")
    Rel(qryDispatch, validators, "Resolves & runs")
    Rel(cmdDispatch, cmdHandlers, "Invokes via reflection")
    Rel(qryDispatch, qryHandlers, "Invokes via reflection")

    Rel(cmdHandlers, domain, "Loads aggregates, calls factories/behavior methods")
    Rel(cmdHandlers, dbContext, "Reads/writes via IApplicationDbContext")
    Rel(qryHandlers, db, "Parameterized SQL", "Dapper/Npgsql")

    Rel(dbContext, interceptor, "SavingChangesAsync")
    Rel(dbContext, db, "INSERT/SELECT only on Transactions & JournalEntries", "Npgsql")

    Rel(outbox, db, "Polls & marks processed", "Npgsql")
    Rel(outbox, publisher, "Hands off each message")
    Rel(publisher, consumers, "Publishes")
```

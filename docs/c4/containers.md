# Level 2 — Container

Two containers: the API process and PostgreSQL. The outbox dispatcher is drawn as part of the API
container because it runs in-process as an ASP.NET Core `BackgroundService`, not as a separate
deployable — there's no message broker in this deployment yet (see
[docs/ARCHITECTURE.md](../ARCHITECTURE.md#outbox-pattern)).

```mermaid
C4Container
    title Container diagram — Banking Ledger

    Person(consumer, "API Consumer")

    System_Boundary(ledger, "Banking Ledger") {
        Container(api, "Banking Ledger API", "ASP.NET Core 10, Minimal APIs", "REST endpoints, CQRS command/query dispatch, validation, error mapping, and the outbox dispatcher background service")
        ContainerDb(db, "PostgreSQL", "PostgreSQL 16", "Accounts, Transactions, JournalEntries, AccountBalanceProjections, OutboxMessages, IdempotencyKeys")
    }

    System_Ext(consumers, "Event Consumers", "Future Kafka/RabbitMQ — IEventPublisher currently just logs")

    Rel(consumer, api, "HTTPS/JSON", "REST + OpenAPI")
    Rel(api, db, "Writes via EF Core (least-privilege role, no UPDATE/DELETE on the ledger tables); reads via Dapper", "Npgsql")
    Rel(api, db, "Runs migrations as a separate, schema-owning role on startup", "Npgsql")
    Rel(api, consumers, "Publishes domain events polled from the outbox", "future: Kafka/RabbitMQ")
```

The two Npgsql relationships to PostgreSQL use **different database roles** on purpose — see
[Database security model](../ARCHITECTURE.md#database-security-model-br-4). This is a deliberate,
BR-4-motivated split, not incidental.

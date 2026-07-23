# Banking Ledger

A production-grade, double-entry financial ledger service. It is the source of truth for account
balances and exposes a REST API that other financial systems can consume — it records monetary
events reliably and guarantees accounting correctness. It does not move money; a payment gateway,
card issuer, or FX engine would sit in front of it in a real deployment (see [Scope](#scope)).

Built to demonstrate senior backend engineering practice: domain-driven design, double-entry
accounting, CQRS, an event-sourced-style immutable journal, idempotency, optimistic concurrency,
the outbox pattern, and defense-in-depth (the ledger tables are immutable at the database level,
not just by application convention).

See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) for the full engineering write-up and
[docs/c4/](docs/c4/README.md) for C4 model diagrams.

## Quick start

```bash
docker compose up
```

This builds the API image, starts PostgreSQL, applies EF Core migrations automatically on startup,
and serves the API on `http://localhost:8080`. Interactive API docs (Scalar) are available at
`/scalar` when running in the `Development` environment; the OpenAPI document itself is at
`/openapi/v1.json`. A liveness/readiness check is at `/health`.

```bash
# Create an account
curl -X POST http://localhost:8080/accounts \
  -H "Content-Type: application/json" \
  -d '{"currency":"Usd"}'

# Deposit funds (Idempotency-Key is required on every transaction-posting endpoint)
curl -X POST http://localhost:8080/transactions/deposits \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: $(uuidgen)" \
  -d '{"accountId":"<id from above>","amount":100,"currency":"Usd"}'

# Check the balance
curl http://localhost:8080/accounts/<id>/balance
```

## Running locally without Docker

```bash
dotnet build
dotnet test                 # unit tests + integration tests (needs Docker running, for Testcontainers)
docker compose up -d postgres
dotnet run --project src/HappyGrey.BankLedger.Api
```

## Solution layout

```
src/
  HappyGrey.BankLedger.Domain/         # Aggregates, value objects, domain events — no dependencies
  HappyGrey.BankLedger.Application/    # CQRS commands/queries, dispatcher pipeline, validators
  HappyGrey.BankLedger.Infrastructure/ # EF Core, migrations, Dapper reads, outbox
  HappyGrey.BankLedger.Api/            # Minimal API endpoints, composition root, Dockerfile
tests/
  HappyGrey.BankLedger.UnitTests/         # Domain, validators, dispatcher pipeline, concurrency
  HappyGrey.BankLedger.IntegrationTests/  # Full HTTP surface against a real Postgres (Testcontainers)
```

Each project has its own `README.md` describing its responsibility and internal structure.

## Scope

The system creates accounts, records transactions (deposit/withdrawal/transfer/reversal),
maintains the journal, calculates balances, publishes domain events, and serves transaction
history. It explicitly does **not** handle payment processing, authentication, card issuing, FX,
AML/KYC, or fraud detection — those are assumed to be external systems in a real deployment, and
this project's [context diagram](docs/c4/context.md) shows them as out of scope.

## Tech stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core 10 (Minimal APIs), C# |
| Database | PostgreSQL 16 |
| Write ORM | EF Core 10 |
| Read queries | Dapper |
| Validation | FluentValidation |
| Messaging | Outbox pattern (logs by default; Kafka/RabbitMQ-ready via `IEventPublisher`) |
| Testing | xUnit, FluentAssertions, NSubstitute, Testcontainers |
| Deployment | Docker Compose |
| CI | GitHub Actions |

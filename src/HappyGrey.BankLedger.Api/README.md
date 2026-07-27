# HappyGrey.BankLedger.Api

The composition root and HTTP surface. Minimal APIs, not controllers — endpoint groups per
aggregate, thin handlers that only translate HTTP ↔ commands/queries, no business logic.

## Layout

```
Program.cs                    Composition root: DI registration, JSON options, exception handling,
                                OpenAPI/Scalar, health check, migration bootstrap. `public partial
                                class Program;` at the bottom exists so IntegrationTests' 
                                WebApplicationFactory<Program> can target it.

Endpoints/
  AccountEndpoints.cs           POST /accounts, GET /accounts/{id}, POST .../disable, POST .../freeze,
                                  GET .../balance, GET .../transactions (paged/filtered/sorted)
  TransactionEndpoints.cs        POST /transactions/{deposits,withdrawals,transfers}, POST /transactions/{id}/reversals
                                  Idempotency-Key is a required, non-nullable [FromHeader] parameter —
                                  ASP.NET Core's built-in required-parameter binding returns 400 on a
                                  missing header for free, no custom filter needed

Contracts/
  Accounts/CreateAccountRequest.cs
  Transactions/DepositRequest.cs, WithdrawRequest.cs, TransferRequest.cs, TransactionCreatedResponse.cs
                                  Thin HTTP request/response shapes. Read responses reuse
                                  Application's DTOs directly (AccountDto, AccountBalanceDto,
                                  PagedResult<TransactionHistoryItemDto>) rather than duplicating them.

ErrorHandling/DomainExceptionHandler.cs
                                  The only place a DomainException becomes an HTTP status code —
                                  see docs/ARCHITECTURE.md's error-mapping table

Serialization/
  AccountIdJsonConverter.cs, TransactionIdJsonConverter.cs
                                  Serialize the Domain's Guid-wrapping value objects as plain GUID
                                  strings instead of System.Text.Json's default `{"value":"..."}`
```

Enums serialize as strings (`JsonStringEnumConverter`, registered in `Program.cs`) — a client sends
`"currency": "Usd"`, not a magic number.

## Adding an endpoint

Endpoints are thin on purpose: bind the request, construct a command/query, `await dispatcher.DispatchAsync(...)`,
map the result to `Results.Ok`/`Created`/`NoContent`. Any business-rule rejection should already be
a `DomainException` thrown from `Application`/`Domain` — if you find yourself writing an `if` that
returns a specific status code from inside an endpoint handler, that check probably belongs in a
validator or a domain method instead, so it's enforced identically for every caller (and unit
testable without spinning up ASP.NET Core).

## Local development

```bash
docker compose up -d postgres     # Postgres only, for local iteration
dotnet run --project src/HappyGrey.BankLedger.Api
```

`appsettings.json` points `ConnectionStrings:BankLedger`/`BankLedgerMigrations` at
`localhost:5432` with the same credentials `compose.yaml` provisions, so this works against the
Postgres started above without further configuration. `/scalar` (Development environment only)
gives you an interactive client against the running OpenAPI document.

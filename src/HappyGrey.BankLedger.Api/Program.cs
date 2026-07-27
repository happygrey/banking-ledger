using System.Text.Json.Serialization;
using HappyGrey.BankLedger.Api.Endpoints;
using HappyGrey.BankLedger.Api.ErrorHandling;
using HappyGrey.BankLedger.Api.Serialization;
using HappyGrey.BankLedger.Application.DependencyInjection;
using HappyGrey.BankLedger.Infrastructure.DependencyInjection;
using HappyGrey.BankLedger.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.Converters.Add(new AccountIdJsonConverter());
    options.SerializerOptions.Converters.Add(new TransactionIdJsonConverter());
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure();

builder.Services.AddExceptionHandler<DomainExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks().AddDbContextCheck<BankLedgerDbContext>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthChecks("/health");
app.MapAccountEndpoints();
app.MapTransactionEndpoints();

// Migrations run as the schema-owning role via a separate, more-privileged connection string; the
// DI-registered BankLedgerDbContext above (and every request handled afterwards) uses the
// least-privilege "BankLedger" connection, which was never granted UPDATE/DELETE on the ledger
// tables (see the InitialCreate migration) — real BR-4 enforcement, not just app-level convention.
var migrationsConnectionString = app.Configuration.GetConnectionString("BankLedgerMigrations")
    ?? throw new InvalidOperationException("Connection string 'BankLedgerMigrations' is not configured.");

var migratorOptions = new DbContextOptionsBuilder<BankLedgerDbContext>()
    .UseNpgsql(migrationsConnectionString)
    .Options;

await using (var migratorContext = new BankLedgerDbContext(migratorOptions))
{
    await migratorContext.Database.MigrateAsync();
}

app.Run();

public partial class Program;

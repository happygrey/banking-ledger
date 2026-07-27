using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace HappyGrey.BankLedger.IntegrationTests.Fixtures;

public sealed class BankLedgerWebApplicationFactory(string adminConnectionString, string appConnectionString)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:BankLedger"] = appConnectionString,
                ["ConnectionStrings:BankLedgerMigrations"] = adminConnectionString,
                // Tests drive the outbox dispatcher deterministically via DispatchPendingAsync
                // instead of racing the background timer (see OutboxDispatcherTests).
                ["Outbox:PollInterval"] = "01:00:00",
            });
        });
    }
}

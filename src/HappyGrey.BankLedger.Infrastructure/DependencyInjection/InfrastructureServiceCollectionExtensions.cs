using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.DependencyInjection;
using HappyGrey.BankLedger.Application.Persistence;
using HappyGrey.BankLedger.Infrastructure.Clock;
using HappyGrey.BankLedger.Infrastructure.Outbox;
using HappyGrey.BankLedger.Infrastructure.Persistence;
using HappyGrey.BankLedger.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HappyGrey.BankLedger.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<OutboxDomainEventInterceptor>();

        // Connection string is resolved lazily from the request-time IServiceProvider's
        // IConfiguration, not captured at registration time — WebApplicationFactory-style test
        // config overrides are layered in after Program.cs's top-level statements start running,
        // so an eager capture here would silently keep using the pre-override value.
        services.AddDbContext<BankLedgerDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IConfiguration>().GetConnectionString("BankLedger")
                    ?? throw new InvalidOperationException("Connection string 'BankLedger' is not configured."))
                .AddInterceptors(sp.GetRequiredService<OutboxDomainEventInterceptor>()));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<BankLedgerDbContext>());
        services.AddScoped<IDbConnectionFactory, NpgsqlDbConnectionFactory>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddSingleton<IEventPublisher, LoggingEventPublisher>();

        services.AddOptions<OutboxDispatcherOptions>()
            .Configure<IConfiguration>((options, configuration) => configuration.GetSection("Outbox").Bind(options));
        services.AddSingleton<OutboxDispatcherBackgroundService>();
        services.AddHostedService(sp => sp.GetRequiredService<OutboxDispatcherBackgroundService>());

        services.AddHandlersFromAssembly(typeof(InfrastructureServiceCollectionExtensions).Assembly, typeof(IQueryHandler<,>));

        return services;
    }
}

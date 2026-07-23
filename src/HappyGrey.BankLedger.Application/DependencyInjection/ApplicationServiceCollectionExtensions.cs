using System.Reflection;
using FluentValidation;
using HappyGrey.BankLedger.Application.Abstractions;
using HappyGrey.BankLedger.Application.Dispatching;
using Microsoft.Extensions.DependencyInjection;

namespace HappyGrey.BankLedger.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(ApplicationServiceCollectionExtensions).Assembly;

        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, QueryDispatcher>();

        services.AddHandlersFromAssembly(assembly, typeof(ICommandHandler<,>));
        services.AddValidatorsFromAssembly(assembly);

        return services;
    }

    /// <summary>Reflection-based handler registration — avoids pulling in a scanning library just for this.</summary>
    public static IServiceCollection AddHandlersFromAssembly(this IServiceCollection services, Assembly assembly, Type openGenericHandlerInterface)
    {
        var registrations = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false })
            .SelectMany(t => t.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == openGenericHandlerInterface)
                .Select(i => (Service: i, Implementation: t)));

        foreach (var (service, implementation) in registrations)
            services.AddScoped(service, implementation);

        return services;
    }
}

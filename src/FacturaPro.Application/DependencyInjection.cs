using FacturaPro.Application.Messaging;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FacturaPro.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddScoped<ISender, Sender>();
        services.AddValidatorsFromAssembly(assembly);

        // Registra todos los handlers de comandos y consultas del ensamblado.
        var handlerInterfaces = new[] { typeof(ICommandHandler<,>), typeof(IQueryHandler<,>) };
        foreach (var type in assembly.GetTypes().Where(t => t is { IsAbstract: false, IsInterface: false }))
            foreach (var itf in type.GetInterfaces().Where(i => i.IsGenericType && handlerInterfaces.Contains(i.GetGenericTypeDefinition())))
                services.AddScoped(itf, type);

        return services;
    }
}

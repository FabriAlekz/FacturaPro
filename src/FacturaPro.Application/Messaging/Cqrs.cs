using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FacturaPro.Application.Messaging;

/// <summary>Petición que cambia el estado del sistema.</summary>
public interface ICommand<TResult>;

/// <summary>Petición de solo lectura.</summary>
public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken ct);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken ct);
}

public interface ISender
{
    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default);
    Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken ct = default);
}

/// <summary>
/// Dispatcher CQRS: ejecuta los validadores de FluentValidation de la petición y
/// luego su handler. Reemplaza a MediatR con unas pocas líneas.
/// </summary>
public sealed class Sender(IServiceProvider services) : ISender
{
    public async Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        await ValidateAsync(command, ct);
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));
        dynamic handler = services.GetRequiredService(handlerType);
        return await handler.Handle((dynamic)command, ct);
    }

    public async Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        await ValidateAsync(query, ct);
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));
        dynamic handler = services.GetRequiredService(handlerType);
        return await handler.Handle((dynamic)query, ct);
    }

    private async Task ValidateAsync(object request, CancellationToken ct)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(request.GetType());
        var validators = services.GetServices(validatorType).Cast<IValidator>();
        var context = new ValidationContext<object>(request);
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
            failures.AddRange((await validator.ValidateAsync(context, ct)).Errors);
        if (failures.Count > 0) throw new ValidationException(failures);
    }
}

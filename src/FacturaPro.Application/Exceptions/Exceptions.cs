namespace FacturaPro.Application.Exceptions;

public sealed class NotFoundException(string entity, object key)
    : Exception($"{entity} '{key}' no existe.");

public sealed class UnauthorizedException(string message) : Exception(message);

public sealed class ConflictException(string message) : Exception(message);

using System.Data.Common;
using FacturaPro.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FacturaPro.Infrastructure.Persistence;

/// <summary>
/// Al abrir cada conexión escribe el TenantId en SESSION_CONTEXT de SQL Server.
/// La política de Row-Level Security usa ese valor para filtrar filas, así que
/// aunque una consulta olvide el filtro de EF Core, SQL Server no devuelve datos de otra empresa.
/// </summary>
public sealed class TenantSessionContextInterceptor(ICurrentUser currentUser) : DbConnectionInterceptor
{
    public override async Task ConnectionOpenedAsync(DbConnection connection, ConnectionEndEventData eventData, CancellationToken ct = default)
    {
        await using var cmd = CreateCommand(connection);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var cmd = CreateCommand(connection);
        cmd.ExecuteNonQuery();
    }

    private DbCommand CreateCommand(DbConnection connection)
    {
        var cmd = connection.CreateCommand();
        cmd.CommandText = "EXEC sp_set_session_context @key = N'TenantId', @value = @tenantId;";
        var p = cmd.CreateParameter();
        p.ParameterName = "@tenantId";
        p.Value = currentUser.IsAuthenticated ? currentUser.TenantId : DBNull.Value;
        cmd.Parameters.Add(p);
        return cmd;
    }
}

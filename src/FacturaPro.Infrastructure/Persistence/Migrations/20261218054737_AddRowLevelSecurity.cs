using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacturaPro.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Segunda capa de aislamiento multi-tenant: Row-Level Security de SQL Server.
    /// Cada conexión declara su TenantId en SESSION_CONTEXT (TenantSessionContextInterceptor)
    /// y SQL Server filtra las filas aunque la consulta no lo haga.
    /// La tabla Users queda fuera porque el login busca el usuario antes de conocer el tenant.
    /// </summary>
    public partial class AddRowLevelSecurity : Migration
    {
        private static readonly string[] Tables = ["Customers", "Products", "Invoices"];

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SCHEMA Security;");

            migrationBuilder.Sql("""
                CREATE FUNCTION Security.fn_TenantPredicate(@TenantId uniqueidentifier)
                RETURNS TABLE
                WITH SCHEMABINDING
                AS
                RETURN SELECT 1 AS Permitido
                WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS uniqueidentifier)
                   OR CAST(SESSION_CONTEXT(N'BypassRls') AS int) = 1;
                """);

            var predicates = string.Join(",\n", Tables.SelectMany(t => new[]
            {
                $"ADD FILTER PREDICATE Security.fn_TenantPredicate(TenantId) ON dbo.{t}",
                $"ADD BLOCK PREDICATE Security.fn_TenantPredicate(TenantId) ON dbo.{t} AFTER INSERT"
            }));

            migrationBuilder.Sql($"CREATE SECURITY POLICY Security.TenantPolicy\n{predicates}\nWITH (STATE = ON);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP SECURITY POLICY IF EXISTS Security.TenantPolicy;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS Security.fn_TenantPredicate;");
            migrationBuilder.Sql("DROP SCHEMA IF EXISTS Security;");
        }
    }
}

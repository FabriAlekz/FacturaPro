using FacturaPro.Application.Abstractions;
using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Infrastructure.Persistence;

/// <summary>Datos de demostración: dos empresas para comprobar el aislamiento multi-tenant.</summary>
public static class DbSeeder
{
    public const string DemoPassword = "Demo123!";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, IClock clock)
    {
        if (await db.Tenants.AnyAsync()) return;

        // El seeder escribe datos de varias empresas: activa el bypass de RLS solo en esta conexión.
        await db.Database.OpenConnectionAsync();
        await db.Database.ExecuteSqlRawAsync("EXEC sp_set_session_context @key = N'BypassRls', @value = 1;");

        var andina = new Tenant("20601234567", "Comercial Andina S.A.C.", "Av. Arequipa 1234, Lima");
        var pacifico = new Tenant("20509876543", "Distribuidora Pacífico E.I.R.L.", "Jr. Callao 456, Callao");
        db.Tenants.AddRange(andina, pacifico);

        var hash = hasher.Hash(DemoPassword);
        db.Users.AddRange(
            new User(andina.Id, "admin@andina.pe", "Ana Torres", hash, UserRole.Admin),
            new User(andina.Id, "ventas@andina.pe", "Luis Quispe", hash, UserRole.Vendedor),
            new User(andina.Id, "contador@andina.pe", "María Rojas", hash, UserRole.Contador),
            new User(pacifico.Id, "admin@pacifico.pe", "Jorge Salas", hash, UserRole.Admin));

        var clientes = new[]
        {
            new Customer(andina.Id, TipoDocumentoIdentidad.RUC, "20100047218", "Minera Los Andes S.A.", "compras@losandes.pe"),
            new Customer(andina.Id, TipoDocumentoIdentidad.RUC, "20512345671", "Constructora Lima Norte S.A.C.", "logistica@limanorte.pe"),
            new Customer(andina.Id, TipoDocumentoIdentidad.DNI, "45871236", "Carlos Mendoza Ruiz", null),
            new Customer(andina.Id, TipoDocumentoIdentidad.DNI, "70214589", "Rosa Huamán Flores", "rosa.h@gmail.com"),
        };
        db.Customers.AddRange(clientes);
        db.Customers.Add(new Customer(pacifico.Id, TipoDocumentoIdentidad.RUC, "20600011122", "Bodega El Puerto S.A.C.", null));

        var productos = new[]
        {
            new Product(andina.Id, "LAP-001", "Laptop Lenovo ThinkPad E14 16GB", 3150.00m, 80),
            new Product(andina.Id, "MON-024", "Monitor LG 24\" Full HD", 520.00m, 150),
            new Product(andina.Id, "TEC-010", "Teclado mecánico Logitech", 185.50m, 200),
            new Product(andina.Id, "MOU-005", "Mouse inalámbrico Logitech M185", 42.00m, 400),
            new Product(andina.Id, "IMP-003", "Impresora Epson EcoTank L3250", 690.00m, 60),
            new Product(andina.Id, "CAB-HDM", "Cable HDMI 2m", 18.90m, 12),
        };
        db.Products.AddRange(productos);
        db.Products.Add(new Product(pacifico.Id, "ARR-050", "Arroz Costeño 50kg", 160.00m, 200));

        // Historial de ventas de los últimos 45 días para que el dashboard tenga datos.
        var random = new Random(42);
        var ahora = clock.Now;
        int factura = 0, boleta = 0;
        for (var d = 45; d >= 0; d--)
        {
            var fecha = ahora.Date.AddDays(-d).AddHours(9 + random.Next(0, 9));
            if (fecha > ahora) continue; // sin comprobantes con hora futura
            for (var n = 0; n < random.Next(1, 4); n++)
            {
                var cliente = clientes[random.Next(clientes.Length)];
                var tipo = cliente.TipoDocumento == TipoDocumentoIdentidad.RUC ? TipoComprobante.Factura : TipoComprobante.Boleta;
                var correlativo = tipo == TipoComprobante.Factura ? ++factura : ++boleta;
                var lineas = productos.Where(p => p.Stock > 3).OrderBy(_ => random.Next()).Take(random.Next(1, 3))
                    .Select(p => (p, Math.Min(random.Next(1, 3), p.Stock - 3))).ToList();
                if (lineas.Count == 0) continue;
                db.Invoices.Add(Invoice.Emitir(andina.Id, tipo, correlativo, cliente, lineas, fecha));
            }
        }

        await db.SaveChangesAsync();
        await db.Database.CloseConnectionAsync();
    }
}

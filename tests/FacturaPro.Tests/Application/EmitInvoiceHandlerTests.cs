using FacturaPro.Application.Exceptions;
using FacturaPro.Application.Features.Invoices;
using FacturaPro.Application.Features.Products;
using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;
using FluentAssertions;

namespace FacturaPro.Tests.Application;

public class EmitInvoiceHandlerTests
{
    private readonly Guid _tenant = Guid.NewGuid();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 18, 10, 0, 0));

    [Fact]
    public async Task Asigna_correlativos_consecutivos_por_serie()
    {
        var user = new FakeCurrentUser(_tenant);
        await using var db = TestDb.Create(user);
        var cliente = new Customer(_tenant, TipoDocumentoIdentidad.RUC, "20100047218", "Minera S.A.", null);
        var producto = new Product(_tenant, "MOU", "Mouse", 42m, 100);
        db.AddRange(cliente, producto);
        await db.SaveChangesAsync();
        var handler = new EmitInvoiceHandler(db, user, _clock);
        var command = new EmitInvoiceCommand(TipoComprobante.Factura, cliente.Id, [new EmitInvoiceLine(producto.Id, 1)]);

        var primera = await handler.Handle(command, default);
        var segunda = await handler.Handle(command, default);

        primera.Numero.Should().Be("F001-00000001");
        segunda.Numero.Should().Be("F001-00000002");
        producto.Stock.Should().Be(98);
    }

    [Fact]
    public async Task Producto_inexistente_lanza_NotFound()
    {
        var user = new FakeCurrentUser(_tenant);
        await using var db = TestDb.Create(user);
        var cliente = new Customer(_tenant, TipoDocumentoIdentidad.DNI, "45871236", "Carlos", null);
        db.Add(cliente);
        await db.SaveChangesAsync();
        var handler = new EmitInvoiceHandler(db, user, _clock);

        var act = () => handler.Handle(new EmitInvoiceCommand(TipoComprobante.Boleta, cliente.Id,
            [new EmitInvoiceLine(Guid.NewGuid(), 1)]), default);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Un_tenant_no_ve_los_productos_de_otro()
    {
        var dbName = Guid.NewGuid().ToString();
        var otroTenant = Guid.NewGuid();
        await using (var seed = TestDb.Create(new FakeCurrentUser(_tenant), dbName))
        {
            seed.AddRange(new Product(_tenant, "A-1", "Propio", 10m, 1), new Product(otroTenant, "B-1", "Ajeno", 10m, 1));
            await seed.SaveChangesAsync();
        }

        await using var db = TestDb.Create(new FakeCurrentUser(_tenant), dbName);
        var productos = await new ListProductsHandler(db).Handle(new ListProductsQuery(null), default);

        productos.Should().ContainSingle().Which.Codigo.Should().Be("A-1");
    }
}

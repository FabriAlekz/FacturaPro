using FacturaPro.Domain.Common;
using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;
using FluentAssertions;

namespace FacturaPro.Tests.Domain;

public class InvoiceTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static Customer ClienteRuc() => new(Tenant, TipoDocumentoIdentidad.RUC, "20100047218", "Minera S.A.", null);
    private static Customer ClienteDni() => new(Tenant, TipoDocumentoIdentidad.DNI, "45871236", "Carlos Ruiz", null);

    [Fact]
    public void Emitir_calcula_IGV_18_por_ciento_y_total()
    {
        var mouse = new Product(Tenant, "MOU", "Mouse", 42.00m, 10);
        var teclado = new Product(Tenant, "TEC", "Teclado", 185.50m, 10);

        var invoice = Invoice.Emitir(Tenant, TipoComprobante.Factura, 1, ClienteRuc(), [(mouse, 3), (teclado, 2)], DateTime.Today);

        invoice.OperacionGravada.Should().Be(497.00m);   // 126.00 + 371.00
        invoice.Igv.Should().Be(89.46m);                 // 22.68 + 66.78
        invoice.Total.Should().Be(586.46m);
        invoice.Numero.Should().Be("F001-00000001");
    }

    [Fact]
    public void Emitir_redondea_IGV_por_linea_a_dos_decimales()
    {
        var cable = new Product(Tenant, "CAB", "Cable", 18.90m, 10);

        var invoice = Invoice.Emitir(Tenant, TipoComprobante.Boleta, 7, ClienteDni(), [(cable, 1)], DateTime.Today);

        invoice.Igv.Should().Be(3.40m); // 18.90 * 0.18 = 3.402
        invoice.Total.Should().Be(22.30m);
        invoice.Serie.Should().Be("B001");
    }

    [Fact]
    public void Factura_a_cliente_con_DNI_no_esta_permitida()
    {
        var producto = new Product(Tenant, "MOU", "Mouse", 42m, 10);

        var act = () => Invoice.Emitir(Tenant, TipoComprobante.Factura, 1, ClienteDni(), [(producto, 1)], DateTime.Today);

        act.Should().Throw<DomainException>().WithMessage("*RUC*");
    }

    [Fact]
    public void Emitir_descuenta_stock_y_falla_si_no_alcanza()
    {
        var producto = new Product(Tenant, "MOU", "Mouse", 42m, 5);

        Invoice.Emitir(Tenant, TipoComprobante.Boleta, 1, ClienteDni(), [(producto, 3)], DateTime.Today);
        producto.Stock.Should().Be(2);

        var act = () => Invoice.Emitir(Tenant, TipoComprobante.Boleta, 2, ClienteDni(), [(producto, 3)], DateTime.Today);
        act.Should().Throw<DomainException>().WithMessage("Stock insuficiente*");
    }

    [Fact]
    public void Anular_repone_stock_y_no_permite_anular_dos_veces()
    {
        var producto = new Product(Tenant, "MOU", "Mouse", 42m, 5);
        var invoice = Invoice.Emitir(Tenant, TipoComprobante.Boleta, 1, ClienteDni(), [(producto, 4)], DateTime.Today);

        invoice.Anular("Error de digitación", new Dictionary<Guid, Product> { [producto.Id] = producto });

        invoice.Estado.Should().Be(EstadoComprobante.Anulado);
        producto.Stock.Should().Be(5);
        var act = () => invoice.Anular("otra vez", new Dictionary<Guid, Product>());
        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(TipoDocumentoIdentidad.RUC, "2010004721")]   // 10 dígitos
    [InlineData(TipoDocumentoIdentidad.DNI, "4587123A")]     // letra
    public void Cliente_con_documento_invalido_es_rechazado(TipoDocumentoIdentidad tipo, string numero)
    {
        var act = () => new Customer(Tenant, tipo, numero, "X", null);
        act.Should().Throw<DomainException>();
    }
}

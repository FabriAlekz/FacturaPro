using System.Xml.Linq;
using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;
using FacturaPro.Infrastructure.Sunat;
using FluentAssertions;

namespace FacturaPro.Tests.Infrastructure;

public class UblInvoiceXmlGeneratorTests
{
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";

    [Fact]
    public void Genera_UBL_2_1_con_totales_e_identificacion_del_emisor()
    {
        var emisor = new Tenant("20601234567", "Comercial Andina S.A.C.", "Lima");
        var cliente = new Customer(emisor.Id, TipoDocumentoIdentidad.RUC, "20100047218", "Minera S.A.", null);
        var producto = new Product(emisor.Id, "MOU", "Mouse", 42m, 10);
        var invoice = Invoice.Emitir(emisor.Id, TipoComprobante.Factura, 53, cliente, [(producto, 3)], new DateTime(2026, 12, 18, 9, 30, 0));

        var xml = XDocument.Parse(new UblInvoiceXmlGenerator().Generate(invoice, emisor));

        xml.Descendants(Cbc + "UBLVersionID").Single().Value.Should().Be("2.1");
        xml.Descendants(Cbc + "ID").First(e => e.Parent!.Name.LocalName == "Invoice").Value.Should().Be("F001-00000053");
        xml.Descendants(Cbc + "InvoiceTypeCode").Single().Value.Should().Be("01");
        xml.Descendants(Cbc + "PayableAmount").Single().Value.Should().Be("148.68");
        xml.Descendants(Cbc + "ID").Should().Contain(e => e.Value == "20601234567" && (string?)e.Attribute("schemeID") == "6");
        xml.Descendants(Cbc + "InvoicedQuantity").Single().Value.Should().Be("3");
    }
}

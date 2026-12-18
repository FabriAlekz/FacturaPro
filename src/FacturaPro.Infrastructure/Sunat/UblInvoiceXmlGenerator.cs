using System.Globalization;
using System.Xml.Linq;
using FacturaPro.Application.Abstractions;
using FacturaPro.Domain.Entities;
using FacturaPro.Domain.Enums;

namespace FacturaPro.Infrastructure.Sunat;

/// <summary>
/// Genera el XML de la factura o boleta en formato UBL 2.1 (estructura usada por SUNAT).
/// Alcance de demostración: no firma digitalmente el documento ni lo envía a SUNAT/OSE.
/// </summary>
public sealed class UblInvoiceXmlGenerator : IInvoiceXmlGenerator
{
    private static readonly XNamespace Inv = "urn:oasis:names:specification:ubl:schema:xsd:Invoice-2";
    private static readonly XNamespace Cac = "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2";
    private static readonly XNamespace Cbc = "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2";
    private const string Moneda = "PEN";

    public string Generate(Invoice invoice, Tenant emisor)
    {
        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null),
            new XElement(Inv + "Invoice",
                new XAttribute(XNamespace.Xmlns + "cac", Cac),
                new XAttribute(XNamespace.Xmlns + "cbc", Cbc),
                new XElement(Cbc + "UBLVersionID", "2.1"),
                new XElement(Cbc + "CustomizationID", "2.0"),
                new XElement(Cbc + "ID", invoice.Numero),
                new XElement(Cbc + "IssueDate", invoice.FechaEmision.ToString("yyyy-MM-dd")),
                new XElement(Cbc + "IssueTime", invoice.FechaEmision.ToString("HH:mm:ss")),
                new XElement(Cbc + "InvoiceTypeCode", new XAttribute("listID", "0101"), ((int)invoice.Tipo).ToString("D2")),
                new XElement(Cbc + "DocumentCurrencyCode", Moneda),
                Party("AccountingSupplierParty", "6", emisor.Ruc, emisor.RazonSocial),
                Party("AccountingCustomerParty",
                    ((int)invoice.Customer.TipoDocumento).ToString(), invoice.Customer.NumeroDocumento, invoice.Customer.RazonSocial),
                TaxTotal(invoice.OperacionGravada, invoice.Igv),
                new XElement(Cac + "LegalMonetaryTotal",
                    Amount("LineExtensionAmount", invoice.OperacionGravada),
                    Amount("TaxInclusiveAmount", invoice.Total),
                    Amount("PayableAmount", invoice.Total)),
                invoice.Items.Select((item, i) => Line(item, i + 1))));

        return doc.Declaration + Environment.NewLine + doc;
    }

    private static XElement Party(string name, string tipoDoc, string numero, string razonSocial) =>
        new(Cac + name,
            new XElement(Cac + "Party",
                new XElement(Cac + "PartyIdentification",
                    new XElement(Cbc + "ID", new XAttribute("schemeID", tipoDoc), numero)),
                new XElement(Cac + "PartyLegalEntity",
                    new XElement(Cbc + "RegistrationName", razonSocial))));

    private static XElement TaxTotal(decimal baseImponible, decimal igv) =>
        new(Cac + "TaxTotal",
            Amount("TaxAmount", igv),
            new XElement(Cac + "TaxSubtotal",
                Amount("TaxableAmount", baseImponible),
                Amount("TaxAmount", igv),
                new XElement(Cac + "TaxCategory",
                    new XElement(Cac + "TaxScheme",
                        new XElement(Cbc + "ID", "1000"),
                        new XElement(Cbc + "Name", "IGV"),
                        new XElement(Cbc + "TaxTypeCode", "VAT")))));

    private static XElement Line(InvoiceItem item, int index) =>
        new(Cac + "InvoiceLine",
            new XElement(Cbc + "ID", index),
            new XElement(Cbc + "InvoicedQuantity", new XAttribute("unitCode", "NIU"), item.Cantidad),
            Amount("LineExtensionAmount", item.ValorVenta),
            new XElement(Cac + "PricingReference",
                new XElement(Cac + "AlternativeConditionPrice",
                    Amount("PriceAmount", Math.Round(item.PrecioVenta / item.Cantidad, 2)),
                    new XElement(Cbc + "PriceTypeCode", "01"))),
            new XElement(Cac + "TaxTotal",
                Amount("TaxAmount", item.Igv),
                new XElement(Cac + "TaxSubtotal",
                    Amount("TaxableAmount", item.ValorVenta),
                    Amount("TaxAmount", item.Igv),
                    new XElement(Cac + "TaxCategory",
                        new XElement(Cbc + "Percent", (Invoice.TasaIgv * 100).ToString("0", CultureInfo.InvariantCulture)),
                        new XElement(Cbc + "TaxExemptionReasonCode", "10"), // Gravado - Operación onerosa
                        new XElement(Cac + "TaxScheme",
                            new XElement(Cbc + "ID", "1000"),
                            new XElement(Cbc + "Name", "IGV"),
                            new XElement(Cbc + "TaxTypeCode", "VAT"))))),
            new XElement(Cac + "Item",
                new XElement(Cbc + "Description", item.Descripcion),
                new XElement(Cac + "SellersItemIdentification", new XElement(Cbc + "ID", item.Codigo))),
            new XElement(Cac + "Price", Amount("PriceAmount", item.ValorUnitario)));

    private static XElement Amount(string name, decimal value) =>
        new(Cbc + name, new XAttribute("currencyID", Moneda), value.ToString("0.00", CultureInfo.InvariantCulture));
}

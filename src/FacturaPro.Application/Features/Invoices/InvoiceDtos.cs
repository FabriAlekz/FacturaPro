using FacturaPro.Domain.Entities;

namespace FacturaPro.Application.Features.Invoices;

public sealed record InvoiceItemDto(string Codigo, string Descripcion, int Cantidad, decimal ValorUnitario, decimal ValorVenta, decimal Igv, decimal PrecioVenta);

public sealed record InvoiceSummaryDto(Guid Id, string Tipo, string Numero, DateTime FechaEmision, string Cliente,
    string DocumentoCliente, decimal Total, string Estado);

public sealed record InvoiceDetailDto(Guid Id, string Tipo, string Numero, DateTime FechaEmision, string Cliente,
    string DocumentoCliente, decimal OperacionGravada, decimal Igv, decimal Total, string Estado, string? MotivoAnulacion,
    IReadOnlyList<InvoiceItemDto> Items);

internal static class InvoiceMapping
{
    public static InvoiceSummaryDto ToSummary(this Invoice i) =>
        new(i.Id, i.Tipo.ToString(), i.Numero, i.FechaEmision, i.Customer.RazonSocial, i.Customer.NumeroDocumento, i.Total, i.Estado.ToString());

    public static InvoiceDetailDto ToDetail(this Invoice i) =>
        new(i.Id, i.Tipo.ToString(), i.Numero, i.FechaEmision, i.Customer.RazonSocial, i.Customer.NumeroDocumento,
            i.OperacionGravada, i.Igv, i.Total, i.Estado.ToString(), i.MotivoAnulacion,
            i.Items.Select(x => new InvoiceItemDto(x.Codigo, x.Descripcion, x.Cantidad, x.ValorUnitario, x.ValorVenta, x.Igv, x.PrecioVenta)).ToList());
}

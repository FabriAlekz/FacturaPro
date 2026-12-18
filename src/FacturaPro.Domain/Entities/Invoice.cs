using FacturaPro.Domain.Common;
using FacturaPro.Domain.Enums;

namespace FacturaPro.Domain.Entities;

/// <summary>Comprobante de pago electrónico (factura o boleta).</summary>
public class Invoice : Entity, ITenantEntity
{
    public const decimal TasaIgv = 0.18m;

    private readonly List<InvoiceItem> _items = [];

    public Guid TenantId { get; private set; }
    public TipoComprobante Tipo { get; private set; }
    public string Serie { get; private set; } = default!;
    public int Correlativo { get; private set; }
    public DateTime FechaEmision { get; private set; }
    public Guid CustomerId { get; private set; }
    public Customer Customer { get; private set; } = default!;
    public decimal OperacionGravada { get; private set; }
    public decimal Igv { get; private set; }
    public decimal Total { get; private set; }
    public EstadoComprobante Estado { get; private set; }
    public string? MotivoAnulacion { get; private set; }
    public IReadOnlyCollection<InvoiceItem> Items => _items;

    /// <summary>Número completo, por ejemplo F001-00000042.</summary>
    public string Numero => $"{Serie}-{Correlativo:D8}";

    private Invoice() { }

    public static string SerieFor(TipoComprobante tipo) => tipo == TipoComprobante.Factura ? "F001" : "B001";

    public static Invoice Emitir(Guid tenantId, TipoComprobante tipo, int correlativo, Customer customer,
        IEnumerable<(Product Product, int Cantidad)> lineas, DateTime fechaEmision)
    {
        if (tipo == TipoComprobante.Factura && customer.TipoDocumento != TipoDocumentoIdentidad.RUC)
            throw new DomainException("Una factura solo puede emitirse a un cliente con RUC.");

        var invoice = new Invoice
        {
            TenantId = tenantId,
            Tipo = tipo,
            Serie = SerieFor(tipo),
            Correlativo = correlativo,
            FechaEmision = fechaEmision,
            CustomerId = customer.Id,
            Customer = customer,
            Estado = EstadoComprobante.Emitido
        };

        foreach (var (product, cantidad) in lineas)
        {
            product.DescontarStock(cantidad);
            invoice._items.Add(new InvoiceItem(invoice.Id, product, cantidad));
        }

        if (invoice._items.Count == 0)
            throw new DomainException("El comprobante debe tener al menos un ítem.");

        invoice.OperacionGravada = invoice._items.Sum(i => i.ValorVenta);
        invoice.Igv = invoice._items.Sum(i => i.Igv);
        invoice.Total = invoice.OperacionGravada + invoice.Igv;
        return invoice;
    }

    public void Anular(string motivo, IReadOnlyDictionary<Guid, Product> productos)
    {
        if (Estado == EstadoComprobante.Anulado)
            throw new DomainException("El comprobante ya está anulado.");
        if (string.IsNullOrWhiteSpace(motivo))
            throw new DomainException("Debe indicar el motivo de anulación.");

        foreach (var item in _items)
            if (productos.TryGetValue(item.ProductId, out var product))
                product.ReponerStock(item.Cantidad);

        Estado = EstadoComprobante.Anulado;
        MotivoAnulacion = motivo;
    }
}

public class InvoiceItem : Entity
{
    public Guid InvoiceId { get; private set; }
    public Guid ProductId { get; private set; }
    public string Codigo { get; private set; } = default!;
    public string Descripcion { get; private set; } = default!;
    public int Cantidad { get; private set; }
    public decimal ValorUnitario { get; private set; }
    public decimal ValorVenta { get; private set; }
    public decimal Igv { get; private set; }
    public decimal PrecioVenta { get; private set; }

    private InvoiceItem() { }

    internal InvoiceItem(Guid invoiceId, Product product, int cantidad)
    {
        InvoiceId = invoiceId;
        ProductId = product.Id;
        Codigo = product.Codigo;
        Descripcion = product.Descripcion;
        Cantidad = cantidad;
        ValorUnitario = product.ValorUnitario;
        ValorVenta = Math.Round(product.ValorUnitario * cantidad, 2, MidpointRounding.AwayFromZero);
        Igv = Math.Round(ValorVenta * Invoice.TasaIgv, 2, MidpointRounding.AwayFromZero);
        PrecioVenta = ValorVenta + Igv;
    }
}

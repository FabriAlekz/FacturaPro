using FacturaPro.Application.Abstractions;
using FacturaPro.Application.Messaging;
using FacturaPro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FacturaPro.Application.Features.Dashboard;

public sealed record DailySales(DateOnly Fecha, decimal Total);
public sealed record TopProduct(string Codigo, string Descripcion, int Unidades, decimal Ventas);

public sealed record SalesSummaryDto(decimal VentasMes, decimal IgvMes, int ComprobantesMes, decimal TicketPromedio,
    int ProductosStockBajo, IReadOnlyList<DailySales> VentasUltimos30Dias, IReadOnlyList<TopProduct> TopProductos);

public sealed record GetSalesSummaryQuery : IQuery<SalesSummaryDto>;

public sealed class GetSalesSummaryHandler(IAppDbContext db, IClock clock) : IQueryHandler<GetSalesSummaryQuery, SalesSummaryDto>
{
    private const int StockBajo = 10;

    public async Task<SalesSummaryDto> Handle(GetSalesSummaryQuery q, CancellationToken ct)
    {
        var hoy = clock.Now.Date;
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var hace30 = hoy.AddDays(-29);
        var emitidos = db.Invoices.AsNoTracking().Where(i => i.Estado == EstadoComprobante.Emitido);

        var delMes = emitidos.Where(i => i.FechaEmision >= inicioMes);
        var totalMes = await delMes.SumAsync(i => i.Total, ct);
        var igvMes = await delMes.SumAsync(i => i.Igv, ct);
        var count = await delMes.CountAsync(ct);

        var diarias = await emitidos.Where(i => i.FechaEmision >= hace30)
            .GroupBy(i => i.FechaEmision.Date)
            .Select(g => new { Fecha = g.Key, Total = g.Sum(i => i.Total) })
            .ToListAsync(ct);

        // Rellena con ceros los días sin ventas para que el gráfico sea continuo.
        var serie = Enumerable.Range(0, 30).Select(d => hace30.AddDays(d))
            .Select(f => new DailySales(DateOnly.FromDateTime(f), diarias.FirstOrDefault(x => x.Fecha == f)?.Total ?? 0))
            .ToList();

        var topRows = await emitidos.Where(i => i.FechaEmision >= inicioMes)
            .SelectMany(i => i.Items)
            .GroupBy(it => new { it.Codigo, it.Descripcion })
            .Select(g => new { g.Key.Codigo, g.Key.Descripcion, Unidades = g.Sum(x => x.Cantidad), Ventas = g.Sum(x => x.ValorVenta) })
            .OrderByDescending(t => t.Ventas).Take(5)
            .ToListAsync(ct);
        var top = topRows.Select(t => new TopProduct(t.Codigo, t.Descripcion, t.Unidades, t.Ventas)).ToList();

        var stockBajo = await db.Products.CountAsync(p => p.Stock < StockBajo, ct);

        return new SalesSummaryDto(totalMes, igvMes, count, count == 0 ? 0 : Math.Round(totalMes / count, 2),
            stockBajo, serie, top);
    }
}

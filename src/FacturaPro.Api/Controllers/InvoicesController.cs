using System.Text;
using FacturaPro.Api.Infrastructure;
using FacturaPro.Application.Features.Invoices;
using FacturaPro.Application.Messaging;
using FacturaPro.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FacturaPro.Api.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize]
public class InvoicesController(ISender sender) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<InvoiceSummaryDto>> List([FromQuery] TipoComprobante? tipo, [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        sender.Query(new ListInvoicesQuery(tipo, desde, hasta, page, pageSize), ct);

    [HttpGet("{id:guid}")]
    public Task<InvoiceDetailDto> Get(Guid id, CancellationToken ct) => sender.Query(new GetInvoiceQuery(id), ct);

    /// <summary>Descarga el XML UBL 2.1 del comprobante.</summary>
    [HttpGet("{id:guid}/xml")]
    [Produces("application/xml")]
    public async Task<IActionResult> Xml(Guid id, CancellationToken ct)
    {
        var xml = await sender.Query(new GetInvoiceXmlQuery(id), ct);
        return File(Encoding.UTF8.GetBytes(xml.Content), "application/xml", xml.FileName);
    }

    [HttpPost]
    [Authorize(Roles = Roles.AdminOVendedor)]
    public async Task<ActionResult<InvoiceDetailDto>> Emit(EmitInvoiceCommand command, CancellationToken ct)
    {
        var invoice = await sender.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id = invoice.Id }, invoice);
    }

    public sealed record VoidRequest(string Motivo);

    [HttpPost("{id:guid}/void")]
    [Authorize(Roles = Roles.AdminOContador)]
    public Task<InvoiceDetailDto> Void(Guid id, VoidRequest request, CancellationToken ct) =>
        sender.Send(new VoidInvoiceCommand(id, request.Motivo), ct);
}

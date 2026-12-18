using FacturaPro.Application.Features.Dashboard;
using FacturaPro.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FacturaPro.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController(ISender sender) : ControllerBase
{
    [HttpGet("sales-summary")]
    public Task<SalesSummaryDto> SalesSummary(CancellationToken ct) => sender.Query(new GetSalesSummaryQuery(), ct);
}

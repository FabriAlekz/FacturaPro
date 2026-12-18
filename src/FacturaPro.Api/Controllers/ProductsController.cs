using FacturaPro.Api.Infrastructure;
using FacturaPro.Application.Features.Products;
using FacturaPro.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FacturaPro.Api.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ProductDto>> List([FromQuery] string? search, CancellationToken ct) =>
        sender.Query(new ListProductsQuery(search), ct);

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<ProductDto>> Create(CreateProductCommand command, CancellationToken ct)
    {
        var product = await sender.Send(command, ct);
        return Created($"api/products/{product.Id}", product);
    }
}

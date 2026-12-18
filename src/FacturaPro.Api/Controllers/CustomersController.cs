using FacturaPro.Api.Infrastructure;
using FacturaPro.Application.Features.Customers;
using FacturaPro.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FacturaPro.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize]
public class CustomersController(ISender sender) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<CustomerDto>> List([FromQuery] string? search, CancellationToken ct) =>
        sender.Query(new ListCustomersQuery(search), ct);

    [HttpPost]
    [Authorize(Roles = Roles.AdminOVendedor)]
    public async Task<ActionResult<CustomerDto>> Create(CreateCustomerCommand command, CancellationToken ct)
    {
        var customer = await sender.Send(command, ct);
        return Created($"api/customers/{customer.Id}", customer);
    }
}

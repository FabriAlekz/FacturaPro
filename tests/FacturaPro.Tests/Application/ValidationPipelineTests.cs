using FacturaPro.Application;
using FacturaPro.Application.Abstractions;
using FacturaPro.Application.Features.Invoices;
using FacturaPro.Application.Messaging;
using FacturaPro.Domain.Enums;
using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FacturaPro.Tests.Application;

public class ValidationPipelineTests
{
    [Fact]
    public async Task Sender_valida_antes_de_ejecutar_el_handler()
    {
        var services = new ServiceCollection().AddApplication();
        var user = new FakeCurrentUser(Guid.NewGuid());
        services.AddSingleton<ICurrentUser>(user);
        services.AddSingleton<IClock>(new FixedClock(DateTime.Today));
        services.AddScoped<IAppDbContext>(_ => TestDb.Create(user));
        await using var provider = services.BuildServiceProvider();
        var sender = provider.CreateScope().ServiceProvider.GetRequiredService<ISender>();

        var act = () => sender.Send(new EmitInvoiceCommand(TipoComprobante.Factura, Guid.Empty, []));

        var error = await act.Should().ThrowAsync<ValidationException>();
        error.Which.Errors.Select(e => e.PropertyName).Should().Contain(["CustomerId", "Items"]);
    }

    [Fact]
    public void Validador_rechaza_productos_repetidos()
    {
        var id = Guid.NewGuid();
        var result = new EmitInvoiceValidator().Validate(new EmitInvoiceCommand(TipoComprobante.Boleta, Guid.NewGuid(),
            [new EmitInvoiceLine(id, 1), new EmitInvoiceLine(id, 2)]));

        result.IsValid.Should().BeFalse();
    }
}

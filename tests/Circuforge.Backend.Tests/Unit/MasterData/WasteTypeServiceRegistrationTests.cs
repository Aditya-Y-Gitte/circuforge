using backend.Services.Masters;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Circuforge.Backend.Tests;

public sealed class WasteTypeServiceRegistrationTests
{
    [Fact]
    public void Waste_type_service_is_resolvable_from_application_services()
    {
        using var factory = new CircuforgeApplicationFactory();
        using var scope = factory.Services.CreateScope();

        var service =
            scope.ServiceProvider
                .GetRequiredService<IWasteTypeService>();

        Assert.IsType<WasteTypeService>(service);
    }
}

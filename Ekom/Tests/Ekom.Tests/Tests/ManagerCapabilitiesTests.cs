using Ekom.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Ekom.Tests.Tests;

public class ManagerCapabilitiesTests
{
    [Theory]
    [InlineData(null, "GET", false)]
    [InlineData("/ekom/printer/manager/jobs", "GET", false)]
    [InlineData("/ekom/printer/manager/capabilities", "POST", false)]
    [InlineData("/ekom/printer/manager/capabilities", "GET", true)]
    [InlineData("ekom/printer/manager/capabilities", "GET", true)]
    public void PrintingRequiresMappedGetEndpoint(string? route, string method, bool expected)
    {
        var services = new ServiceCollection();
        if (route != null)
        {
            var endpoint = new RouteEndpoint(_ => Task.CompletedTask, RoutePatternFactory.Parse(route), 0,
                new EndpointMetadataCollection(new HttpMethodMetadata([method])), "Printer capabilities");
            services.AddSingleton<EndpointDataSource>(new DefaultEndpointDataSource(endpoint));
        }
        using var provider = services.BuildServiceProvider();
        var controller = new EkomBackofficeApiController(null!, null!, null!, null!, null!, provider,
            null!, null!, null!, null!);

        Assert.Equal(expected, controller.GetManagerCapabilities().PrintingAvailable);
    }
}

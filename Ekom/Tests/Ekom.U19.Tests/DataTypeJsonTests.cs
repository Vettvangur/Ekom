using Ekom.ActionFilters;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Ekom.U19.Tests;

public sealed class DataTypeJsonTests
{
    [Fact]
    public async Task BackofficeFormatterPreservesDataTypeConfiguration()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddControllers().AddNewtonsoftJson();
        await using var app = builder.Build();
        await using var body = new MemoryStream();
        var http = new DefaultHttpContext { RequestServices = app.Services };
        http.Response.Body = body;
        var context = new ActionContext(http, new RouteData(), new ActionDescriptor());

        var crops = JsonNode.Parse("""[{"alias":"featured","width":640,"height":320}]""");
        var result = new ObjectResult(new
        {
            preValues = new Dictionary<string, object?>
            {
                ["crops"] = crops,
                ["settings"] = JsonSerializer.SerializeToElement(new { enabled = true }),
                ["Multiple"] = false,
            },
        });

        new CamelCaseJsonAttribute().OnActionExecuted(new ActionExecutedContext(context, [], new object()) { Result = result });
        await result.ExecuteResultAsync(context);

        body.Position = 0;
        var preValues = (await JsonNode.ParseAsync(body))?["preValues"];
        Assert.True(JsonNode.DeepEquals(crops, preValues?["crops"]));
        Assert.True((bool?)preValues?["settings"]?["enabled"]);
        Assert.False((bool?)preValues?["multiple"]);
    }
}

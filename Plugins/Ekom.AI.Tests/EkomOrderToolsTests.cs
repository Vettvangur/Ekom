using Ekom.AI.Models;
using Ekom.AI.Services;
using Ekom.AI.Tools;
using Ekom.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using System.Security.Claims;
using System.Text.Json;
using Umbraco.AI.Core.Tools;
using Xunit;

namespace Ekom.AI.Tests;

public sealed class EkomOrderToolsTests
{
    private readonly EkomAIOptions _options = new() { IncludeActivityLog = true };
    private readonly Mock<IEkomOrdersAuthorization> _authorization = new();
    private readonly Mock<IEkomOrdersRepository> _repository = new(MockBehavior.Strict);

    public EkomOrderToolsTests()
    {
        _authorization.Setup(x => x.EnsureStoreAccess(It.IsAny<string?>())).Returns((string? store) => store!);
    }

    [Fact]
    public void ToolsAreReadOnlyAndShareOneScope()
    {
        IAITool[] tools = [Search(null), Details(null), Activity(null)];

        Assert.Equal(
            [EkomAIConstants.SearchOrdersToolId, EkomAIConstants.OrderDetailsToolId, EkomAIConstants.OrderActivityToolId],
            tools.Select(tool => tool.Id));
        Assert.Equal(["ekom-search-orders", "ekom-order-details", "ekom-order-activity"], tools.Select(tool => tool.Id));
        Assert.All(tools, tool =>
        {
            Assert.Equal("ekom-orders-read", tool.ScopeId);
            Assert.False(tool.IsDestructive);
            Assert.False(string.IsNullOrWhiteSpace(tool.Description));
        });
        Assert.Equal("ekom-orders-read", new EkomOrdersReadScope().Id);
        Assert.False(new EkomOrdersReadScope().IsDestructive);
    }

    [Fact]
    public void HostCanReplaceToolDescriptions()
    {
        string builtIn = Details(null).Description;
        _options.ToolDescriptions["EKOM-SEARCH-ORDERS"] = "Leita í pöntunum";
        _options.ToolDescriptions[EkomAIConstants.OrderDetailsToolId] = "  ";

        Assert.Equal("Leita í pöntunum", Search(null).Description);
        Assert.Equal(builtIn, Details(null).Description);
    }

    [Fact]
    public async Task ToolsWithoutAnAuthenticatedRequestDenyAccess()
    {
        var anonymous = Context(authenticated: false, withService: true);

        Assert.Contains("Sign in", await Error(Activity(null), new EkomOrderActivityArgs("Main", Guid.NewGuid())), StringComparison.Ordinal);
        Assert.Contains("Sign in", await Error(Search(anonymous), new EkomOrderSearchArgs("Main")), StringComparison.Ordinal);
        Assert.Contains("Sign in", await Error(Details(anonymous), new EkomOrderDetailsArgs("Main", Guid.NewGuid())), StringComparison.Ordinal);
        _authorization.VerifyNoOtherCalls();
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ToolsAnswerNotEnabledWhenTheSiteDidNotRegisterThem()
    {
        var error = await Error(Search(Context(authenticated: true, withService: false)), new EkomOrderSearchArgs("Main"));

        Assert.Contains("not enabled", error, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DeniedStaffGetAnErrorAndNoRepositoryCall()
    {
        _authorization.Setup(x => x.EnsureStoreAccess(It.IsAny<string?>())).Throws(new UnauthorizedAccessException("internal reason"));
        var context = Context(authenticated: true, withService: true);

        foreach (var error in new[]
        {
            await Error(Search(context), new EkomOrderSearchArgs("Main", Identifier: "1")),
            await Error(Details(context), new EkomOrderDetailsArgs("Main", Guid.NewGuid())),
            await Error(Activity(context), new EkomOrderActivityArgs("Main", Guid.NewGuid())),
        })
        {
            Assert.Contains("do not have access", error, StringComparison.Ordinal);
            Assert.DoesNotContain("internal reason", error, StringComparison.Ordinal);
        }

        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MissingAndForeignOrdersBothReadAsNotFound()
    {
        var missing = Guid.NewGuid();
        var foreign = Guid.NewGuid();
        _repository.Setup(x => x.GetAsync(missing, "Main", default)).ReturnsAsync((OrderData?)null);
        _repository.Setup(x => x.GetAsync(foreign, "Main", default)).ReturnsAsync(new OrderData { UniqueId = foreign, StoreAlias = "Other" });
        var context = Context(authenticated: true, withService: true);

        var errors = new[]
        {
            await Error(Details(context), new EkomOrderDetailsArgs("Main", missing)),
            await Error(Details(context), new EkomOrderDetailsArgs("Main", foreign)),
            await Error(Activity(context), new EkomOrderActivityArgs("Main", missing)),
            await Error(Activity(context), new EkomOrderActivityArgs("Main", foreign)),
        };

        Assert.All(errors, error => Assert.Equal("Order not found.", error));
        _repository.Verify(x => x.GetActivityAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ValidationErrorsAreRelayedButUnexpectedFailuresAreNot()
    {
        var context = Context(authenticated: true, withService: true);
        _repository.Setup(x => x.FindIdentifierAsync("1", "Main", 1, 20, default)).ThrowsAsync(new TimeoutException("Server=prod-sql;Password=secret"));

        Assert.Contains("page size", await Error(Search(context), new EkomOrderSearchArgs("Main", PageSize: 500)), StringComparison.Ordinal);

        var failure = await Error(Search(context), new EkomOrderSearchArgs("Main", Identifier: "1"));

        Assert.Contains("could not be read", failure, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", failure, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ActivityToolSaysWhenTheLogIsNotEnabled()
    {
        _options.IncludeActivityLog = false;

        var error = await Error(Activity(Context(authenticated: true, withService: true)), new EkomOrderActivityArgs("Main", Guid.NewGuid()));

        Assert.Contains("not enabled", error, StringComparison.Ordinal);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SearchToolReturnsTheProjectedResult()
    {
        _repository.Setup(x => x.FindIdentifierAsync("A-1", "Main", 1, 20, default)).ReturnsAsync(new Ekom.Models.Manager.OrderListData(
            [new OrderData { StoreAlias = "Main", OrderNumber = "A-1", OrderInfo = "PRIVATE SNAPSHOT" }], new Ekom.Models.Manager.OrderListDataTotals { Count = 1 }));

        var result = await ((IAITool)Search(Context(authenticated: true, withService: true))).ExecuteAsync(new EkomOrderSearchArgs("Main", Identifier: "A-1"), default);

        var search = Assert.IsType<EkomOrderSearchResult>(result);
        Assert.Equal("A-1", Assert.Single(search.Orders).Number);
        Assert.DoesNotContain("PRIVATE", JsonSerializer.Serialize(result), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CancellationIsNotTurnedIntoAnError()
    {
        _repository.Setup(x => x.FindIdentifierAsync("1", "Main", 1, 20, It.IsAny<CancellationToken>())).ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            ((IAITool)Search(Context(authenticated: true, withService: true))).ExecuteAsync(new EkomOrderSearchArgs("Main", Identifier: "1"), default));
    }

    private static async Task<string> Error(IAITool tool, object args)
    {
        var result = await tool.ExecuteAsync(args, default);

        Assert.IsType<EkomAIToolError>(result);
        return JsonSerializer.SerializeToElement(result).GetProperty("error").GetString()!;
    }

    private EkomSearchOrdersTool Search(HttpContext? context) => new(Accessor(context), Options.Create(_options));

    private EkomOrderDetailsTool Details(HttpContext? context) => new(Accessor(context), Options.Create(_options));

    private EkomOrderActivityTool Activity(HttpContext? context) => new(Accessor(context), Options.Create(_options));

    private static HttpContextAccessor Accessor(HttpContext? context) => new() { HttpContext = context };

    private DefaultHttpContext Context(bool authenticated, bool withService)
    {
        var services = new ServiceCollection();

        if (withService)
        {
            services.AddSingleton(new EkomOrdersReadService(_authorization.Object, _repository.Object, Options.Create(_options)));
        }

        return new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider(),
            User = new ClaimsPrincipal(authenticated ? new ClaimsIdentity([], "test") : new ClaimsIdentity()),
        };
    }
}

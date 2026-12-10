using Ekom.AI.Provisioning;
using Ekom.AI.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Umbraco.AI.Agent.Core.Agents;
using Umbraco.AI.Core.Tools;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Xunit;

namespace Ekom.AI.Tests;

public sealed class EkomAIRegistrationTests
{
    [Fact]
    public void OptionsAreClosedByDefault()
    {
        var options = new EkomAIOptions();

        Assert.Empty(options.AllowedStores);
        Assert.False(options.IncludeCustomerContact);
        Assert.False(options.IncludeActivityLog);
        Assert.False(options.ProvisionAgent);
        Assert.Null(options.AgentProfileId);
        Assert.Empty(options.ToolDescriptions);
    }

    [Fact]
    public void AddEkomAIRegistersTheServicesAndBindsConfigurationThenCode()
    {
        var (builder, services, tools) = Builder(new()
        {
            ["Ekom:AI:AllowedStores:0"] = "Main",
            ["Ekom:AI:IncludeCustomerContact"] = "true",
            ["Ekom:AI:IncludeActivityLog"] = "true",
            ["Ekom:AI:ToolDescriptions:ekom-search-orders"] = "From configuration",
        });

        builder.Object.AddEkomAI(options => options.IncludeCustomerContact = false);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<EkomAIOptions>>().Value;
        Assert.Equal(["Main"], options.AllowedStores);
        Assert.False(options.IncludeCustomerContact);
        Assert.True(options.IncludeActivityLog);
        Assert.Equal("From configuration", options.ToolDescriptions["ekom-search-orders"]);
        Assert.Contains(services, service => service.ServiceType == typeof(EkomOrdersReadService) && service.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, service => service.ServiceType == typeof(IEkomOrdersAuthorization) && service.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, service => service.ServiceType == typeof(IEkomOrdersRepository) && service.Lifetime == ServiceLifetime.Scoped);
        // The activity tool is on, so the tool collection is left as discovered.
        Assert.Equal(0, tools());
        Assert.DoesNotContain(services, service => service.ImplementationType == typeof(EkomAIAgentInstaller));
    }

    [Fact]
    public void ActivityToolIsRemovedUnlessEnabledAndTheInstallerOnlyRunsWhenAsked()
    {
        var (builder, services, tools) = Builder([]);

        builder.Object.AddEkomAI(options => options.ProvisionAgent = true);

        Assert.Equal(1, tools());
        Assert.Contains(services, service =>
            service.ServiceType == typeof(INotificationAsyncHandler<UmbracoApplicationStartedNotification>)
            && service.ImplementationType == typeof(EkomAIAgentInstaller));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProvisionedAgentHasOnlyTheEnabledReadTools(bool activity)
    {
        var options = new EkomAIOptions { IncludeActivityLog = activity };
        options.AllowedStores.Add("Main");
        var profile = Guid.NewGuid();

        var agent = EkomAIAgentInstaller.CreateAgent(options, profile);

        var config = Assert.IsType<AIStandardAgentConfig>(agent.Config);
        Assert.Equal(activity ? 3 : 2, config.AllowedToolIds.Count);
        Assert.Equal(activity, config.AllowedToolIds.Contains(EkomAIConstants.OrderActivityToolId));
        Assert.Empty(config.AllowedToolScopeIds);
        Assert.Equal(profile, agent.ProfileId);
        Assert.Equal("ekom-orders-assistant", agent.Alias);
        Assert.Contains("copilot", agent.SurfaceIds);
        Assert.Contains("Main", config.Instructions, StringComparison.Ordinal);
        Assert.Contains("Identifier", config.Instructions, StringComparison.Ordinal);
    }

    [Fact]
    public void HostInstructionsReplaceTheBuiltInOnes()
    {
        var agent = EkomAIAgentInstaller.CreateAgent(new EkomAIOptions { AgentInstructions = "Svaraðu á íslensku." }, Guid.NewGuid());

        Assert.Equal("Svaraðu á íslensku.", Assert.IsType<AIStandardAgentConfig>(agent.Config).Instructions);
    }

    [Fact]
    public async Task InstallerCreatesTheAgentOnceAndNeverOverwritesAnExistingOne()
    {
        var options = new EkomAIOptions { ProvisionAgent = true, AgentProfileId = Guid.NewGuid() };
        var agents = new Mock<IAIAgentService>();
        AIAgent? saved = null;
        agents.Setup(x => x.GetAgentByAliasAsync(options.AgentAlias, It.IsAny<CancellationToken>())).ReturnsAsync(() => saved);
        agents.Setup(x => x.SaveAgentAsync(It.IsAny<AIAgent>(), It.IsAny<CancellationToken>()))
            .Callback<AIAgent, CancellationToken>((agent, _) => saved = agent)
            .ReturnsAsync((AIAgent agent, CancellationToken _) => agent);

        await Installer(options, agents.Object).HandleAsync(Started(), default);
        await Installer(options, agents.Object).HandleAsync(Started(), default);

        agents.Verify(x => x.SaveAgentAsync(It.IsAny<AIAgent>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(options.AgentProfileId, saved!.ProfileId);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task InstallerDoesNothingWithoutTheFlagOrAProfile(bool provision, bool profile)
    {
        var options = new EkomAIOptions { ProvisionAgent = provision, AgentProfileId = profile ? Guid.NewGuid() : null };
        var agents = new Mock<IAIAgentService>(MockBehavior.Strict);

        await Installer(options, agents.Object).HandleAsync(Started(), default);

        agents.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task InstallerFailureDoesNotStopStartup()
    {
        var options = new EkomAIOptions { ProvisionAgent = true, AgentProfileId = Guid.NewGuid() };
        var agents = new Mock<IAIAgentService>();
        agents.Setup(x => x.GetAgentByAliasAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("no database"));

        await Installer(options, agents.Object).HandleAsync(Started(), default);
        await Installer(options, null).HandleAsync(Started(), default);
    }

    private static UmbracoApplicationStartedNotification Started() => new(false);

    private static EkomAIAgentInstaller Installer(EkomAIOptions options, IAIAgentService? agents)
    {
        var services = new ServiceCollection();
        if (agents != null) services.AddSingleton(agents);

        return new EkomAIAgentInstaller(
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            Options.Create(options),
            NullLogger<EkomAIAgentInstaller>.Instance);
    }

    private static (Mock<IUmbracoBuilder> Builder, ServiceCollection Services, Func<int> ToolCollectionRequests) Builder(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        services.AddSingleton<IConfiguration>(configuration);
        var builder = new Mock<IUmbracoBuilder>();
        int toolCollectionRequests = 0;
        builder.SetupGet(x => x.Services).Returns(services);
        builder.SetupGet(x => x.Config).Returns(configuration);
        builder.Setup(x => x.WithCollectionBuilder<AIToolCollectionBuilder>())
            .Callback(() => toolCollectionRequests++)
            .Returns(new AIToolCollectionBuilder());

        return (builder, services, () => toolCollectionRequests);
    }
}

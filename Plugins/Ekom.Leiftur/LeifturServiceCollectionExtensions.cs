using Ekom.Leiftur.Dispatching;
using Ekom.Leiftur.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using System.Net.Http;

namespace Ekom.Leiftur;

public static class LeifturServiceCollectionExtensions
{
    public static IServiceCollection AddLeiftur(this IServiceCollection services, Action<LeifturOptions>? configure = null)
    {
        var options = services.AddOptions<LeifturOptions>().BindConfiguration("Ekom:Leiftur").ValidateOnStart();
        if (configure != null) options.Configure(configure);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<LeifturOptions>, LeifturOptionsValidator>());
        services.AddHttpClient(LeifturDispatcher.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();
        services.TryAddSingleton<LeifturConfiguration>();
        services.TryAddSingleton<LeifturDispatcher>();
        services.AddHostedService(sp => sp.GetRequiredService<LeifturDispatcher>());
        services.TryAddSingleton<ILeifturShopService, LeifturShopService>();
        return services;
    }
}

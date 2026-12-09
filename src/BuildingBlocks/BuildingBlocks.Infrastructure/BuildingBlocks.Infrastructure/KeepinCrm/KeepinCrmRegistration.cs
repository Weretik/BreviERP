using BuildingBlocks.Application.KeepinCrm;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BuildingBlocks.Infrastructure.KeepinCrm;

public static class KeepinCrmRegistration
{
    /// <summary>
    /// The shared KeepinCRM page client and read lock; every module with a KeepinCRM reader calls it from its
    /// Infrastructure registration, and the first call wins. Deleted once KeepinCRM is switched off.
    /// </summary>
    public static IServiceCollection AddKeepinCrmReading(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.Any(x => x.ServiceType == typeof(IKeepinCrmReadLock))) return services;

        services.Configure<KeepinCrmConnectionOptions>(configuration.GetSection(KeepinCrmConnectionOptions.Section));
        services.AddHttpClient<KeepinCrmPageClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
        services.TryAddSingleton(TimeProvider.System);
        var connection = configuration.GetConnectionString("Default");
        services.AddScoped<IKeepinCrmReadLock>(_ => new KeepinCrmReadLock(
            connection ?? throw new InvalidOperationException("Missing ConnectionStrings:Default")));
        return services;
    }
}

using BuildingBlocks.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Telephony.Application.Abstractions;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Abstractions.People;
using Telephony.Infrastructure.Adapters.Counterparties;
using Telephony.Infrastructure.Adapters.Identity;
using Telephony.Infrastructure.Integrations.Binotel;
using Telephony.Infrastructure.Persistence;
using Telephony.Infrastructure.Persistence.Repositories;

namespace Telephony.Infrastructure.DependencyInjection;

public static class TelephonyInfrastructureExtensions
{
    /// <summary>
    /// DbContext, migrator, repositories, the Binotel client and settings (off without secrets, D7), and the adapters to
    /// Counterparties and Identity.
    /// </summary>
    public static IServiceCollection AddTelephonyInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Default")
                         ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        services.AddDbContext<TelephonyDbContext>(options => options.UseNpgsql(connection,
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", TelephonyDbContext.Schema)));
        services.AddScoped<ITelephonyDbContext>(sp => sp.GetRequiredService<TelephonyDbContext>());
        services.AddScoped<IDatabaseMigrator, DbMigrator<TelephonyDbContext>>();
        services.AddScoped<ICallRepository, CallRepository>();
        services.AddScoped<IInternalLineRepository, InternalLineRepository>();
        services.AddScoped<ICallSyncRepository, CallSyncRepository>();
        services.TryAddSingleton(TimeProvider.System);

        services.Configure<BinotelOptions>(configuration.GetSection(BinotelOptions.Section));
        services.AddSingleton<IBinotelSettings, BinotelSettings>();
        services.AddSingleton<BinotelRequestPace>();
        services.AddHttpClient<IBinotelApi, BinotelApiClient>(client => client.Timeout = TimeSpan.FromSeconds(30));

        services.AddScoped<ICustomerPhoneLookup, CustomerPhoneLookup>();
        services.AddScoped<ITelephonyStaff, TelephonyStaff>();
        return services;
    }
}

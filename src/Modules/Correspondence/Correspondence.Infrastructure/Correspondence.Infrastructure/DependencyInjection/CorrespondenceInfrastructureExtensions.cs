using ActivityLog.Contracts.Activity;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.DomainEvents;
using BuildingBlocks.Infrastructure.Outbox;
using Correspondence.Application.Abstractions;
using Correspondence.Application.Abstractions.Cards;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Application.Features.Activity.EventHandlers;
using Correspondence.Application.Features.Letters.Commands.SyncMailboxLetters;
using Correspondence.Application.Features.Letters.Shared;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Infrastructure.Adapters.Counterparties;
using Correspondence.Infrastructure.Adapters.Crm;
using Correspondence.Infrastructure.Adapters.Identity;
using Correspondence.Infrastructure.Integrations.Gmail;
using Correspondence.Infrastructure.Integrations.Gmail.Consent;
using Correspondence.Infrastructure.Persistence;
using Correspondence.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Correspondence.Infrastructure.DependencyInjection;

public static class CorrespondenceInfrastructureExtensions
{
    /// <summary>
    /// DbContext of schema <c>correspondence</c> with domain events and outbox, migrator, repositories, the Gmail reader
    /// (off without the OAuth client, D7), the «Журнал дій» describer and the adapters to Counterparties, Crm and Identity.
    /// </summary>
    public static IServiceCollection AddCorrespondenceInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Default")
                         ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        services.AddDomainEvents();
        services.AddScoped<IActivityDescriber, CorrespondenceActivity>();
        services.AddDbContext<CorrespondenceDbContext>((provider, options) => options
            .UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", CorrespondenceDbContext.Schema))
            .AddDomainEvents(provider));
        services.AddScoped<ICorrespondenceDbContext>(sp => sp.GetRequiredService<CorrespondenceDbContext>());
        services.AddScoped<IDatabaseMigrator, DbMigrator<CorrespondenceDbContext>>();
        services.AddScoped<ILetterRepository, LetterRepository>();
        services.AddScoped<IMailboxRepository, MailboxRepository>();
        services.AddOutbox<CorrespondenceDbContext>();
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<CardResolver>();
        services.AddScoped<CardLetters>();
        services.AddScoped<OwnLetters>();
        services.AddScoped<LetterFiles>();
        services.AddScoped<LetterIntake>();
        services.AddScoped<ICustomerCards, CustomerCards>();
        services.AddScoped<ILeadCards, LeadCards>();
        services.AddScoped<IMailboxStaff, MailboxStaff>();
        services.AddGmailReading(configuration);
        return services;
    }

    /// <summary>
    /// Requests carry tokens and the client secret: no redirects are followed. Data Protection keys are in PostgreSQL,
    /// registered by Identity in both hosts.
    /// </summary>
    private static void AddGmailReading(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GmailReadingOptions>(configuration.GetSection(GmailReadingOptions.Section));
        services.AddSingleton<GmailPace>();
        services.AddHttpClient<IGmailReader, GmailReader>(client => client.Timeout = TimeSpan.FromSeconds(60))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddHttpClient<IGmailConsent, GmailConsent>(client => client.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddDataProtection();
        services.AddSingleton<IMailboxProtector, MailboxProtector>();
    }
}

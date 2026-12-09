using Media.Contracts.Files;
using Counterparties.Contracts.Suppliers;
using Reference.Contracts.Pricing;
using ActivityLog.Contracts.Activity;
using BuildingBlocks.Infrastructure.DomainEvents;
using BuildingBlocks.Infrastructure.Outbox;
using Catalog.Application.Features.Activity.EventHandlers;
using Catalog.Application.Features.Pricing.Shared.Sewing.AutoPublication;
using Catalog.Contracts.Products;
using Catalog.Contracts.Sewing;
using Catalog.Infrastructure.Adapters.Media;
using Catalog.Infrastructure.Contracts.Products;
using Catalog.Infrastructure.Contracts.Sewing;
using Catalog.Infrastructure.Adapters.Reference;
using Microsoft.Extensions.DependencyInjection.Extensions;
using BuildingBlocks.Infrastructure.Seeding;
using Catalog.Application.Abstractions;
using Catalog.Application.Abstractions.Media;
using Catalog.Application.Abstractions.Pricing;
using Catalog.Application.Abstractions.Reference;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Persistence.Seeding.ProductCategories;
using Catalog.Infrastructure.Persistence.Configurations.Products;
using Catalog.Infrastructure.Persistence.Repositories;
using Catalog.Infrastructure.Persistence.Repositories.Sewing;
using Catalog.Application.Abstractions.Products;
using BuildingBlocks.Infrastructure.Database;

namespace Catalog.Infrastructure.DependencyInjection;

public static class CatalogInfrastructureExtensions
{
    public static IServiceCollection AddCatalogInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
                               ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");

        services.TryAddScoped<PricingInputChanges>();
        services.AddScoped<SewingPricingInputChangeInterceptor>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddDomainEvents();
        services.AddScoped<IActivityDescriber, ProductActivity>();
        services.AddScoped<IActivityDescriber, ProductCategoryActivity>();
        services.AddDbContext<CatalogDbContext>((provider, options) => options.UseNpgsql(connectionString,
                x => x.MigrationsHistoryTable("__EFMigrationsHistory", CatalogDbContext.Schema))
            .AddInterceptors(provider.GetRequiredService<SewingPricingInputChangeInterceptor>())
            .AddDomainEvents(provider));
        services.AddOutbox<CatalogDbContext>();

        services.AddScoped(typeof(ICatalogRepository<>), typeof(CatalogEfRepository<>));
        services.AddScoped(typeof(ICatalogReadRepository<>), typeof(CatalogReadEfRepository<>));
        services.AddScoped<Catalog.Application.Abstractions.Sewing.ISewingCompositionStore, SewingCompositionStore>();
        services.AddScoped<SewingCompositionReadStore>();
        services.AddScoped<Catalog.Application.Abstractions.Sewing.ISewingCompositionReadStore>(provider => provider.GetRequiredService<SewingCompositionReadStore>());
        services.AddScoped<Catalog.Application.Abstractions.Sewing.ISewingCompositionListReader>(provider => provider.GetRequiredService<SewingCompositionReadStore>());
        services.AddScoped<IDatabaseMigrator, DbMigrator<CatalogDbContext>>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Inputs.ISewingPricingInputReader, Catalog.Infrastructure.Persistence.Repositories.Pricing.Sewing.SewingPricingInputReader>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Settings.ISewingPricingSettingsReader, Catalog.Infrastructure.Persistence.Repositories.Pricing.Sewing.SewingPricingSettingsReader>();
        services.AddScoped<ISeeder, ProductCategorySeeder>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Settings.ISewingPricingSettingsWriter, Catalog.Infrastructure.Persistence.Repositories.Pricing.Sewing.SewingPricingSettingsWriter>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.ISewingPricingTransaction, Catalog.Infrastructure.Persistence.SewingPricingTransaction>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Calculations.ISewingCalculationStore, Catalog.Infrastructure.Persistence.Repositories.Pricing.Calculations.SewingCalculationStore>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Publications.ISewingPublicationStore, Catalog.Infrastructure.Persistence.Repositories.Pricing.Publications.SewingPublicationStore>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Publications.ISewingPublishedPriceReader, Catalog.Infrastructure.Persistence.Repositories.Pricing.Publications.SewingPublishedPriceReader>();

        services.AddScoped<Catalog.Application.Features.Pricing.Shared.Sewing.AutoPublication.SewingPriceStatusReader>();
        services.AddScoped<Catalog.Application.Features.Pricing.Shared.Sewing.AutoPublication.SewingPricePublisher>();
        services.AddScoped<Catalog.Application.Abstractions.Products.IProductOverviewVariantReader, Catalog.Infrastructure.Persistence.Repositories.Products.ProductOverviewVariantReader>();
        services.AddScoped<Catalog.Application.Features.Product.Shared.Overview.Items.ProductOverviewItemReader>();

        services.AddScoped<Catalog.Application.Abstractions.Pricing.Ppe.IPpePricingInputReader, Catalog.Infrastructure.Persistence.Repositories.Pricing.Ppe.PpePricingInputReader>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Ppe.Versions.IPpeRuleVersionWriter, Catalog.Infrastructure.Persistence.Repositories.Pricing.Ppe.PpeRuleVersionWriter>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.Ppe.Versions.IPpeOfferVersionWriter, Catalog.Infrastructure.Persistence.Repositories.Pricing.Ppe.PpeOfferVersionWriter>();
        services.AddScoped<Catalog.Application.Abstractions.Products.ISheetProductImportStore, Catalog.Infrastructure.Persistence.Repositories.Products.SheetProductImportStore>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.PpeSupplierPrices.IPpePriceSourceStore, Catalog.Infrastructure.Persistence.Repositories.Pricing.Ppe.PpePriceSourceStore>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.PpeSupplierPrices.Sources.IPpeSupplierFileReader, Catalog.Infrastructure.Integrations.PpeSupplierFiles.PpeSupplierFileReader>();
        services.AddHttpClient<Catalog.Infrastructure.Integrations.PpeSupplierSites.Pages.SupplierPageClient>(client => client.Timeout = TimeSpan.FromSeconds(30));
        services.Configure<Catalog.Infrastructure.Integrations.PpeSupplierSites.Cabinets.SupplierCabinetOptions>(
            configuration.GetSection(Catalog.Infrastructure.Integrations.PpeSupplierSites.Cabinets.SupplierCabinetOptions.Section));
        services.AddHttpClient<Catalog.Infrastructure.Integrations.PpeSupplierSites.Cabinets.SupplierCabinetClient>(client => client.Timeout = TimeSpan.FromSeconds(30))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        services.AddScoped<Catalog.Infrastructure.Integrations.PpeSupplierSites.Cabinets.SupplierCabinetPriceReader>();
        services.AddScoped<Catalog.Application.Abstractions.Pricing.PpeSupplierPrices.Sources.IPpeSupplierOnlinePriceReader, Catalog.Infrastructure.Integrations.PpeSupplierSites.PpeSupplierOnlinePriceReader>();
        services.AddScoped<Catalog.Application.Features.Pricing.Shared.Ppe.SupplierPrices.Running.PpePriceImportRunner>();
        services.AddScoped<Catalog.Application.Features.Pricing.Commands.RefreshDuePpeSupplierPrices.PpeScheduledPriceRefresh>();

        // Adapters from other modules' Contracts to this module's ports.
        services.AddScoped<IFabricNameReader, FabricNameReader>();
        services.AddScoped<IProductSectionReader, ProductSectionReader>();
        services.AddScoped<IProductReferenceCodeReader, ProductReferenceCodeReader>();
        services.AddScoped<IProductReferenceReader, ProductReferenceReader>();
        services.AddScoped<IPricingReferenceVersionReader, PricingReferenceVersionReader>();
        services.AddScoped<IProductMediaReader, ProductMediaReader>();
        services.AddScoped<IProductPhotoSource, ProductPhotoSource>();
        services.AddSingleton<IProductSlugGenerator, ProductSlugGenerator>();

        // Catalog.Contracts for other modules.
        services.AddScoped<ICatalogProductReader, CatalogProductReader>();
        services.AddScoped<IProductPassportReader, ProductPassportReader>();
        services.AddScoped<ISewingModelReader, SewingModelReader>();
        services.AddScoped<ISewingPriceCalculator, SewingPriceCalculator>();

        // Ports that Reference, Media and Counterparties declare in their Contracts and Catalog implements (ADR-0019).
        services.AddScoped<IPricingInputUsageSource, CatalogPricingInputUsage>();
        services.AddScoped<IPricingInputSubscriber, CatalogPricingInputSubscriber>();
        services.AddScoped<IPricingSettingsSubscriber, PricingSettingsSync>();
        services.AddScoped<IMediaFileUsageSource, CatalogMediaUsage>();
        services.AddScoped<ISupplierUsageSource, CatalogSupplierUsage>();
        return services;
    }
}

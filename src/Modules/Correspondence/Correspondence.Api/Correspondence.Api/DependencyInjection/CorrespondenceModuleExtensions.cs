using BuildingBlocks.Application.Validation;
using Correspondence.Api.Endpoints.Letters;
using Correspondence.Api.Endpoints.Mailbox;
using Correspondence.Api.Endpoints.Unsorted;
using Correspondence.Application;
using Correspondence.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Correspondence.Api.DependencyInjection;

public static class CorrespondenceModuleExtensions
{
    /// <summary>Registers «Листування» (MAIL-001): Application validators and Infrastructure.</summary>
    public static IServiceCollection AddCorrespondenceModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCorrespondenceInfrastructure(configuration);
        services.AddModuleValidators(typeof(CorrespondenceApplicationAssemblyMarker).Assembly);
        return services;
    }

    public static IEndpointRouteBuilder MapCorrespondenceEndpoints(this IEndpointRouteBuilder app) =>
        app.MapLetterEndpoints().MapUnsortedLetterEndpoints().MapMailboxEndpoints();
}

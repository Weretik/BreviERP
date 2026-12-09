using Catalog.Api.Endpoints.Passports.AttachSewingPassport;
using Catalog.Api.Endpoints.Passports.AutoLinkSewingPassports;
using Catalog.Api.Endpoints.Passports.GetSewingPassport;
using Catalog.Api.Endpoints.Passports.RemoveSewingPassport;

namespace Catalog.Api.Endpoints.Passports;

/// <summary>
/// PDF passports of sewing models (CAT-020): the card block and the bulk link of «Паспорти моделей». Page
/// «Товари» on «Права доступу» (`access:products`): GET view, PUT edit, DELETE delete, auto-link edit.
/// </summary>
internal static class PassportsEndpoints
{
    private const string Policy = "access:products";

    public static IEndpointRouteBuilder MapPassportsEndpoints(this IEndpointRouteBuilder app)
    {
        var card = app.MapGroup("api/v1/products/{id:int}/passport").RequireAuthorization(Policy).WithTags("ProductPassport");
        GetSewingPassportEndpoint.Map(card);
        AttachSewingPassportEndpoint.Map(card);
        RemoveSewingPassportEndpoint.Map(card);

        var bulk = app.MapGroup("api/v1/products/passports").RequireAuthorization(Policy).WithTags("ProductPassport");
        AutoLinkSewingPassportsEndpoint.Map(bulk);
        return app;
    }
}

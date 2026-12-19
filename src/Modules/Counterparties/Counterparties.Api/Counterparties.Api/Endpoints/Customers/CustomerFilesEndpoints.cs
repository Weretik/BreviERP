using Counterparties.Api.Endpoints.Customers.DeleteCustomerFile;
using Counterparties.Api.Endpoints.Customers.GetCustomerFileContent;
using Counterparties.Api.Endpoints.Customers.GetCustomerFiles;
using Counterparties.Api.Endpoints.Customers.UploadCustomerFile;

namespace Counterparties.Api.Endpoints.Customers;

/// <summary>«Файли» of a client card (CP-003): api/counterparties/customers/{customerId}/files.</summary>
internal static class CustomerFilesEndpoints
{
    public static IEndpointRouteBuilder MapCustomerFilesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/counterparties/customers/{customerId:guid}/files")
            .RequireAuthorization(CounterpartiesAccess.Counterparties)
            .WithTags("CustomerFiles");
        GetCustomerFilesEndpoint.Map(group).WithName("getCounterpartyCustomerFiles");
        UploadCustomerFileEndpoint.Map(group).WithName("uploadCounterpartyCustomerFile");
        GetCustomerFileContentEndpoint.Map(group).WithName("getCounterpartyCustomerFileContent");
        DeleteCustomerFileEndpoint.Map(group).WithName("deleteCounterpartyCustomerFile");
        return app;
    }
}

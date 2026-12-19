using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Application.Features.Customers.Commands.UploadCustomerFile;
using Microsoft.AspNetCore.RateLimiting;

namespace Counterparties.Api.Endpoints.Customers.UploadCustomerFile;

/// <summary>Uploads one file of a client card to the CDN (CP-003 R-01). Policy <c>Upload</c>.</summary>
internal static class UploadCustomerFileEndpoint
{
    /// <summary>100 MB file and the form fields around it.</summary>
    private const long MaxRequestBytes = 101 * 1024 * 1024;

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync)
            .WithSummary("Upload a customer file to the CDN (up to 100 MB, any type)")
            .WithDescription("Action Edit of «Контрагенти», for every client. One file per request; at most 500 files per client. No requestId: the Admin locks the button while it runs and a double file can be deleted.")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .RequireRateLimiting("Upload")
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes))
            .WithMetadata(new RequestFormLimitsAttribute { MultipartBodyLengthLimit = MaxRequestBytes })
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<CustomerFileView>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, IFormFile? file, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        if (CustomerActorClaims.Read(user) is not { } actor) return Results.Forbid();
        if (file is null) return ApiProblems.BadRequest("Оберіть файл.");
        await using var content = file.OpenReadStream();
        var result = await sender.Send(new UploadCustomerFileCommand(customerId, actor, content, file.FileName,
            file.ContentType, file.Length), cancellationToken);
        return result.IsSuccess ? Results.Created((string?)null, result.Value) : result.ToHttpResult();
    }
}

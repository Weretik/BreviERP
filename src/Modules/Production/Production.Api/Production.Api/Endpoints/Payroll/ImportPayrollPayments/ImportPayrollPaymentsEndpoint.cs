using Microsoft.AspNetCore.RateLimiting;
using Production.Application.Features.Payroll.Commands.ImportPayrollPayments;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Payroll.ImportPayrollPayments;

/// <summary>Moves the payments of the old «Цех» (Admin, PRD-D79); <c>dryRun</c> only shows them.</summary>
internal static class ImportPayrollPaymentsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("payments/import", HandleAsync).WithName("importPayrollPayments").RequireRateLimiting("HeavyOperation")
            .WithSummary("Moves the payments of the old «Цех» (Admin); nothing is saved unless every row is fine")
            .WithDescription("Each payment keeps its worker, month, day, kind, amount and comment; a repeat of the file skips payments already moved. A closed month refuses its rows.")
            .Produces<PayrollPaymentImportResult>();

    private static async Task<IResult> HandleAsync(PayrollPaymentImportInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, bool dryRun = default, CancellationToken cancellationToken = default) =>
        user.Actor() is { } actor
            ? (await sender.Send(new ImportPayrollPaymentsCommand(actor, input.Rows, dryRun),
                cancellationToken)).ToHttpResult()
            : Results.Forbid();
}

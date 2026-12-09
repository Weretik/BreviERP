namespace Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

/// <summary>Every KeepinCRM agreement, or why KeepinCRM could not be read (a Ukrainian message for the admin).</summary>
public sealed record KeepinCrmAgreementsResult(IReadOnlyList<KeepinCrmAgreement> Agreements, string? Failure)
{
    public bool IsAvailable => Failure is null;

    public static KeepinCrmAgreementsResult Success(IReadOnlyList<KeepinCrmAgreement> agreements) => new(agreements, null);

    public static KeepinCrmAgreementsResult Unavailable(string message) => new([], message);
}

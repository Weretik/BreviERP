namespace Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;

/// <summary>«Вид діяльності» and «Кількість працівників» from the client's KeepinCRM custom fields, as written (CP-002 R-09).</summary>
public sealed record KeepinCrmClientProfile(string? ActivityType, string? EmployeeCount);

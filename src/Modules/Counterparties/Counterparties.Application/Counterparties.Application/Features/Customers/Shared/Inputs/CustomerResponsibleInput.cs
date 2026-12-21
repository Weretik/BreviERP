namespace Counterparties.Application.Features.Customers.Shared.Inputs;

/// <summary>
/// «Відповідальний менеджер» of the client (CP-002 R-10): the chosen staff account, or null for none. A null
/// <c>UserId</c> keeps a KeepinCRM name that matched no employee.
/// </summary>
public sealed record CustomerResponsibleInput(int? UserId);

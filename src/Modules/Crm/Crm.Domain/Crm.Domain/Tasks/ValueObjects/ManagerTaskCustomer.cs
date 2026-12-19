namespace Crm.Domain.Tasks.ValueObjects;

/// <summary>The client card a task is about: its public id in «Контрагенти» and its name at the time.</summary>
public readonly record struct ManagerTaskCustomer(Guid PublicId, string Name);

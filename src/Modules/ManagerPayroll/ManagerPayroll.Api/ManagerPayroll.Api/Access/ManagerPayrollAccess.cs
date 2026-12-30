namespace ManagerPayroll.Api.Access;

/// <summary>
/// «Права доступу» of «Зарплата менеджерів» (MPAY-001 R-11): no role has the page by default, so only the director sees it
/// until the director grants it.
/// </summary>
internal static class ManagerPayrollAccess
{
    public const string Page = "access:manager-payroll";
}

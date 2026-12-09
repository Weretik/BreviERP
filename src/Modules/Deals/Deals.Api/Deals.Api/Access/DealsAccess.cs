namespace Deals.Api.Access;

/// <summary>
/// «Менеджер сервісу › Угоди» on «Права доступу» (DEAL-001 R-09): GET = View reads deals; «Оновити з KeepinCRM» is a POST
/// marked Edit. Admin: view and edit, Manager: view by default; the director always.
/// </summary>
internal static class DealsAccess
{
    public const string Page = "access:deals";
}

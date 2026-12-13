namespace Deals.Api.Access;

/// <summary>
/// «Менеджер сервісу › Угоди» on «Права доступу» (DEAL-001 R-09, DEAL-002 D7): GET = View; «Нова угода» = Create;
/// «Редагувати» and «Оновити з KeepinCRM» = Edit. Admin and Manager: view, create and edit by default; the director always.
/// </summary>
internal static class DealsAccess
{
    public const string Page = "access:deals";
}

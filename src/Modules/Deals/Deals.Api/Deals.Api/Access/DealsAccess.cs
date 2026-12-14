namespace Deals.Api.Access;

/// <summary>
/// «Менеджер сервісу › Угоди» on «Права доступу» (DEAL-001 R-09, DEAL-002 D7, DEAL-003 D5): GET = View; «Нова угода» =
/// Create; «Редагувати», «Етапи угод» and «Оновити з KeepinCRM» = Edit; «Видалити» = Delete. Admin: all four by default;
/// Manager: view, create and edit; the director always.
/// </summary>
internal static class DealsAccess
{
    public const string Page = "access:deals";
}

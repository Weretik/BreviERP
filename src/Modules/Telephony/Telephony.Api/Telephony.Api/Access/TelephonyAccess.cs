namespace Telephony.Api.Access;

/// <summary>
/// «Права доступу» of «Дзвінки» (TEL-001 R-11): page <c>calls</c> (the client card tab and «Слухати», Admin and Manager
/// by default) and page <c>telephony-settings</c> «Телефонія Binotel» (status and internal numbers; Edit changes the
/// numbers; Admin by default). The director always passes.
/// </summary>
internal static class TelephonyAccess
{
    public const string Calls = "access:calls";
    public const string Settings = "access:telephony-settings";
}

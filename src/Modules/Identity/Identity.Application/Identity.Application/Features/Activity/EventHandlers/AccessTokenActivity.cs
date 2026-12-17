using ActivityLog.Contracts.Activity;
using Identity.Domain.AccessTokens.Events;

namespace Identity.Application.Features.Activity.EventHandlers;

/// <summary>
/// How CLI tokens and the «Доступ через CLI» switch read in «Журнал дій» (CLI-001 D9): a token by its name and lifetime,
/// never its value or prefix; the switch as a changed field of the staff member.
/// </summary>
public sealed class AccessTokenActivity : IActivityDescriber
{
    public const string TokenSubject = "access-token";
    public const string CliAccessSubject = "cli-access";
    private const string Module = "Identity";

    public ActivityDescription? Describe(object domainEvent) => domainEvent switch
    {
        AccessTokenRecorded e => Token(e),
        CliAccessChanged e => new ActivityDescription(ActivityActions.Changed, CliAccessSubject, "Доступ через CLI",
            e.User.Value.ToString(), e.FullName, null,
            new ActivityChanges().Add("Доступ через CLI", Switch(!e.Allowed), Switch(e.Allowed)).Items, Module),
        _ => null,
    };

    private static ActivityDescription Token(AccessTokenRecorded e)
    {
        var token = e.Token;
        var (action, summary) = e.Action == AccessTokenAction.Created
            ? (ActivityActions.Created, $"Строк дії {(token.ExpiresAt - token.CreatedAt).Days} днів")
            : (ActivityActions.Cancelled, "Токен відкликано");
        return new ActivityDescription(action, TokenSubject, "Токен CLI", token.Id.ToString(), token.Name, summary, [],
            Module);
    }

    private static string Switch(bool on) => on ? "увімкнено" : "вимкнено";
}

using Ardalis.Result;
using Microsoft.AspNetCore.Http;
using IResult = Microsoft.AspNetCore.Http.IResult;

namespace BuildingBlocks.Api.Errors;

/// <summary>
/// Every error answer of the API is a Ukrainian <c>ProblemDetails</c> (RFC 9457): a refused input is 400 with
/// <c>errors</c> by field, a conflict is 409 with the reasons in <c>detail</c> and in the <c>errors</c> list. Each has
/// a machine-readable <c>code</c> (<see cref="ProblemCodes"/>); <see cref="ProblemDetailsSetup"/> adds <c>traceId</c>.
/// </summary>
public static class ApiProblems
{
    public const string InvalidTitle = "Перевірте введені дані.";
    public const string ConflictTitle = "Дані вже змінилися або суперечать іншим.";
    public const string NotFoundTitle = "Не знайдено.";
    public const string ErrorTitle = "Не вдалося виконати запит.";

    /// <summary>400 with the messages grouped by field (the identifier of each error); <c>code</c> is the first error's
    /// own code or <c>validation</c>.</summary>
    public static IResult Invalid(IEnumerable<ValidationError> errors)
    {
        var list = errors.ToList();
        var byField = list
            .GroupBy(error => error.Identifier ?? "")
            .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray());
        var first = list.FirstOrDefault();
        return Results.ValidationProblem(byField, detail: first?.ErrorMessage, title: InvalidTitle,
            extensions: WithCode(OwnCode(first?.ErrorCode) ?? ProblemCodes.Validation));
    }

    /// <summary>400 for a request refused before any handler (a missing file, a bad query value, a stale CSRF token).</summary>
    public static IResult BadRequest(string detail, string code = ProblemCodes.InvalidRequest) =>
        Results.Problem(detail: detail, statusCode: StatusCodes.Status400BadRequest, title: InvalidTitle,
            extensions: WithCode(code));

    public const string UnavailableTitle = "Зовнішній сервіс зараз недоступний.";
    public const string RefusedTitle = "Дію не виконано.";

    /// <summary>409 with the reasons joined in <c>detail</c> and kept as the <c>errors</c> list.</summary>
    public static IResult Conflict(IEnumerable<string> errors) =>
        WithErrors(StatusCodes.Status409Conflict, ConflictTitle, errors);

    /// <summary>503 when an outside service (Google, Telegram, OpenAI, the CDN) did not answer.</summary>
    public static IResult Unavailable(IEnumerable<string> errors) =>
        WithErrors(StatusCodes.Status503ServiceUnavailable, UnavailableTitle, errors);

    /// <summary>422 when an outside service answered but refused (a sync or a connection test).</summary>
    public static IResult Refused(IEnumerable<string> errors) =>
        WithErrors(StatusCodes.Status422UnprocessableEntity, RefusedTitle, errors);

    private static IResult WithErrors(int status, string title, IEnumerable<string> errors)
    {
        var list = errors.ToList();
        var extensions = WithCode(ProblemCodes.ForStatus(status));
        extensions["errors"] = list;
        return Results.Problem(detail: list.Count == 0 ? null : string.Join(" ", list), statusCode: status,
            title: title, extensions: extensions);
    }

    public static IResult NotFound() =>
        Results.Problem(statusCode: StatusCodes.Status404NotFound, title: NotFoundTitle,
            extensions: WithCode(ProblemCodes.NotFound));

    public static IResult Error() =>
        Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: ErrorTitle,
            extensions: WithCode(ProblemCodes.Unexpected));

    private static Dictionary<string, object?> WithCode(string code) => new() { ["code"] = code };

    /// <summary>
    /// A code a rule chose itself. FluentValidation names its built-in checks <c>NotEmptyValidator</c> and the like;
    /// those say nothing to a client, so the answer falls back to <c>validation</c>.
    /// </summary>
    private static string? OwnCode(string? errorCode) =>
        string.IsNullOrWhiteSpace(errorCode) || errorCode.EndsWith("Validator", StringComparison.Ordinal)
            ? null
            : errorCode;
}

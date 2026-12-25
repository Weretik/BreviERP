# BuildingBlocks.Api

## Purpose

BuildingBlocks.Api turns an Ardalis `Result` into the HTTP answer and every error into RFC 9457 `ProblemDetails`.

- [ResultToHttpResult](../../../../../src/BuildingBlocks/BuildingBlocks.Api/Errors/ResultToHttpResult.cs): the one mapping of a result.
- [ApiProblems](../../../../../src/BuildingBlocks/BuildingBlocks.Api/Errors/ApiProblems.cs): the error bodies.
- [ProblemCodes](../../../../../src/BuildingBlocks/BuildingBlocks.Api/Errors/ProblemCodes.cs): the `code` words.
- [ProblemDetailsSetup](../../../../../src/BuildingBlocks/BuildingBlocks.Api/Errors/ProblemDetailsSetup.cs): `AddApiProblemDetails()` adds `code` and `traceId` to errors that do not come from a result (binding failures, empty 401/403/404/429 through status code pages, exceptions in [GlobalExceptionHandler](../../../../../src/BuildingBlocks/BuildingBlocks.Api/Errors/GlobalExceptionHandler.cs)).

## Mapping

```text
ResultStatus.Ok           → 200 OK with value
ResultStatus.NotFound     → 404, code "not_found"
ResultStatus.Invalid      → 400, code = the rule's own error code or "validation", errors = { field: [messages] }
ResultStatus.Conflict     → 409, code "conflict", errors = [messages]
ResultStatus.Forbidden    → 403, code "forbidden"
ResultStatus.Unauthorized → 401, code "unauthorized"
ResultStatus.Unavailable  → 503, code "unavailable", errors = [messages]
Error, outside refusal    → 422, code "refused", errors = [messages] (ToHttpResultWithRefusal)
other/unmapped            → 500, code "unexpected"
```

## Rule

Minimal API endpoints call the shared `ToHttpResult` / `ToNoContentHttpResult` extension methods (`BuildingBlocks.Api/Errors/ResultToHttpResult.cs`) after `ISender.Send`. Public site groups use `WithPublicResponseCache` (`BuildingBlocks.Api/Http/`). They do not reinterpret Result statuses manually for each endpoint unless the documented API contract requires an existing extension defined by project rules.

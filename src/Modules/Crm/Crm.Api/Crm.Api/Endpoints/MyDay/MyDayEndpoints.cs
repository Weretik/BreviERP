using Crm.Api.Access;
using Crm.Api.Endpoints.MyDay.CreateCrmMyDayTask;
using Crm.Api.Endpoints.MyDay.EditCrmMyDayTask;
using Crm.Api.Endpoints.MyDay.GetCrmMyDay;

namespace Crm.Api.Endpoints.MyDay;

/// <summary>«Менеджер сервісу › Мій день» (LEAD-001 R-17, R-18): today's own leads and tasks, and own tasks (also
/// given and changed from a client card, правка 19.12 п.54).</summary>
internal static class MyDayEndpoints
{
    public static IEndpointRouteBuilder MapMyDayEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/crm/my-day").RequireAuthorization(CrmAccess.MyDay)
            .WithTags("MyDay");
        GetCrmMyDayEndpoint.Map(group);
        CreateCrmMyDayTaskEndpoint.Map(group);
        EditCrmMyDayTaskEndpoint.Map(group);
        return app;
    }
}

namespace Crm.Application.Features.MyDay.Queries.GetMyDay;

/// <summary>The group of a task on «Мій день» (R-17), computed on read and never stored.</summary>
public static class MyDayTaskGroup
{
    public const string FromManager = "FromManager";
    public const string Crm = "Crm";
    public const string Own = "Own";

    /// <summary>A link to a client or a lead wins; otherwise an own task or one given by somebody else.</summary>
    public static string Of(int authorUserId, int assigneeUserId, Guid? customerPublicId, long? leadId) =>
        customerPublicId is not null || leadId is not null ? Crm
        : authorUserId == assigneeUserId ? Own
        : FromManager;
}

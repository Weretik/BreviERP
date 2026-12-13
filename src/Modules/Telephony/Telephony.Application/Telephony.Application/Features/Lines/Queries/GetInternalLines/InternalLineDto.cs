namespace Telephony.Application.Features.Lines.Queries.GetInternalLines;

/// <summary>A mapping with the number of calls of the line and the employee name Binotel sent last.</summary>
public sealed record InternalLineDto(Guid Id, string Number, int StaffUserId, string StaffName, int CallCount,
    string? BinotelName);

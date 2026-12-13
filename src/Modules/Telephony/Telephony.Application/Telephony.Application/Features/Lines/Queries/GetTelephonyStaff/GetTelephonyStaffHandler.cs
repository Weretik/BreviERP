using Telephony.Application.Abstractions.People;

namespace Telephony.Application.Features.Lines.Queries.GetTelephonyStaff;

public sealed class GetTelephonyStaffHandler(ITelephonyStaff staff)
    : IQueryHandler<GetTelephonyStaffQuery, IReadOnlyList<TelephonyStaffDto>>
{
    public async ValueTask<IReadOnlyList<TelephonyStaffDto>> Handle(GetTelephonyStaffQuery query,
        CancellationToken cancellationToken) =>
        (await staff.ListAsync(cancellationToken)).Select(x => new TelephonyStaffDto(x.Id, x.Name)).ToArray();
}

namespace Telephony.Application.Features.Calls.Queries.GetCustomerCalls;

/// <summary>A page of a client's calls.</summary>
/// <param name="Connected">Binotel is set up (API or webhook); false explains an empty list.</param>
/// <param name="HasPhones">The client's contacts have at least one phone; false explains an empty list.</param>
public sealed record CustomerCallsDto(
    IReadOnlyList<CustomerCallDto> Items,
    int Page,
    int PageSize,
    int Total,
    bool Connected,
    bool HasPhones);

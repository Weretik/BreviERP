namespace Crm.Application.Features.Tasks.Commands.LinkTasksToCustomers;

/// <summary>
/// Links tasks that have no client to the client card they are about, without copies (CARD-001): the one client that has
/// the company name, which is the lead's for a lead's task, else the title or its part after «:». A task whose client
/// cannot be told for sure stays as it is, and a task linked this way once is never linked again, so a client someone
/// removed stays removed. Run at every deploy; no user sends it.
/// </summary>
public sealed record LinkTasksToCustomersCommand : ICommand<Result<LinkTasksToCustomersResponse>>;

/// <param name="Unlinked">Ids of the tasks left without a client.</param>
public sealed record LinkTasksToCustomersResponse(int Linked, IReadOnlyList<long> Unlinked);

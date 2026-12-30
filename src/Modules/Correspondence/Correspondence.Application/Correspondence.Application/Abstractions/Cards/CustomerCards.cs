namespace Correspondence.Application.Abstractions.Cards;

/// <param name="Ids">The client and the clients merged into it: letters may be attached to any of them.</param>
/// <param name="Emails">E-mails of every contact, lower case.</param>
public sealed record CustomerCard(IReadOnlyList<CustomerId> Ids, IReadOnlyList<Guid> PublicIds,
    IReadOnlyList<string> KeepinIds, IReadOnlyList<string> Emails);

/// <summary>A client as another record names it.</summary>
public sealed record CustomerName(Guid PublicId, string Name, bool Active);

/// <summary>A client that has <paramref name="Email"/> (lower case).</summary>
public sealed record CustomerByEmail(string Email, CustomerName Customer);

/// <summary>An active client a letter can be attached to.</summary>
public sealed record AttachableCustomer(CustomerId Id, string Name);

using Correspondence.Domain.Letters.Enums;

namespace Correspondence.Domain.Letters.Parts;

/// <summary>One participant of a letter, a part of <see cref="Letter"/>.</summary>
public sealed class LetterAddress
{
    public const int NameMaxLength = 200;

    private LetterAddress()
    {
        Address = string.Empty;
    }

    internal LetterAddress(ParticipantRole role, string address, string? name, bool isCounterpart)
    {
        Role = role;
        Address = address;
        Name = name;
        IsCounterpart = isCounterpart;
    }

    public ParticipantRole Role { get; private set; }
    public string Address { get; private set; }
    public string? Name { get; private set; }

    /// <summary>The other side of the letter: cards are found by these addresses (MAIL-001 R-03).</summary>
    public bool IsCounterpart { get; private set; }

    internal void MarkColleague() => IsCounterpart = false;
}

namespace Shipping.Domain.Addresses.Content;

/// <summary>
/// What a delivery address says (SHP-001 R-01): kind, city, branch or street, recipient and phone, an optional label and
/// comment. Texts are trimmed; a shipment keeps a copy of it, so a later change of the address changes no shipment.
/// </summary>
public readonly record struct AddressContent
{
    public const int CityMaxLength = 100;
    public const int PointMaxLength = 200;
    public const int RecipientMaxLength = 150;
    public const int LabelMaxLength = 100;
    public const int CommentMaxLength = 500;

    private AddressContent(DeliveryKind kind, string city, string point, string recipientName, RecipientPhone phone,
        string? label, string? comment)
        : this(kind, city, point, recipientName, phone.Value, label, comment)
    {
    }

    /// <summary>For reading a stored address back: the values were checked when it was created.</summary>
    private AddressContent(DeliveryKind kind, string city, string point, string recipientName, string recipientPhone,
        string? label, string? comment)
    {
        Kind = kind;
        City = city;
        Point = point;
        RecipientName = recipientName;
        RecipientPhone = recipientPhone;
        Label = label;
        Comment = comment;
    }

    public DeliveryKind Kind { get; }
    public string City { get; }

    /// <summary>The branch or parcel locker number («12»), or the street, house and flat for a courier.</summary>
    public string Point { get; }

    public string RecipientName { get; }

    /// <summary>12 digits, checked by <see cref="Content.RecipientPhone"/>.</summary>
    public string RecipientPhone { get; }

    public string? Label { get; }
    public string? Comment { get; }

    public static DomainResult<AddressContent> Create(DeliveryKind kind, string? city, string? point,
        string? recipientName, string? recipientPhone, string? label, string? comment)
    {
        if (!Enum.IsDefined(kind)) return AddressBookErrors.KindInvalid;
        var cityText = Clean(city);
        if (cityText is null || cityText.Length > CityMaxLength) return AddressBookErrors.CityInvalid;
        var pointText = Clean(point);
        if (pointText is null || pointText.Length > PointMaxLength) return AddressBookErrors.PointInvalid;
        var recipient = Clean(recipientName);
        if (recipient is null || recipient.Length > RecipientMaxLength) return AddressBookErrors.RecipientInvalid;
        var phone = Content.RecipientPhone.Create(recipientPhone);
        if (phone.IsFailure) return phone.Error!;
        var labelText = Clean(label);
        if (labelText is { Length: > LabelMaxLength }) return AddressBookErrors.LabelTooLong;
        var commentText = Clean(comment);
        if (commentText is { Length: > CommentMaxLength }) return AddressBookErrors.CommentTooLong;
        return new AddressContent(kind, cityText, pointText, recipient, phone.Value, labelText, commentText);
    }

    /// <summary>«Київ, відділення №12» as the card and the journal show it.</summary>
    public string Title => TitleOf(Kind, City, Point);

    /// <summary>The title from the stored columns, so a read projection builds it without the value object.</summary>
    public static string TitleOf(DeliveryKind kind, string city, string point) => kind switch
    {
        DeliveryKind.Branch => $"{city}, відділення №{point}",
        DeliveryKind.Postomat => $"{city}, поштомат №{point}",
        _ => $"{city}, {point}"
    };

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

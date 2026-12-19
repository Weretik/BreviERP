namespace Shipping.Domain.Shipments;

/// <summary>When it was sent, how many seats (places) and a comment (SHP-001 R-03).</summary>
public readonly record struct ShipmentDetails
{
    public const int MaxSeats = 99;
    public const int CommentMaxLength = 500;

    private ShipmentDetails(DateOnly sentOn, int seats, string? comment)
    {
        SentOn = sentOn;
        Seats = seats;
        Comment = comment;
    }

    public DateOnly SentOn { get; }
    public int Seats { get; }
    public string? Comment { get; }

    /// <param name="today">The date in Kyiv: a shipment is not sent in the future.</param>
    public static DomainResult<ShipmentDetails> Create(DateOnly sentOn, int seats, string? comment, DateOnly today)
    {
        if (sentOn > today) return ShipmentErrors.SentInFuture;
        if (seats is < 1 or > MaxSeats) return ShipmentErrors.SeatsInvalid;
        var text = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (text is { Length: > CommentMaxLength }) return ShipmentErrors.CommentTooLong;
        return new ShipmentDetails(sentOn, seats, text);
    }
}

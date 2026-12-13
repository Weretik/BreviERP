namespace Telephony.Domain.Lines;

/// <summary>Rules of internal numbers (TEL-001 R-09); messages are shown as they are.</summary>
public static class InternalLineErrors
{
    public static Error NumberInvalid { get; } = Error.Validation("Telephony.Line.Number.Invalid",
        $"Внутрішній номер — від 1 до {InternalNumber.MaxLength} цифр.", "number");

    public static Error StaffRequired { get; } =
        Error.Validation("Telephony.Line.Staff.Required", "Оберіть менеджера.", "staffUserId");

    public static Error StaffNameRequired { get; } =
        Error.Validation("Telephony.Line.StaffName.Required", "У менеджера немає імені.", "staffUserId");

    public static Error StaffNotFound { get; } = Error.Validation("Telephony.Line.Staff.NotFound",
        "Такого активного користувача немає. Оберіть менеджера зі списку.", "staffUserId");

    public static Error NumberTaken { get; } =
        Error.Conflict("Telephony.Line.Number.Taken", "Цей внутрішній номер уже прив'язано.");

    public static Error NotFound { get; } = Error.NotFound("Telephony.Line.NotFound", "Внутрішній номер не знайдено.");
}

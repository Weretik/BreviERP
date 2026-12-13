using Telephony.Domain.Calls.ValueObjects;

namespace Telephony.Domain.Calls;

/// <summary>Rules of a call (TEL-001 R-01); codes are stable, messages are shown as they are.</summary>
public static class CallErrors
{
    public static Error BinotelIdInvalid { get; } =
        Error.Validation("Telephony.Call.BinotelId.Invalid", "Дзвінок Binotel має мати номер generalCallID.", "generalCallID");

    public static Error StartRequired { get; } =
        Error.Validation("Telephony.Call.Start.Required", "Дзвінок має мати час початку.", "startTime");

    public static Error DirectionInvalid { get; } =
        Error.Validation("Telephony.Call.Direction.Invalid", "Невідомий тип дзвінка: має бути вхідний або вихідний.", "callType");

    public static Error ExternalNumberInvalid { get; } = Error.Validation("Telephony.Call.ExternalNumber.Invalid",
        $"Номер співрозмовника має мати щонайменше {ExternalPhone.MinDigits} цифри.", "externalNumber");

    public static Error ExternalNumberTooLong { get; } = Error.Validation("Telephony.Call.ExternalNumber.TooLong",
        $"Номер співрозмовника може мати до {ExternalPhone.MaxLength} символів.", "externalNumber");

    public static Error InternalNumberTooLong { get; } = Error.Validation("Telephony.Call.InternalNumber.TooLong",
        $"Внутрішній номер може мати до {Call.InternalNumberMaxLength} символів.", "internalNumber");

    public static Error SecondsNegative { get; } = Error.Validation("Telephony.Call.Seconds.Negative",
        "Час очікування і розмови не може бути від'ємним.", "billsec");

    public static Error NotFound { get; } = Error.NotFound("Telephony.Call.NotFound", "Дзвінок не знайдено.");

    public static Error NoRecording { get; } =
        Error.Conflict("Telephony.Call.NoRecording", "У цього дзвінка немає запису.");
}

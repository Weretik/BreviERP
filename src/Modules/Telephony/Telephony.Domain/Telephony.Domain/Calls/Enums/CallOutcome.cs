namespace Telephony.Domain.Calls.Enums;

/// <summary>How a call ended, grouped from Binotel's <c>disposition</c> (TEL-001 R-01).</summary>
public enum CallOutcome
{
    /// <summary>«Розмова»: ANSWER, TRANSFER.</summary>
    Answered = 0,

    /// <summary>«Без відповіді»: NOANSWER, CANCEL.</summary>
    NoAnswer = 1,

    /// <summary>«Зайнято»: BUSY.</summary>
    Busy = 2,

    /// <summary>«Не вдалося»: CONGESTION, CHANUNAVAIL, FAILED.</summary>
    Failed = 3,

    /// <summary>«Голосова пошта»: VM, VM-SUCCESS.</summary>
    Voicemail = 4,

    /// <summary>«Інше»: any other disposition (SMS, fax, online).</summary>
    Other = 5
}

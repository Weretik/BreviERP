using System.Text.Json.Serialization;

namespace ManagerPayroll.Application.Abstractions.Sources;

/// <summary>Why a deal of the month is in nobody's salary (MPAY-001 R-08).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<LeftOutReason>))]
public enum LeftOutReason
{
    NoPrepayment,
    Failed,
    Currency,

    /// <summary>Nobody is responsible, or an employee without the role Manager.</summary>
    NoManager,

    /// <summary>It is in a payout of another month or manager.</summary>
    AlreadyPaid,

    /// <summary>It became a sale after its manager was paid for the month.</summary>
    AfterPayout
}

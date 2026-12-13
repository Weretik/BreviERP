namespace Telephony.Application.Features.Sync.Queries.GetTelephonyStatus;

/// <summary>What is set up for Binotel and how far the calls are loaded (TEL-001 R-10); never the secrets.</summary>
public sealed record GetTelephonyStatusQuery : IQuery<TelephonyStatusDto>;

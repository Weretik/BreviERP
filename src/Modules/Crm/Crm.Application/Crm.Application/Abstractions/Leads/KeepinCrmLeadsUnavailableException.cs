namespace Crm.Application.Abstractions.Leads;

/// <summary>
/// KeepinCRM leads cannot be read (not set up, network, HTTP or JSON failure). The message is a Ukrainian reason for the
/// sync state; Brevi data stays unchanged.
/// </summary>
public sealed class KeepinCrmLeadsUnavailableException(string message, Exception? inner = null)
    : Exception(message, inner);

using Crm.Domain.Leads.Enums;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Domain.Leads;

/// <summary>The sheet «Лиды Brevi» as the inlet of new companies (LEAD-001 R-02, R-03, R-12).</summary>
public sealed partial class Lead
{
    private Lead(LeadSheetRow row, DateTimeOffset now)
    {
        Source = LeadSource.Sheet;
        SheetNotes = LeadLimits.Cut(row.SheetNotes, LeadLimits.LongText);
        Stage = LeadStage.New;
        CreatedAt = now;
        Version = 1;
        ApplySheet(row, now);
    }

    public static Lead Create(LeadSheetRow row, DateTimeOffset now) =>
        new(row, now);

    /// <summary>
    /// Writes the sheet fields; returns true when something changed or the lead came back to the sheet. A sheet lead takes
    /// every value (a lead also linked to KeepinCRM keeps a value the sheet leaves empty, so the two sources do not undo
    /// each other); a lead of another source with the same company only fills its empty fields (R-13). The calling work
    /// is never touched (R-12).
    /// </summary>
    public bool ApplySheet(LeadSheetRow row, DateTimeOffset now)
    {
        var before = Fingerprint();
        var own = Source == LeadSource.Sheet;
        var linked = KeepinCrmClientId is not null;
        string? Pick(string? value, string? current, int max) =>
            own ? Text(value, max) ?? (linked ? current : null) : current ?? Text(value, max);

        SourceId = row.SourceId;
        if (own) NameKey = KeyOf(row.Company);
        AddedOn = own ? row.AddedOn : AddedOn ?? row.AddedOn;
        Category = Pick(row.Category, Category, LeadLimits.CategoryMaxLength);
        Company = own ? Text(row.Company, LeadLimits.ShortText) ?? $"Лід {row.SourceId}" : Company;
        Region = Pick(row.Region, Region, LeadLimits.ShortText);
        Industry = Pick(row.Industry, Industry, LeadLimits.ShortText);
        Scale = Pick(row.Scale, Scale, LeadLimits.LongText);
        Signal = Pick(row.Signal, Signal, LeadLimits.LongText);
        SignalDate = own ? row.SignalDate : SignalDate ?? row.SignalDate;
        FactOrPlan = Pick(row.FactOrPlan, FactOrPlan, LeadLimits.ShortText);
        SignalUrl = Pick(row.SignalUrl, SignalUrl, LeadLimits.LongText);
        VolumeReason = Pick(row.VolumeReason, VolumeReason, LeadLimits.LongText);
        Offer = Pick(row.Offer, Offer, LeadLimits.LongText);
        Website = Pick(row.Website, Website, LeadLimits.LongText);
        Contacts = Pick(row.Contacts, Contacts, LeadLimits.LongText);
        WhomToCall = Pick(row.WhomToCall, WhomToCall, LeadLimits.ShortText);
        TenderCheck = Pick(row.TenderCheck, TenderCheck, LeadLimits.LongText);
        CallReason = Pick(row.CallReason, CallReason, LeadLimits.LongText);
        Reliability = Pick(row.Reliability, Reliability, LeadLimits.ShortText);
        Email = Pick(row.Email, Email, LeadLimits.ShortText);
        var changed = !InSheet || before != Fingerprint();
        InSheet = true;
        SyncedAt = now;
        return changed;
    }

    /// <summary>
    /// «ТОВ "Ромашка"» and «тов  ромашка» give the same key: case, quotes and extra spaces are ignored, so the AI
    /// rewriting the quotes does not make a new lead.
    /// </summary>
    public static string KeyOf(string company)
    {
        var text = new string(company.Select(c => "\"'«»„“”‘’`".Contains(c) ? ' ' : char.ToLowerInvariant(c)).ToArray());
        var key = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return key.Length <= LeadLimits.ShortText ? key : key[..LeadLimits.ShortText];
    }

    public void MarkGoneFromSheet(DateTimeOffset now)
    {
        InSheet = false;
        SyncedAt = now;
    }

    /// <summary>Every company field in one text, to tell whether a source changed anything.</summary>
    private string Fingerprint() => string.Join('\u001f', SourceId, KeepinCrmClientId, AddedOn, Category, Company, Region,
        Industry, Scale, Signal, SignalDate, FactOrPlan, SignalUrl, VolumeReason, Offer, Website, Contacts, WhomToCall,
        TenderCheck, CallReason, Reliability, Email, Note);
}

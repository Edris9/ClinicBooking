namespace ClinicBooking.Domain.Journal;

/// <summary>An immutable correction to a signed entry.</summary>
public sealed record JournalAddendum
{
    internal JournalAddendum(Guid id, Guid journalEntryId, Guid patientId, Guid? visitId, string text,
        string createdBy, DateTimeOffset createdAt)
    {
        Id = id;
        JournalEntryId = journalEntryId;
        PatientId = patientId;
        VisitId = visitId;
        Text = text;
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    /// <summary>Unique identifier.</summary>
    public Guid Id { get; }
    /// <summary>Identifier of the signed entry.</summary>
    public Guid JournalEntryId { get; }
    /// <summary>Patient pseudonym.</summary>
    public Guid PatientId { get; }
    /// <summary>Associated encounter, if any.</summary>
    public Guid? VisitId { get; }
    /// <summary>Correction text.</summary>
    public string Text { get; }
    /// <summary>Author identifier.</summary>
    public string CreatedBy { get; }
    /// <summary>Creation time in UTC.</summary>
    public DateTimeOffset CreatedAt { get; }
}

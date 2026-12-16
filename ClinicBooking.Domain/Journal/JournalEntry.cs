using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>A draft or signed journal entry. Signed text cannot be changed.</summary>
public sealed class JournalEntry : ClinicalRecord
{
    private JournalEntry(Guid patientId, Guid? visitId, string rawText, string editedText, string language,
        string model, string modelVersion, DateTimeOffset createdAt, string createdBy)
        : this(Guid.NewGuid(), patientId, visitId, rawText, editedText, language, model, modelVersion,
            createdAt, createdBy)
    { }

    private JournalEntry(Guid id, Guid patientId, Guid? visitId, string rawText, string editedText,
        string language, string model, string modelVersion, DateTimeOffset createdAt, string createdBy)
        : base(id, patientId, visitId, createdAt, createdBy)
    {
        RawText = rawText;
        EditedText = editedText;
        Language = language;
        Model = model;
        ModelVersion = modelVersion;
    }

    /// <summary>Original transcription.</summary>
    public string RawText { get; }
    /// <summary>Reviewed text, editable only before signing.</summary>
    public string EditedText { get; private set; }
    /// <summary>Transcription language.</summary>
    public string Language { get; }
    /// <summary>Transcription model.</summary>
    public string Model { get; }
    /// <summary>Transcription model version.</summary>
    public string ModelVersion { get; }
    /// <summary>Signing user, if signed.</summary>
    public string? SignedBy { get; private set; }
    /// <summary>UTC signing time, if signed.</summary>
    public DateTimeOffset? SignedAt { get; private set; }
    /// <summary>Whether the entry has been signed.</summary>
    public bool IsSigned => SignedAt.HasValue;

    /// <summary>Creates a draft; no AI-generated content is implicitly signed.</summary>
    public static Result<JournalEntry> Create(Guid patientId, Guid? visitId, string? rawText, string? editedText,
        string? language, string? model, string? modelVersion, DateTimeOffset createdAt, string? createdBy)
        => Create(Guid.NewGuid(), patientId, visitId, rawText, editedText, language, model, modelVersion,
            createdAt, createdBy);

    /// <summary>Creates a dictation from a trusted import while preserving its source identifier.</summary>
    public static Result<JournalEntry> Create(Guid id, Guid patientId, Guid? visitId, string? rawText,
        string? editedText, string? language, string? model, string? modelVersion, DateTimeOffset createdAt,
        string? createdBy)
    {
        if (id == Guid.Empty || !ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            rawText is null || editedText is null ||
            string.IsNullOrWhiteSpace(language) || string.IsNullOrWhiteSpace(model) ||
            string.IsNullOrWhiteSpace(modelVersion))
        {
            return Result<JournalEntry>.Failure(new Error("JournalEntry.Invalid", "Ogiltigt diktat."));
        }

        return Result<JournalEntry>.Success(new JournalEntry(id, patientId, visitId, rawText, editedText,
            language, model, modelVersion, createdAt, createdBy!.Trim()));
    }

    /// <summary>Updates draft text; signed entries require an addendum instead.</summary>
    public Result Edit(string? text, string? userId, DateTimeOffset changedAt)
    {
        if (IsSigned)
        {
            return Result.Failure(new Error("JournalEntry.Signed", "Signerad anteckning kan inte ändras."));
        }

        if (text is null)
        {
            return Result.Failure(new Error("JournalEntry.InvalidText", "Texten saknas."));
        }

        var modification = RecordModification(userId, changedAt);
        if (modification.IsFailure)
        {
            return modification;
        }

        EditedText = text;
        return Result.Success();
    }

    /// <summary>Signs a non-empty draft using a caller-supplied UTC clock value.</summary>
    public Result Sign(string? userId, DateTimeOffset signedAt)
    {
        if (IsSigned)
        {
            return Result.Failure(new Error("JournalEntry.Signed", "Anteckningen är redan signerad."));
        }

        if (string.IsNullOrWhiteSpace(EditedText))
        {
            return Result.Failure(new Error("JournalEntry.InvalidSignature", "Signeringen är ogiltig."));
        }

        var modification = RecordModification(userId, signedAt);
        if (modification.IsFailure)
        {
            return modification;
        }

        SignedBy = userId!.Trim();
        SignedAt = signedAt;
        return Result.Success();
    }

    /// <summary>Creates a correction without modifying the signed entry.</summary>
    public Result<JournalAddendum> AddCorrection(string? text, string? userId, DateTimeOffset createdAt)
    {
        if (!IsSigned)
        {
            return Result<JournalAddendum>.Failure(
                new Error("JournalEntry.NotSigned", "Tillägg kräver en signerad anteckning."));
        }

        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(userId) ||
            createdAt.Offset != TimeSpan.Zero || createdAt < SignedAt)
        {
            return Result<JournalAddendum>.Failure(
                new Error("JournalEntry.InvalidAddendum", "Tillägget är ogiltigt."));
        }

        return Result<JournalAddendum>.Success(new JournalAddendum(
            Guid.NewGuid(), Id, PatientId, VisitId, text, userId.Trim(), createdAt));
    }

    /// <summary>Prevents deletion of signed notes; corrections must be addenda.</summary>
    public override Result SoftDelete(string? userId, DateTimeOffset deletedAt) =>
        IsSigned
            ? Result.Failure(new Error("JournalEntry.Signed", "Signerad anteckning kan inte raderas."))
            : base.SoftDelete(userId, deletedAt);
}

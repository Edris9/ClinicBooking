using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>A draft or signed journal entry. Signed text cannot be changed.</summary>
public sealed class JournalEntry : Entity<Guid>
{
    private JournalEntry(Guid id, Guid patientId, string rawText, string editedText, string language,
        string model, string modelVersion)
    {
        Id = id;
        PatientId = patientId;
        RawText = rawText;
        EditedText = editedText;
        Language = language;
        Model = model;
        ModelVersion = modelVersion;
    }

    /// <summary>Patient pseudonym.</summary>
    public Guid PatientId { get; }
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
    public static Result<JournalEntry> Create(Guid patientId, string? rawText, string? editedText,
        string? language, string? model, string? modelVersion)
    {
        if (patientId == Guid.Empty || rawText is null || editedText is null ||
            string.IsNullOrWhiteSpace(language) || string.IsNullOrWhiteSpace(model) ||
            string.IsNullOrWhiteSpace(modelVersion))
        {
            return Result<JournalEntry>.Failure(new Error("JournalEntry.Invalid", "Ogiltigt diktat."));
        }

        return Result<JournalEntry>.Success(new JournalEntry(Guid.NewGuid(), patientId, rawText, editedText,
            language, model, modelVersion));
    }

    /// <summary>Updates draft text; signed entries require an addendum instead.</summary>
    public Result Edit(string? text)
    {
        if (IsSigned)
        {
            return Result.Failure(new Error("JournalEntry.Signed", "Signerad anteckning kan inte ändras."));
        }

        if (text is null)
        {
            return Result.Failure(new Error("JournalEntry.InvalidText", "Texten saknas."));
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

        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(EditedText) ||
            signedAt.Offset != TimeSpan.Zero || signedAt == default)
        {
            return Result.Failure(new Error("JournalEntry.InvalidSignature", "Signeringen är ogiltig."));
        }

        SignedBy = userId;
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
            Guid.NewGuid(), Id, PatientId, text, userId, createdAt));
    }
}

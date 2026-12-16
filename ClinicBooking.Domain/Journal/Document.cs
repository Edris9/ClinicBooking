using ClinicBooking.SharedKernel;

namespace ClinicBooking.Domain.Journal;

/// <summary>Metadata for a patient document; content storage is handled separately.</summary>
public sealed class Document : ClinicalRecord<Document>
{
    private Document(Guid patientId, Guid? visitId, string title, string contentType, string storageKey,
        DateTimeOffset createdAt, string createdBy) : base(patientId, visitId, createdAt, createdBy)
    {
        Title = title;
        ContentType = contentType;
        StorageKey = storageKey;
    }

    public string Title { get; }
    public string ContentType { get; }
    public string StorageKey { get; }

    public static Result<Document> Create(Guid patientId, Guid? visitId, string? title, string? contentType,
        string? storageKey, DateTimeOffset createdAt, string? createdBy)
    {
        if (!ValidMetadata(patientId, visitId, createdAt, createdBy) ||
            string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(contentType) ||
            string.IsNullOrWhiteSpace(storageKey))
        {
            return Result<Document>.Failure(new Error("Document.Invalid", "Dokumentuppgifterna är ogiltiga."));
        }

        return Result<Document>.Success(new Document(patientId, visitId, title.Trim(),
            contentType.Trim(), storageKey.Trim(), createdAt, createdBy!.Trim()));
    }
}

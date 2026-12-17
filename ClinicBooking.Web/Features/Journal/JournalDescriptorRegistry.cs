using System.Globalization;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MudBlazor;

namespace ClinicBooking.Web.Features.Journal;

public interface IJournalDescriptorRegistry
{
    IReadOnlyList<IEntityDescriptor> All { get; }
    IEntityDescriptor? Find(string key);
}

public sealed class JournalDescriptorRegistry : IJournalDescriptorRegistry
{
    public JournalDescriptorRegistry()
    {
        All =
        [
            Diagnosis(),
            Medication(),
            Allergy(),
            Visit(),
            Measurement(),
            Dictation(),
            Vaccination(),
            Procedure(),
            Referral(),
            Document()
        ];
    }

    public IReadOnlyList<IEntityDescriptor> All { get; }
    public IEntityDescriptor? Find(string key) =>
        All.FirstOrDefault(item => item.Key == key);

    private static EntityDescriptor<Diagnosis> Diagnosis() =>
        new(JournalEntityNames.Diagnosis, "Diagnoser", Icons.Material.Filled.MedicalServices,
        [
            new("Kod", item => item.Icd10Code),
            new("Beskrivning", item => item.Description),
            new("Status", item => item.Status.ToString()),
            new("Datum", item => Date(item.OnsetDate))
        ],
        [
            new(JournalFieldNames.Code, "ICD-10-kod"),
            new(JournalFieldNames.Description, "Beskrivning"),
            new(JournalFieldNames.Status, "Status", item => item?.Status.ToString() ?? nameof(DiagnosisStatus.Active)),
            new(JournalFieldNames.OnsetDate, "Debutdatum", item => Date(item?.OnsetDate)),
            new(JournalFieldNames.Notes, "Anteckning", item => item?.Notes, null, false)
        ],
        (patientId, _, fields, userId) => Domain.Journal.Diagnosis.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.Code],
            fields[JournalFieldNames.Description], null,
            Enum.Parse<DiagnosisStatus>(fields[JournalFieldNames.Status]),
            Date(fields, JournalFieldNames.OnsetDate), null, userId,
            Optional(fields, JournalFieldNames.Notes), TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Medication> Medication() =>
        new(JournalEntityNames.Medication, "Mediciner", Icons.Material.Filled.Medication,
        [
            new("Läkemedel", item => $"{item.DrugName} {item.Strength}"),
            new("ATC", item => item.AtcCode),
            new("Status", item => item.Status.ToString()),
            new("Start", item => Date(item.StartDate))
        ],
        [
            new(JournalFieldNames.AtcCode, "ATC"),
            new(JournalFieldNames.DrugName, "Läkemedel"),
            new(JournalFieldNames.Strength, "Styrka"),
            new(JournalFieldNames.Form, "Form"),
            new(JournalFieldNames.Dose, "Dos"),
            new(JournalFieldNames.Frequency, "Frekvens"),
            new(JournalFieldNames.Route, "Administreringsväg"),
            new(JournalFieldNames.StartDate, "Startdatum"),
            new(JournalFieldNames.DiagnosisId, "Diagnos-ID"),
            new(JournalFieldNames.Substance, "Substans", item => item?.Substance, null, false)
        ],
        (patientId, _, fields, userId) => Domain.Journal.Medication.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.AtcCode],
            Optional(fields, JournalFieldNames.Substance) ?? fields[JournalFieldNames.DrugName],
            fields[JournalFieldNames.DrugName], fields[JournalFieldNames.Strength], fields[JournalFieldNames.Form],
            fields[JournalFieldNames.Dose], fields[JournalFieldNames.Frequency], fields[JournalFieldNames.Route],
            Date(fields, JournalFieldNames.StartDate)!.Value, null,
            Guid(fields, JournalFieldNames.DiagnosisId), userId, MedicationStatus.Active, null, null,
            TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Allergy> Allergy() =>
        new(JournalEntityNames.Allergy, "Allergier", Icons.Material.Filled.Warning,
        [
            new("Substans", item => item.Substance),
            new("Reaktion", item => item.Reaction),
            new("Grad", item => item.Severity),
            new("Datum", item => Date(item.NotedDate))
        ],
        [
            new(JournalFieldNames.Substance, "Substans", item => item?.Substance),
            new(JournalFieldNames.Reaction, "Reaktion", item => item?.Reaction),
            new(JournalFieldNames.Severity, "Grad", item => item?.Severity),
            new(JournalFieldNames.NotedDate, "Datum", item => Date(item?.NotedDate))
        ],
        (patientId, _, fields, userId) => Domain.Journal.Allergy.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.Substance], null,
            fields[JournalFieldNames.Reaction], Optional(fields, JournalFieldNames.Severity),
            AllergyStatus.Active, Date(fields, JournalFieldNames.NotedDate)!.Value,
            TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Visit> Visit() =>
        new(JournalEntityNames.Visit, "Besök", Icons.Material.Filled.Event,
        [
            new("Typ", item => item.Type),
            new("Orsak", item => item.Reason),
            new("Datum", item => item.Start.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new("Status", item => item.Status.ToString())
        ],
        [
            new(JournalFieldNames.Type, "Typ", item => item?.Type),
            new(JournalFieldNames.Reason, "Orsak", item => item?.Reason),
            new(JournalFieldNames.Start, "Datum", item => item?.Start.ToString("yyyy-MM-dd")),
            new(JournalFieldNames.UserId, "Behandlare-ID", item => item?.PractitionerId)
        ],
        (patientId, clinicId, fields, userId) => Domain.Journal.Visit.Create(
            System.Guid.NewGuid(), patientId, clinicId, fields[JournalFieldNames.Type],
            fields[JournalFieldNames.Reason], null, fields[JournalFieldNames.UserId],
            Utc(fields, JournalFieldNames.Start), null, VisitStatus.Completed,
            TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Measurement> Measurement() =>
        new(JournalEntityNames.Measurement, "Mätvärden", Icons.Material.Filled.MonitorHeart,
        [
            new("Typ", item => item.TypeDisplayText),
            new("Värde", item => $"{item.Value} {item.Unit}"),
            new("Datum", item => item.MeasuredAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
        ],
        [
            new(JournalFieldNames.Type, "Typkod/visning", item => item?.TypeDisplayText),
            new(JournalFieldNames.Value, "Värde", item => item?.Value),
            new(JournalFieldNames.Unit, "Enhet", item => item?.Unit),
            new(JournalFieldNames.MeasuredAt, "Mätt datum", item => item?.MeasuredAt.ToString("yyyy-MM-dd"))
        ],
        (patientId, _, fields, userId) => Domain.Journal.Measurement.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.Type],
            fields[JournalFieldNames.Value], fields[JournalFieldNames.Unit], null, null,
            Utc(fields, JournalFieldNames.MeasuredAt), TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<JournalEntry> Dictation() =>
        new(JournalEntityNames.Dictation, "Diktat", Icons.Material.Filled.RecordVoiceOver,
        [
            new("Text", item => item.EditedText),
            new("Datum", item => item.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new("Status", item => item.IsSigned ? "Signerad" : "Utkast")
        ],
        [
            new(JournalFieldNames.RawText, "Råtext", item => item?.RawText),
            new(JournalFieldNames.EditedText, "Redigerad text", item => item?.EditedText),
            new(JournalFieldNames.Language, "Språk", item => item?.Language ?? "sv"),
            new(JournalFieldNames.Model, "Modell", item => item?.Model ?? "manual"),
            new(JournalFieldNames.ModelVersion, "Modellversion", item => item?.ModelVersion ?? "n/a")
        ],
        (patientId, _, fields, userId) => JournalEntry.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.RawText],
            fields[JournalFieldNames.EditedText], fields[JournalFieldNames.Language],
            fields[JournalFieldNames.Model], fields[JournalFieldNames.ModelVersion],
            TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Vaccination> Vaccination() =>
        new(JournalEntityNames.Vaccination, "Vaccinationer", Icons.Material.Filled.Vaccines,
        [
            new("Vaccin", item => item.Vaccine),
            new("Dos", item => item.Dose),
            new("Datum", item => item.AdministeredAt.ToString("yyyy-MM-dd"))
        ],
        [
            new(JournalFieldNames.Vaccine, "Vaccin", item => item?.Vaccine),
            new(JournalFieldNames.Code, "Kod", item => item?.Code, null, false),
            new(JournalFieldNames.Dose, "Dos", item => item?.Dose, null, false),
            new(JournalFieldNames.AdministeredBy, "Administrerad av", item => item?.AdministeredBy),
            new(JournalFieldNames.AdministeredAt, "Datum", item => item?.AdministeredAt.ToString("yyyy-MM-dd"))
        ],
        (patientId, _, fields, userId) => Domain.Journal.Vaccination.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.Vaccine],
            Optional(fields, JournalFieldNames.Code), Optional(fields, JournalFieldNames.Dose),
            fields[JournalFieldNames.AdministeredBy], Utc(fields, JournalFieldNames.AdministeredAt),
            TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Procedure> Procedure() =>
        new(JournalEntityNames.Procedure, "Åtgärder", Icons.Material.Filled.Healing,
        [
            new("Kod", item => item.Code),
            new("Beskrivning", item => item.Description),
            new("Datum", item => item.PerformedAt.ToString("yyyy-MM-dd"))
        ],
        [
            new(JournalFieldNames.Code, "KVÅ-kod", item => item?.Code),
            new(JournalFieldNames.Description, "Beskrivning", item => item?.Description),
            new(JournalFieldNames.PerformedBy, "Utförd av", item => item?.PerformedBy),
            new(JournalFieldNames.PerformedAt, "Datum", item => item?.PerformedAt.ToString("yyyy-MM-dd"))
        ],
        (patientId, _, fields, userId) => Domain.Journal.Procedure.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.Code],
            fields[JournalFieldNames.Description], fields[JournalFieldNames.PerformedBy],
            Utc(fields, JournalFieldNames.PerformedAt), TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Referral> Referral() =>
        new(JournalEntityNames.Referral, "Remisser", Icons.Material.Filled.ForwardToInbox,
        [
            new("Mottagare", item => item.Recipient),
            new("Orsak", item => item.Reason),
            new("Status", item => item.Status.ToString())
        ],
        [
            new(JournalFieldNames.Recipient, "Mottagare", item => item?.Recipient),
            new(JournalFieldNames.Reason, "Orsak", item => item?.Reason),
            new(JournalFieldNames.Status, "Status", item => item?.Status.ToString() ?? nameof(ReferralStatus.Draft)),
            new(JournalFieldNames.IssuedAt, "Utfärdad", item => item?.IssuedAt.ToString("yyyy-MM-dd"))
        ],
        (patientId, _, fields, userId) => Domain.Journal.Referral.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.Recipient],
            fields[JournalFieldNames.Reason], Enum.Parse<ReferralStatus>(fields[JournalFieldNames.Status]),
            Utc(fields, JournalFieldNames.IssuedAt), TimeProvider.System.GetUtcNow(), userId).Value);

    private static EntityDescriptor<Document> Document() =>
        new(JournalEntityNames.Document, "Dokument", Icons.Material.Filled.Description,
        [
            new("Titel", item => item.Title),
            new("Innehållstyp", item => item.ContentType),
            new("Lagringsnyckel", item => item.StorageKey)
        ],
        [
            new(JournalFieldNames.Title, "Titel", item => item?.Title),
            new(JournalFieldNames.ContentType, "Innehållstyp", item => item?.ContentType),
            new(JournalFieldNames.StorageKey, "Lagringsnyckel", item => item?.StorageKey)
        ],
        (patientId, _, fields, userId) => Domain.Journal.Document.Create(
            patientId, Guid(fields, JournalFieldNames.VisitId), fields[JournalFieldNames.Title],
            fields[JournalFieldNames.ContentType], fields[JournalFieldNames.StorageKey],
            TimeProvider.System.GetUtcNow(), userId).Value);

    private static string? Date(DateOnly? value) =>
        value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static DateOnly? Date(IReadOnlyDictionary<string, string> values, string key) =>
        DateOnly.TryParseExact(values.GetValueOrDefault(key), "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var value) ? value : null;
    private static DateTimeOffset Utc(IReadOnlyDictionary<string, string> values, string key) =>
        new(Date(values, key)!.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    private static Guid? Guid(IReadOnlyDictionary<string, string> values, string key) =>
        System.Guid.TryParse(Optional(values, key), out var value) ? value : null;
    private static string? Optional(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
}


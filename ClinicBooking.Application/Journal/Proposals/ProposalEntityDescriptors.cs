using System.Globalization;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace ClinicBooking.Application.Journal.Proposals;

public static class ProposalEntityDescriptors
{
    public static IEnumerable<IProposalEntityDescriptor> Create(IServiceProvider services)
    {
        var mediator = services.GetRequiredService<IMediator>();
        var user = services.GetRequiredService<IJournalUserContext>();
        var clock = services.GetRequiredService<TimeProvider>();
        yield return Diagnosis(mediator, user, clock);
        yield return Medication(mediator, user, clock);
        yield return Allergy(mediator, user, clock);
        yield return Measurement(mediator, user, clock);
        yield return Visit(mediator, user, clock);
        yield return Dictation(mediator, user, clock);
        yield return Vaccination(mediator, user, clock);
        yield return Procedure(mediator, user, clock);
        yield return Referral(mediator, user, clock);
        yield return Document(mediator, user, clock);
    }

    private static ProposalEntityDescriptor<Diagnosis> Diagnosis(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Diagnosis, "Diagnoser", mediator,
        [
            Field<Diagnosis>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Diagnosis>(ProposalFieldNames.Code, "ICD-10-kod", item => item.Icd10Code),
            Field<Diagnosis>(ProposalFieldNames.Description, "Beskrivning", item => item.Description),
            Field<Diagnosis>(ProposalFieldNames.Status, "Status", item => item.Status.ToString()),
            Field<Diagnosis>(ProposalFieldNames.OnsetDate, "Debutdatum", item => Date(item.OnsetDate)),
            Field<Diagnosis>(ProposalFieldNames.EndDate, "Slutdatum", item => Date(item.EndDate)),
            Field<Diagnosis>(ProposalFieldNames.Notes, "Anteckning", item => item.Notes)
        ],
        values => Domain.Journal.Diagnosis.Create(PatientId(values),
            GuidValue(values, ProposalFieldNames.VisitId), Required(values, ProposalFieldNames.Code),
            Required(values, ProposalFieldNames.Description), null,
            Enum.Parse<DiagnosisStatus>(Required(values, ProposalFieldNames.Status)),
            OptionalDate(values, ProposalFieldNames.OnsetDate),
            OptionalDate(values, ProposalFieldNames.EndDate), user.UserId,
            Optional(values, ProposalFieldNames.Notes), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Medication> Medication(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Medication, "Mediciner", mediator,
        [
            Field<Medication>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Medication>(ProposalFieldNames.AtcCode, "ATC", item => item.AtcCode),
            Field<Medication>(ProposalFieldNames.Substance, "Substans", item => item.Substance),
            Field<Medication>(ProposalFieldNames.DrugName, "Läkemedel", item => item.DrugName),
            Field<Medication>(ProposalFieldNames.Strength, "Styrka", item => item.Strength),
            Field<Medication>(ProposalFieldNames.Form, "Form", item => item.Form),
            Field<Medication>(ProposalFieldNames.Dose, "Dos", item => item.Dose),
            Field<Medication>(ProposalFieldNames.Frequency, "Frekvens", item => item.Frequency),
            Field<Medication>(ProposalFieldNames.Route, "Administreringsväg", item => item.Route),
            Field<Medication>(ProposalFieldNames.StartDate, "Startdatum", item => Date(item.StartDate)),
            Field<Medication>(ProposalFieldNames.EndDate, "Slutdatum", item => Date(item.EndDate)),
            Field<Medication>(ProposalFieldNames.DiagnosisId, "Diagnos-ID", item => item.DiagnosisId?.ToString()),
            Field<Medication>(ProposalFieldNames.Status, "Status", item => item.Status.ToString()),
            Field<Medication>(ProposalFieldNames.StopReason, "Avslutsorsak", item => item.StopReason)
        ],
        values => Domain.Journal.Medication.Create(PatientId(values),
            GuidValue(values, ProposalFieldNames.VisitId), Required(values, ProposalFieldNames.AtcCode),
            Required(values, ProposalFieldNames.Substance), Required(values, ProposalFieldNames.DrugName),
            Required(values, ProposalFieldNames.Strength), Required(values, ProposalFieldNames.Form),
            Required(values, ProposalFieldNames.Dose), Required(values, ProposalFieldNames.Frequency),
            Required(values, ProposalFieldNames.Route), RequiredDate(values, ProposalFieldNames.StartDate),
            OptionalDate(values, ProposalFieldNames.EndDate),
            GuidValue(values, ProposalFieldNames.DiagnosisId), user.UserId,
            ParseEnum(values, ProposalFieldNames.Status, MedicationStatus.Active),
            Optional(values, ProposalFieldNames.StopReason), null, clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Allergy> Allergy(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Allergy, "Allergier", mediator,
        [
            Field<Allergy>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Allergy>(ProposalFieldNames.Substance, "Substans", item => item.Substance),
            Field<Allergy>(ProposalFieldNames.Reaction, "Reaktion", item => item.Reaction),
            Field<Allergy>(ProposalFieldNames.Severity, "Grad", item => item.Severity),
            Field<Allergy>(ProposalFieldNames.NotedDate, "Noterat datum", item => Date(item.NotedDate)),
            Field<Allergy>(ProposalFieldNames.Status, "Status", item => item.Status.ToString())
        ],
        values => Domain.Journal.Allergy.Create(PatientId(values), GuidValue(values, ProposalFieldNames.VisitId),
            Required(values, ProposalFieldNames.Substance), null,
            Required(values, ProposalFieldNames.Reaction), Optional(values, ProposalFieldNames.Severity),
            ParseEnum(values, ProposalFieldNames.Status, AllergyStatus.Active),
            RequiredDate(values, ProposalFieldNames.NotedDate), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Measurement> Measurement(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Measurement, "Mätvärden", mediator,
        [
            Field<Measurement>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Measurement>(ProposalFieldNames.Type, "Typ", item => item.TypeDisplayText),
            Field<Measurement>(ProposalFieldNames.Value, "Värde", item => item.Value),
            Field<Measurement>(ProposalFieldNames.Unit, "Enhet", item => item.Unit),
            Field<Measurement>(ProposalFieldNames.MeasuredAt, "Mätt datum", item => DateTime(item.MeasuredAt))
        ],
        values => Domain.Journal.Measurement.Create(PatientId(values),
            GuidValue(values, ProposalFieldNames.VisitId), Required(values, ProposalFieldNames.Type),
            Required(values, ProposalFieldNames.Value), Required(values, ProposalFieldNames.Unit), null, null,
            RequiredDateTime(values, ProposalFieldNames.MeasuredAt), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Visit> Visit(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Visit, "Besök", mediator,
        [
            Field<Visit>(ProposalFieldNames.Type, "Typ", item => item.Type),
            Field<Visit>(ProposalFieldNames.Reason, "Orsak", item => item.Reason),
            Field<Visit>(ProposalFieldNames.Start, "Start", item => DateTime(item.Start)),
            Field<Visit>(ProposalFieldNames.End, "Slut", item => DateTime(item.End)),
            Field<Visit>(ProposalFieldNames.Status, "Status", item => item.Status.ToString()),
            Field<Visit>(ProposalFieldNames.UserId, "Behandlare-ID", item => item.PractitionerId),
            Field<Visit>(ProposalFieldNames.ClinicId, "Klinik-ID", item => item.ClinicId?.ToString())
        ],
        values => Domain.Journal.Visit.Create(Guid.NewGuid(), PatientId(values),
            GuidValue(values, ProposalFieldNames.ClinicId), Required(values, ProposalFieldNames.Type),
            Required(values, ProposalFieldNames.Reason), null, Required(values, ProposalFieldNames.UserId),
            RequiredDateTime(values, ProposalFieldNames.Start),
            OptionalDateTime(values, ProposalFieldNames.End),
            ParseEnum(values, ProposalFieldNames.Status, VisitStatus.Completed),
            clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<JournalEntry> Dictation(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Dictation, "Diktat", mediator,
        [
            Field<JournalEntry>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<JournalEntry>(ProposalFieldNames.RawText, "Källtext", item => item.RawText),
            Field<JournalEntry>(ProposalFieldNames.EditedText, "Redigerad text", item => item.EditedText),
            Field<JournalEntry>(ProposalFieldNames.Language, "Språk", item => item.Language),
            Field<JournalEntry>(ProposalFieldNames.Model, "Modell", item => item.Model),
            Field<JournalEntry>(ProposalFieldNames.ModelVersion, "Modellversion", item => item.ModelVersion)
        ],
        values => JournalEntry.Create(PatientId(values), GuidValue(values, ProposalFieldNames.VisitId),
            Required(values, ProposalFieldNames.RawText), Required(values, ProposalFieldNames.EditedText),
            Required(values, ProposalFieldNames.Language), Required(values, ProposalFieldNames.Model),
            Required(values, ProposalFieldNames.ModelVersion), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Vaccination> Vaccination(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Vaccination, "Vaccinationer", mediator,
        [
            Field<Vaccination>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Vaccination>(ProposalFieldNames.Vaccine, "Vaccin", item => item.Vaccine),
            Field<Vaccination>(ProposalFieldNames.Code, "Kod", item => item.Code),
            Field<Vaccination>(ProposalFieldNames.Dose, "Dos", item => item.Dose),
            Field<Vaccination>(ProposalFieldNames.AdministeredBy, "Administrerad av", item => item.AdministeredBy),
            Field<Vaccination>(ProposalFieldNames.AdministeredAt, "Administrerad", item => DateTime(item.AdministeredAt))
        ],
        values => Domain.Journal.Vaccination.Create(PatientId(values),
            GuidValue(values, ProposalFieldNames.VisitId), Required(values, ProposalFieldNames.Vaccine),
            Optional(values, ProposalFieldNames.Code), Optional(values, ProposalFieldNames.Dose),
            Required(values, ProposalFieldNames.AdministeredBy),
            RequiredDateTime(values, ProposalFieldNames.AdministeredAt), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Procedure> Procedure(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Procedure, "Åtgärder", mediator,
        [
            Field<Procedure>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Procedure>(ProposalFieldNames.Code, "Kod", item => item.Code),
            Field<Procedure>(ProposalFieldNames.Description, "Beskrivning", item => item.Description),
            Field<Procedure>(ProposalFieldNames.PerformedBy, "Utförd av", item => item.PerformedBy),
            Field<Procedure>(ProposalFieldNames.PerformedAt, "Utförd", item => DateTime(item.PerformedAt))
        ],
        values => Domain.Journal.Procedure.Create(PatientId(values),
            GuidValue(values, ProposalFieldNames.VisitId), Required(values, ProposalFieldNames.Code),
            Required(values, ProposalFieldNames.Description),
            Required(values, ProposalFieldNames.PerformedBy),
            RequiredDateTime(values, ProposalFieldNames.PerformedAt), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Referral> Referral(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Referral, "Remisser", mediator,
        [
            Field<Referral>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Referral>(ProposalFieldNames.Recipient, "Mottagare", item => item.Recipient),
            Field<Referral>(ProposalFieldNames.Reason, "Orsak", item => item.Reason),
            Field<Referral>(ProposalFieldNames.Status, "Status", item => item.Status.ToString()),
            Field<Referral>(ProposalFieldNames.IssuedAt, "Utfärdad", item => DateTime(item.IssuedAt))
        ],
        values => Domain.Journal.Referral.Create(PatientId(values),
            GuidValue(values, ProposalFieldNames.VisitId), Required(values, ProposalFieldNames.Recipient),
            Required(values, ProposalFieldNames.Reason),
            ParseEnum(values, ProposalFieldNames.Status, ReferralStatus.Draft),
            RequiredDateTime(values, ProposalFieldNames.IssuedAt), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<Document> Document(
        IMediator mediator, IJournalUserContext user, TimeProvider clock) =>
        Descriptor(JournalEntityNames.Document, "Dokument", mediator,
        [
            Field<Document>(ProposalFieldNames.VisitId, "Besök-ID", item => item.VisitId?.ToString()),
            Field<Document>(ProposalFieldNames.Title, "Titel", item => item.Title),
            Field<Document>(ProposalFieldNames.ContentType, "Innehållstyp", item => item.ContentType),
            Field<Document>(ProposalFieldNames.StorageKey, "Lagringsnyckel", item => item.StorageKey)
        ],
        values => Domain.Journal.Document.Create(PatientId(values),
            GuidValue(values, ProposalFieldNames.VisitId), Required(values, ProposalFieldNames.Title),
            Required(values, ProposalFieldNames.ContentType),
            Required(values, ProposalFieldNames.StorageKey), clock.GetUtcNow(), user.UserId));

    private static ProposalEntityDescriptor<TEntity> Descriptor<TEntity>(
        string key, string displayName, IMediator mediator,
        IReadOnlyList<(ProposalFieldDescriptor, Func<TEntity, string?>)> fields,
        Func<IReadOnlyDictionary<string, string?>, Result<TEntity>> build)
        where TEntity : Entity<Guid> =>
        new(key, displayName, mediator, fields,
            (patientId, values, _, createdAt) =>
            {
                var complete = new Dictionary<string, string?>(values, StringComparer.Ordinal)
                {
                    [ProposalFieldNames.PatientId] = patientId.ToString()
                };
                return build(complete);
            });

    private static (ProposalFieldDescriptor, Func<TEntity, string?>) Field<TEntity>(
        string name, string displayName, Func<TEntity, string?> value) =>
        (new ProposalFieldDescriptor(name, displayName), value);

    private static Guid PatientId(IReadOnlyDictionary<string, string?> values) =>
        Guid.Parse(Required(values, ProposalFieldNames.PatientId));
    private static string Required(IReadOnlyDictionary<string, string?> values, string key) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidDataException($"Proposal field {key} is required.");
    private static string? Optional(IReadOnlyDictionary<string, string?> values, string key) =>
        values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
    private static Guid? GuidValue(IReadOnlyDictionary<string, string?> values, string key) =>
        Guid.TryParse(Optional(values, key), out var value) ? value : null;
    private static DateOnly RequiredDate(IReadOnlyDictionary<string, string?> values, string key) =>
        DateOnly.ParseExact(Required(values, key), "yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static DateOnly? OptionalDate(IReadOnlyDictionary<string, string?> values, string key) =>
        Optional(values, key) is { } value
            ? DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture)
            : null;
    private static DateTimeOffset RequiredDateTime(
        IReadOnlyDictionary<string, string?> values, string key) =>
        DateTimeOffset.Parse(Required(values, key), CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
    private static DateTimeOffset? OptionalDateTime(
        IReadOnlyDictionary<string, string?> values, string key) =>
        Optional(values, key) is { } value
            ? DateTimeOffset.Parse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
            : null;
    private static TEnum ParseEnum<TEnum>(
        IReadOnlyDictionary<string, string?> values, string key, TEnum fallback)
        where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(Optional(values, key), out var parsed) ? parsed : fallback;
    private static string? Date(DateOnly? value) =>
        value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? Date(DateOnly value) =>
        value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? DateTime(DateTimeOffset value) =>
        value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string? DateTime(DateTimeOffset? value) =>
        value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

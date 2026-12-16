using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Timeline;

public sealed class TimelineQueryHandler(
    IRepository<Visit> visits,
    IRepository<Diagnosis> diagnoses,
    IRepository<Medication> medications,
    IRepository<Allergy> allergies,
    IRepository<Measurement> measurements,
    IRepository<JournalEntry> journalEntries)
    : IRequestHandler<TimelineQuery, Result<IReadOnlyList<TimelineItem>>>
{
    public async Task<Result<IReadOnlyList<TimelineItem>>> Handle(
        TimelineQuery request, CancellationToken cancellationToken)
    {
        var selectedTypes = request.Types is null
            ? []
            : request.Types.Where(type => !string.IsNullOrWhiteSpace(type))
                .Select(type => type.Trim().ToLowerInvariant()).ToHashSet();

        var tasks = new[]
        {
            LoadVisits(request, selectedTypes, cancellationToken),
            LoadDiagnoses(request, selectedTypes, cancellationToken),
            LoadMedications(request, selectedTypes, cancellationToken),
            LoadAllergies(request, selectedTypes, cancellationToken),
            LoadMeasurements(request, selectedTypes, cancellationToken),
            LoadJournalEntries(request, selectedTypes, cancellationToken)
        };
        var items = (await Task.WhenAll(tasks)).SelectMany(group => group)
            .Where(item => InRange(item.Date, request.From, request.To))
            .OrderByDescending(item => item.Date)
            .ToArray();
        return Result<IReadOnlyList<TimelineItem>>.Success(items);
    }

    private async Task<IEnumerable<TimelineItem>> LoadVisits(
        TimelineQuery request, HashSet<string> types, CancellationToken cancellationToken)
    {
        if (!Includes(types, "visit", "visits", "besök"))
        {
            return [];
        }

        return (await visits.GetByPatientIdAsync(request.PatientId, cancellationToken))
            .Select(item => new TimelineItem(item.Start, "Visit", item.Type, item.Reason,
                item.PractitionerId, item.Id, item.Status.ToString()));
    }

    private async Task<IEnumerable<TimelineItem>> LoadDiagnoses(
        TimelineQuery request, HashSet<string> types, CancellationToken cancellationToken)
    {
        if (!Includes(types, "diagnosis", "diagnoses", "diagnos"))
        {
            return [];
        }

        return (await diagnoses.GetByPatientIdAsync(request.PatientId, cancellationToken))
            .Select(item => new TimelineItem(AsUtc(item.OnsetDate ?? DateOnly.FromDateTime(item.CreatedAt.Date)),
                "Diagnosis", $"{item.Icd10Code} {item.Description}", item.Notes,
                item.DiagnosedBy, item.VisitId, item.Status.ToString()));
    }

    private async Task<IEnumerable<TimelineItem>> LoadMedications(
        TimelineQuery request, HashSet<string> types, CancellationToken cancellationToken)
    {
        if (!Includes(types, "medication", "medications", "läkemedel"))
        {
            return [];
        }

        return (await medications.GetByPatientIdAsync(request.PatientId, cancellationToken))
            .Select(item => new TimelineItem(AsUtc(item.StartDate), "Medication",
                $"{item.DrugName} {item.Strength}",
                string.Join(" ", new[] { item.Dose, item.Frequency, item.Route, item.StopReason }
                    .Where(value => !string.IsNullOrWhiteSpace(value))),
                item.PrescribedBy, item.VisitId, item.Status.ToString()));
    }

    private async Task<IEnumerable<TimelineItem>> LoadAllergies(
        TimelineQuery request, HashSet<string> types, CancellationToken cancellationToken)
    {
        if (!Includes(types, "allergy", "allergies", "allergi"))
        {
            return [];
        }

        return (await allergies.GetByPatientIdAsync(request.PatientId, cancellationToken))
            .Select(item => new TimelineItem(AsUtc(item.NotedDate), "Allergy", item.Substance,
                $"{item.Reaction}; {item.Severity}", item.CreatedBy, item.VisitId, item.Status.ToString()));
    }

    private async Task<IEnumerable<TimelineItem>> LoadMeasurements(
        TimelineQuery request, HashSet<string> types, CancellationToken cancellationToken)
    {
        if (!Includes(types, "measurement", "measurements", "mätvärde"))
        {
            return [];
        }

        return (await measurements.GetByPatientIdAsync(request.PatientId, cancellationToken))
            .Select(item => new TimelineItem(item.MeasuredAt, "Measurement", item.TypeDisplayText,
                $"{item.Value} {item.Unit}", item.CreatedBy, item.VisitId, "Recorded"));
    }

    private async Task<IEnumerable<TimelineItem>> LoadJournalEntries(
        TimelineQuery request, HashSet<string> types, CancellationToken cancellationToken)
    {
        if (!Includes(types, "dictation", "dictations", "diktat", "journalentry"))
        {
            return [];
        }

        return (await journalEntries.GetByPatientIdAsync(request.PatientId, cancellationToken))
            .Select(item => new TimelineItem(item.CreatedAt, "Dictation", "Diktat",
                item.EditedText, item.SignedBy ?? item.CreatedBy, item.VisitId,
                item.IsSigned ? "Signed" : "Draft"));
    }

    private static bool Includes(HashSet<string> selected, params string[] names) =>
        selected.Count == 0 || names.Any(selected.Contains);

    private static DateTimeOffset AsUtc(DateOnly date) =>
        new(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

    private static bool InRange(DateTimeOffset date, DateOnly? from, DateOnly? to)
    {
        var value = DateOnly.FromDateTime(date.UtcDateTime);
        return (!from.HasValue || value >= from.Value) && (!to.HasValue || value <= to.Value);
    }
}


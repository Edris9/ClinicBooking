using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Records;

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record CreateJournalEntityCommand<TEntity>(TEntity Entity)
    : IJournalCommand<TEntity>, IPatientAccessRequest
    where TEntity : Entity<Guid>
{
    public JournalDatabase Database => typeof(TEntity) == typeof(JournalPatient)
        ? JournalDatabase.Patient
        : JournalDatabase.Clinic;

    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        RecordRequestHelpers.GetPatientId(Entity) is { } patientId ? [patientId] : [];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record UpdateJournalEntityCommand<TEntity>(Guid OriginalId, TEntity Replacement)
    : IJournalCommand<TEntity>, IPatientAccessRequest
    where TEntity : Entity<Guid>
{
    public JournalDatabase Database => JournalDatabase.Clinic;
    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        RecordRequestHelpers.GetPatientId(Replacement) is { } patientId ? [patientId] : [];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record SoftDeleteJournalEntityCommand<TEntity>(Guid Id)
    : IJournalCommand<TEntity>, IPatientAccessRequest
    where TEntity : Entity<Guid>
{
    public JournalDatabase Database => typeof(TEntity) == typeof(JournalPatient)
        ? JournalDatabase.Patient
        : JournalDatabase.Clinic;

    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        RecordRequestHelpers.GetPatientId(response) is { } patientId ? [patientId] : [];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record GetJournalEntityByIdQuery<TEntity>(Guid Id)
    : IJournalRequest<TEntity>, IPatientAccessRequest
    where TEntity : Entity<Guid>
{
    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        RecordRequestHelpers.GetPatientId(response) is { } patientId ? [patientId] : [];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record ListJournalEntitiesQuery<TEntity>(
    Guid? PatientId = null, bool IncludeHistory = false, int Page = 1, int PageSize = 20)
    : IJournalRequest<PagedResult<TEntity>>, IPatientAccessRequest
    where TEntity : Entity<Guid>
{
    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        response is PagedResult<TEntity> page
            ? page.Items.Select(RecordRequestHelpers.GetPatientId)
                .Where(id => id.HasValue).Select(id => id!.Value).Distinct().ToArray()
            : PatientId.HasValue ? [PatientId.Value] : [];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record AddJournalAddendumCommand(Guid JournalEntryId, string Text)
    : IJournalCommand<JournalAddendum>, IPatientAccessRequest
{
    public JournalDatabase Database => JournalDatabase.Clinic;
    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        response is JournalAddendum addendum ? [addendum.PatientId] : [];
}

internal static class PatientIdProjection
{
    public static Guid? GetPatientId(object? value) => value switch
    {
        JournalPatient patient => patient.Id,
        ClinicalRecord record => record.PatientId,
        _ => null
    };
}

public static class RecordRequestHelpers
{
    public static Guid? GetPatientId(object? value) => PatientIdProjection.GetPatientId(value);
}


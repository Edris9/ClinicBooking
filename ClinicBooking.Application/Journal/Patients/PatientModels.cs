using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Patients;

public sealed record JournalPatientSummary(
    Guid Id,
    string FirstName,
    string LastName,
    string MaskedIdentifier,
    bool IsActive,
    Guid ClinicId,
    int? BookingPatientId = null,
    int ResponsiblePhysician = 0,
    string? ResponsiblePhysicianName = null);

public sealed record JournalPatientDetails(
    Guid Id,
    string FirstName,
    string LastName,
    string MaskedIdentifier,
    DateOnly BirthDate,
    bool IsActive,
    bool IsTestIdentity,
    Guid ClinicId,
    int? BookingPatientId = null,
    int ResponsiblePhysician = 0,
    string? ResponsiblePhysicianName = null);

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record ListJournalPatientsQuery(
    string? Search = null,
    int Page = 1,
    int PageSize = 20,
    bool IncludeInactive = false)
    : IJournalRequest<PagedResult<JournalPatientSummary>>, IPatientAccessRequest
{
    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        response is PagedResult<JournalPatientSummary> page
            ? page.Items.Select(item => item.Id).ToArray()
            : [];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record GetJournalPatientByIdQuery(Guid PatientId)
    : IJournalRequest<JournalPatientDetails>, IPatientAccessRequest
{
    public IReadOnlyList<Guid> GetPatientIds(object? response) => [PatientId];
}

public static class PatientPresentation
{
    public static string Mask(PatientIdentifier identifier) =>
        $"{identifier.Value[..8]}-XXXX";
}

public sealed class JournalPatientMappingProfile : AutoMapper.Profile
{
    public JournalPatientMappingProfile()
    {
        CreateMap<JournalPatient, JournalPatientSummary>()
            .ConstructUsing(source => new JournalPatientSummary(
                source.Id, source.FirstName, source.LastName,
                PatientPresentation.Mask(source.Identifier), source.IsActive, source.ClinicId,
                source.BookingPatientId, 0, null));
        CreateMap<JournalPatient, JournalPatientDetails>()
            .ConstructUsing(source => new JournalPatientDetails(
                source.Id, source.FirstName, source.LastName,
                PatientPresentation.Mask(source.Identifier), source.BirthDate,
                source.IsActive, source.IsTestIdentity, source.ClinicId,
                source.BookingPatientId, 0, null));
    }
}


using AutoMapper;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.SharedKernel;
using MediatR;
using ClinicBooking.Application.Patients;

namespace ClinicBooking.Application.Journal.Patients;

public sealed class ListJournalPatientsHandler(
    IJournalPatientStore store,
    IBookingPatientLookup bookingPatientLookup,
    IMapper mapper)
    : IRequestHandler<ListJournalPatientsQuery, Result<PagedResult<JournalPatientSummary>>>
{
    public async Task<Result<PagedResult<JournalPatientSummary>>> Handle(
        ListJournalPatientsQuery request, CancellationToken cancellationToken)
    {
        var page = await store.SearchAsync(request.Search?.Trim(), request.IncludeInactive,
            request.Page, request.PageSize, cancellationToken);
        var items = new List<JournalPatientSummary>(page.Items.Count);
        foreach (var journalPatient in page.Items)
        {
            var summary = mapper.Map<JournalPatientSummary>(journalPatient);
            var doctor = journalPatient.BookingPatientId.HasValue
                ? await bookingPatientLookup.GetDoctorAsync(
                    journalPatient.BookingPatientId.Value,
                    cancellationToken)
                : null;
            items.Add(summary with
            {
                ResponsiblePhysician = doctor?.DoctorId ?? 0,
                ResponsiblePhysicianName = doctor?.DoctorName
            });
        }
        var result = new PagedResult<JournalPatientSummary>(
            items,
            page.Page, page.PageSize, page.TotalCount);
        return Result<PagedResult<JournalPatientSummary>>.Success(result);
    }
}

public sealed class GetJournalPatientByIdHandler(
    IJournalPatientStore store,
    IBookingPatientLookup bookingPatientLookup,
    IMapper mapper)
    : IRequestHandler<GetJournalPatientByIdQuery, Result<JournalPatientDetails>>
{
    public async Task<Result<JournalPatientDetails>> Handle(
        GetJournalPatientByIdQuery request, CancellationToken cancellationToken)
    {
        var patient = await store.GetByIdAsync(request.PatientId, cancellationToken);
        if (patient is null)
            return Result<JournalPatientDetails>.Failure(JournalErrors.NotFound("Patient"));

        var details = mapper.Map<JournalPatientDetails>(patient);
        var doctor = patient.BookingPatientId.HasValue
            ? await bookingPatientLookup.GetDoctorAsync(
                patient.BookingPatientId.Value,
                cancellationToken)
            : null;

        return Result<JournalPatientDetails>.Success(details with
        {
            ResponsiblePhysician = doctor?.DoctorId ?? 0,
            ResponsiblePhysicianName = doctor?.DoctorName
        });
    }
}


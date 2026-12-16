using AutoMapper;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Patients;

public sealed class ListJournalPatientsHandler(
    IJournalPatientStore store,
    IMapper mapper)
    : IRequestHandler<ListJournalPatientsQuery, Result<PagedResult<JournalPatientSummary>>>
{
    public async Task<Result<PagedResult<JournalPatientSummary>>> Handle(
        ListJournalPatientsQuery request, CancellationToken cancellationToken)
    {
        var page = await store.SearchAsync(request.Search?.Trim(), request.IncludeInactive,
            request.Page, request.PageSize, cancellationToken);
        var result = new PagedResult<JournalPatientSummary>(
            mapper.Map<IReadOnlyList<JournalPatientSummary>>(page.Items),
            page.Page, page.PageSize, page.TotalCount);
        return Result<PagedResult<JournalPatientSummary>>.Success(result);
    }
}

public sealed class GetJournalPatientByIdHandler(
    IJournalPatientStore store,
    IMapper mapper)
    : IRequestHandler<GetJournalPatientByIdQuery, Result<JournalPatientDetails>>
{
    public async Task<Result<JournalPatientDetails>> Handle(
        GetJournalPatientByIdQuery request, CancellationToken cancellationToken)
    {
        var patient = await store.GetByIdAsync(request.PatientId, cancellationToken);
        return patient is null
            ? Result<JournalPatientDetails>.Failure(JournalErrors.NotFound("Patient"))
            : Result<JournalPatientDetails>.Success(mapper.Map<JournalPatientDetails>(patient));
    }
}


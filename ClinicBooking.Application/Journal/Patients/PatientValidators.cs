using FluentValidation;

namespace ClinicBooking.Application.Journal.Patients;

public sealed class ListJournalPatientsQueryValidator : AbstractValidator<ListJournalPatientsQuery>
{
    public ListJournalPatientsQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class GetJournalPatientByIdQueryValidator : AbstractValidator<GetJournalPatientByIdQuery>
{
    public GetJournalPatientByIdQueryValidator()
    {
        RuleFor(query => query.PatientId).NotEmpty();
    }
}


using FluentValidation;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Timeline;

public sealed record TimelineItem(
    DateTimeOffset Date,
    string Type,
    string Title,
    string? Details,
    string UserId,
    Guid? VisitId,
    string Status);

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record TimelineQuery(
    Guid PatientId,
    IReadOnlyList<string>? Types = null,
    DateOnly? From = null,
    DateOnly? To = null)
    : IJournalRequest<IReadOnlyList<TimelineItem>>, IPatientAccessRequest
{
    public IReadOnlyList<Guid> GetPatientIds(object? response) => [PatientId];
}

public sealed class TimelineQueryValidator : FluentValidation.AbstractValidator<TimelineQuery>
{
    public TimelineQueryValidator()
    {
        RuleFor(query => query.PatientId).NotEmpty();
        RuleFor(query => query)
            .Must(query => !query.From.HasValue || !query.To.HasValue || query.From <= query.To)
            .WithMessage("From måste vara tidigare än eller lika med To.");
    }
}


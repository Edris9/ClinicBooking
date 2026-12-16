using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Proposals;

public static class ProposalFieldNames
{
    public const string PatientId = "PatientId";
    public const string ClinicId = "ClinicId";
    public const string Type = "Type";
    public const string Reason = "Reason";
    public const string UserId = "UserId";
    public const string Start = "Start";
    public const string End = "End";
    public const string Code = "Code";
    public const string Description = "Description";
    public const string Status = "Status";
    public const string OnsetDate = "OnsetDate";
    public const string EndDate = "EndDate";
    public const string VisitId = "VisitId";
    public const string Notes = "Notes";
    public const string Substance = "Substance";
    public const string Reaction = "Reaction";
    public const string Severity = "Severity";
    public const string NotedDate = "NotedDate";
    public const string AtcCode = "AtcCode";
    public const string DrugName = "DrugName";
    public const string Strength = "Strength";
    public const string Form = "Form";
    public const string Frequency = "Frequency";
    public const string Route = "Route";
    public const string StartDate = "StartDate";
    public const string DiagnosisId = "DiagnosisId";
    public const string StopReason = "StopReason";
    public const string RawText = "RawText";
    public const string EditedText = "EditedText";
    public const string Language = "Language";
    public const string Model = "Model";
    public const string ModelVersion = "ModelVersion";
    public const string Value = "Value";
    public const string Unit = "Unit";
    public const string MeasuredAt = "MeasuredAt";
    public const string Vaccine = "Vaccine";
    public const string Dose = "Dose";
    public const string AdministeredBy = "AdministeredBy";
    public const string AdministeredAt = "AdministeredAt";
    public const string PerformedBy = "PerformedBy";
    public const string PerformedAt = "PerformedAt";
    public const string Recipient = "Recipient";
    public const string IssuedAt = "IssuedAt";
    public const string Title = "Title";
    public const string ContentType = "ContentType";
    public const string StorageKey = "StorageKey";
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record SubmitChangeProposalCommand(
    Guid PatientId,
    ChangeProposalSource Source,
    IReadOnlyList<ProposedChange> Items,
    bool IsTestData = false)
    : IJournalCommand<ChangeProposal>, IPatientAccessRequest
{
    public JournalDatabase Database => JournalDatabase.Clinic;
    public IReadOnlyList<Guid> GetPatientIds(object? response) => [PatientId];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record CreateChangeProposalCommand(
    Guid PatientId,
    ChangeProposalSource Source,
    IReadOnlyList<ProposedChange> Items,
    bool IsTestData = false)
    : IJournalCommand<ChangeProposal>, IPatientAccessRequest
{
    public JournalDatabase Database => JournalDatabase.Clinic;
    public IReadOnlyList<Guid> GetPatientIds(object? response) => [PatientId];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record AcceptChangeProposalCommand(
    Guid ProposalId,
    IReadOnlyList<ProposalFieldDecision>? Decisions = null)
    : IJournalCommand<ChangeProposal>, IPatientAccessRequest
{
    public JournalDatabase Database => JournalDatabase.Clinic;
    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        response is ChangeProposal proposal ? [proposal.PatientId] : [];
}

[RequiresRole(JournalRoles.Practitioner, JournalRoles.Admin)]
public sealed record RejectChangeProposalCommand(Guid ProposalId)
    : IJournalCommand<ChangeProposal>, IPatientAccessRequest
{
    public JournalDatabase Database => JournalDatabase.Clinic;
    public IReadOnlyList<Guid> GetPatientIds(object? response) =>
        response is ChangeProposal proposal ? [proposal.PatientId] : [];
}

public interface IProposalSource
{
    Task<Result<ChangeProposal>> SubmitAsync(
        SubmitChangeProposalCommand command, CancellationToken cancellationToken);
}

public sealed class MediatorProposalSource(IMediator mediator) : IProposalSource
{
    public Task<Result<ChangeProposal>> SubmitAsync(
        SubmitChangeProposalCommand command, CancellationToken cancellationToken) =>
        mediator.Send(command, cancellationToken);
}


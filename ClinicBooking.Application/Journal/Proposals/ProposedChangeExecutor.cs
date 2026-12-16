using System.Globalization;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Proposals;

public sealed class ProposedChangeExecutor(
    IMediator mediator,
    IJournalUserContext user,
    TimeProvider clock,
    IPlaceholderResolver placeholders)
    : IProposedChangeExecutor
{
    public async Task<Result> ExecuteAsync(ChangeProposal proposal, ProposedChange change,
        CancellationToken cancellationToken)
    {
        try
        {
            if (change.Operation == ProposedChangeOperation.Deactivate)
            {
                return await DeactivateAsync(change, cancellationToken);
            }

            return change.TargetEntity switch
            {
                JournalEntityNames.Medication => await ExecuteMedicationAsync(proposal, change, cancellationToken),
                JournalEntityNames.Diagnosis => await ExecuteDiagnosisAsync(proposal, change, cancellationToken),
                JournalEntityNames.Allergy => await ExecuteAllergyAsync(proposal, change, cancellationToken),
                JournalEntityNames.Dictation => await ExecuteDictationAsync(proposal, change, cancellationToken),
                _ => Result.Failure(new Error("ChangeProposal.Unsupported",
                    $"Entitetstypen {change.TargetEntity} stöds inte av granskningsflödet."))
            };
        }
        catch (Exception exception) when (exception is InvalidDataException or FormatException or
                                          KeyNotFoundException or ArgumentException)
        {
            return Result.Failure(new Error("ChangeProposal.InvalidFields", exception.Message));
        }
    }

    private Task<Result> DeactivateAsync(ProposedChange change, CancellationToken cancellationToken) =>
        change.TargetEntity switch
        {
            JournalEntityNames.Medication => Unwrap(mediator.Send(
                new SoftDeleteJournalEntityCommand<Medication>(change.TargetId!.Value), cancellationToken)),
            JournalEntityNames.Diagnosis => Unwrap(mediator.Send(
                new SoftDeleteJournalEntityCommand<Diagnosis>(change.TargetId!.Value), cancellationToken)),
            JournalEntityNames.Allergy => Unwrap(mediator.Send(
                new SoftDeleteJournalEntityCommand<Allergy>(change.TargetId!.Value), cancellationToken)),
            JournalEntityNames.Dictation => Unwrap(mediator.Send(
                new SoftDeleteJournalEntityCommand<JournalEntry>(change.TargetId!.Value), cancellationToken)),
            _ => Task.FromResult(Result.Failure(new Error("ChangeProposal.Unsupported",
                "Inaktivering stöds inte för entitetstypen.")))
        };

    private async Task<Result> ExecuteMedicationAsync(ChangeProposal proposal, ProposedChange change,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var entity = Medication.Create(proposal.PatientId, GuidValue(change, ProposalFieldNames.VisitId),
            Required(change, ProposalFieldNames.AtcCode), Required(change, ProposalFieldNames.Substance),
            Required(change, ProposalFieldNames.DrugName), Required(change, ProposalFieldNames.Strength),
            Required(change, ProposalFieldNames.Form), Required(change, ProposalFieldNames.Dose),
            Required(change, ProposalFieldNames.Frequency), Required(change, ProposalFieldNames.Route),
            DateValue(change, ProposalFieldNames.StartDate), OptionalDate(change, ProposalFieldNames.EndDate),
            GuidValue(change, ProposalFieldNames.DiagnosisId), user.UserId,
            MedicationStatus.Active, Optional(change, ProposalFieldNames.StopReason), null, now, user.UserId);
        return await ApplyAsync(change, entity, proposal, cancellationToken);
    }

    private async Task<Result> ExecuteDiagnosisAsync(ChangeProposal proposal, ProposedChange change,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var entity = Diagnosis.Create(proposal.PatientId, GuidValue(change, ProposalFieldNames.VisitId),
            Required(change, ProposalFieldNames.Code), Required(change, ProposalFieldNames.Description), null,
            Enum.Parse<DiagnosisStatus>(Required(change, ProposalFieldNames.Status)),
            OptionalDate(change, ProposalFieldNames.OnsetDate), OptionalDate(change, ProposalFieldNames.EndDate),
            user.UserId, Optional(change, ProposalFieldNames.Notes), now, user.UserId);
        return await ApplyAsync(change, entity, proposal, cancellationToken);
    }

    private async Task<Result> ExecuteAllergyAsync(ChangeProposal proposal, ProposedChange change,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var entity = Allergy.Create(proposal.PatientId, GuidValue(change, ProposalFieldNames.VisitId),
            Required(change, ProposalFieldNames.Substance), null,
            Required(change, ProposalFieldNames.Reaction), Optional(change, ProposalFieldNames.Severity),
            AllergyStatus.Active, DateValue(change, ProposalFieldNames.NotedDate), now, user.UserId);
        return await ApplyAsync(change, entity, proposal, cancellationToken);
    }

    private async Task<Result> ExecuteDictationAsync(ChangeProposal proposal, ProposedChange change,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var editedText = await placeholders.ResolveAsync(proposal.PatientId,
            Required(change, ProposalFieldNames.EditedText), cancellationToken);
        var entity = JournalEntry.Create(proposal.PatientId, GuidValue(change, ProposalFieldNames.VisitId),
            Required(change, ProposalFieldNames.RawText), editedText,
            Required(change, ProposalFieldNames.Language), Required(change, ProposalFieldNames.Model),
            Required(change, ProposalFieldNames.ModelVersion), now, user.UserId);
        return await ApplyAsync(change, entity, proposal, cancellationToken);
    }

    private async Task<Result> ApplyAsync<TEntity>(ProposedChange change, Result<TEntity> created,
        ChangeProposal proposal, CancellationToken cancellationToken)
        where TEntity : Entity<Guid>
    {
        if (created.IsFailure)
        {
            return Result.Failure(created.Error!);
        }

        if (change.Operation is ProposedChangeOperation.Replace or ProposedChangeOperation.Update)
        {
            return await ReplaceAsync(change, created.Value!, cancellationToken);
        }

        return await Unwrap(mediator.Send(new CreateJournalEntityCommand<TEntity>(created.Value!),
            cancellationToken));
    }

    private async Task<Result> ReplaceAsync<TEntity>(ProposedChange change, TEntity replacement,
        CancellationToken cancellationToken)
        where TEntity : Entity<Guid>
    {
        if (replacement is ClinicalRecord)
        {
            return await Unwrap(mediator.Send(
                new UpdateJournalEntityCommand<TEntity>(change.TargetId!.Value, replacement),
                cancellationToken));
        }

        return Result.Failure(new Error("ChangeProposal.InvalidReplacement",
            "Den föreslagna ersättningen stöds inte."));
    }

    private static string Required(ProposedChange change, string key) =>
        change.Fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidDataException($"Proposal field {key} is required.");

    private static string? Optional(ProposedChange change, string key) =>
        change.Fields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    private static Guid? GuidValue(ProposedChange change, string key) =>
        Guid.TryParse(Optional(change, key), out var value) ? value : null;

    private static DateOnly DateValue(ProposedChange change, string key) =>
        DateOnly.ParseExact(Required(change, key), "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static DateOnly? OptionalDate(ProposedChange change, string key) =>
        Optional(change, key) is { } value
            ? DateOnly.ParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture)
            : null;

    private static async Task<Result> Unwrap<T>(Task<Result<T>> task)
    {
        var result = await task;
        return result.IsSuccess ? Result.Success() : Result.Failure(result.Error!);
    }
}


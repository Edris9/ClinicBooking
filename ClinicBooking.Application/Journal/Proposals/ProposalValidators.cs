using ClinicBooking.Domain.Journal;
using FluentValidation;

namespace ClinicBooking.Application.Journal.Proposals;

public sealed class CreateChangeProposalCommandValidator
    : AbstractValidator<CreateChangeProposalCommand>
{
    public CreateChangeProposalCommandValidator()
    {
        RuleFor(command => command.PatientId).NotEmpty();
        RuleFor(command => command.Items).NotEmpty();
    }
}

public sealed class SubmitChangeProposalCommandValidator
    : AbstractValidator<SubmitChangeProposalCommand>
{
    public SubmitChangeProposalCommandValidator()
    {
        RuleFor(command => command.PatientId).NotEmpty();
        RuleFor(command => command.Source)
            .Must(source => source is ChangeProposalSource.Ai
                or ChangeProposalSource.Fake or ChangeProposalSource.Import);
        RuleFor(command => command.Items)
            .NotEmpty()
            .Must(items => items.All(item => item.Id != Guid.Empty &&
                !string.IsNullOrWhiteSpace(item.TargetEntity) &&
                item.Fields.Count != 0));
        RuleForEach(command => command.Items).ChildRules(item =>
        {
            item.RuleFor(change => change.TargetEntity).NotEmpty().MaximumLength(100);
            item.RuleFor(change => change.Confidence)
                .InclusiveBetween(0m, 1m).When(change => change.Confidence.HasValue);
            item.RuleFor(change => change.SourceText).MaximumLength(16000);
        });
    }
}

public sealed class AcceptChangeProposalCommandValidator
    : AbstractValidator<AcceptChangeProposalCommand>
{
    public AcceptChangeProposalCommandValidator() =>
        RuleFor(command => command.ProposalId).NotEmpty();
}

public sealed class RejectChangeProposalCommandValidator
    : AbstractValidator<RejectChangeProposalCommand>
{
    public RejectChangeProposalCommandValidator() =>
        RuleFor(command => command.ProposalId).NotEmpty();
}


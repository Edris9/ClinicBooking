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


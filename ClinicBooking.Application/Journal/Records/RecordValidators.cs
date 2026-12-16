using FluentValidation;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Records;

public sealed class CreateJournalEntityCommandValidator<TEntity>
    : AbstractValidator<CreateJournalEntityCommand<TEntity>>
    where TEntity : Entity<Guid>
{
    public CreateJournalEntityCommandValidator() => RuleFor(command => command.Entity).NotNull();
}

public sealed class UpdateJournalEntityCommandValidator<TEntity>
    : AbstractValidator<UpdateJournalEntityCommand<TEntity>>
    where TEntity : Entity<Guid>
{
    public UpdateJournalEntityCommandValidator()
    {
        RuleFor(command => command.OriginalId).NotEmpty();
        RuleFor(command => command.Replacement).NotNull();
    }
}

public sealed class SoftDeleteJournalEntityCommandValidator<TEntity>
    : AbstractValidator<SoftDeleteJournalEntityCommand<TEntity>>
    where TEntity : Entity<Guid>
{
    public SoftDeleteJournalEntityCommandValidator() => RuleFor(command => command.Id).NotEmpty();
}

public sealed class GetJournalEntityByIdQueryValidator<TEntity>
    : AbstractValidator<GetJournalEntityByIdQuery<TEntity>>
    where TEntity : Entity<Guid>
{
    public GetJournalEntityByIdQueryValidator() => RuleFor(query => query.Id).NotEmpty();
}

public sealed class ListJournalEntitiesQueryValidator<TEntity>
    : AbstractValidator<ListJournalEntitiesQuery<TEntity>>
    where TEntity : Entity<Guid>
{
    public ListJournalEntitiesQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class AddJournalAddendumCommandValidator
    : AbstractValidator<AddJournalAddendumCommand>
{
    public AddJournalAddendumCommandValidator()
    {
        RuleFor(command => command.JournalEntryId).NotEmpty();
        RuleFor(command => command.Text).NotEmpty();
    }
}


using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Records;

public sealed class CreateJournalEntityHandler<TEntity>(
    IRepository<TEntity> store,
    IJournalUnitOfWork unitOfWork)
    : IRequestHandler<CreateJournalEntityCommand<TEntity>, Result<TEntity>>
    where TEntity : Entity<Guid>
{
    public async Task<Result<TEntity>> Handle(
        CreateJournalEntityCommand<TEntity> request, CancellationToken cancellationToken)
    {
        await store.AddAsync(request.Entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<TEntity>.Success(request.Entity);
    }
}

public sealed class UpdateJournalEntityHandler<TEntity>(
    IRepository<TEntity> store,
    IJournalUnitOfWork unitOfWork)
    : IRequestHandler<UpdateJournalEntityCommand<TEntity>, Result<TEntity>>
    where TEntity : Entity<Guid>
{
    public async Task<Result<TEntity>> Handle(
        UpdateJournalEntityCommand<TEntity> request, CancellationToken cancellationToken)
    {
        var original = await store.GetByIdAsync(request.OriginalId, cancellationToken);
        if (original is null)
        {
            return Result<TEntity>.Failure(JournalErrors.NotFound(typeof(TEntity).Name));
        }

        if (original is not ClinicalRecord originalRecord ||
            request.Replacement is not ClinicalRecord replacementRecord)
        {
            return Result<TEntity>.Failure(new Error("Journal.InvalidReplacement",
                "Entiteten kan inte ersättas som historikrad."));
        }

        if (original is JournalEntry { IsSigned: true })
        {
            return Result<TEntity>.Failure(new Error("JournalEntry.Signed",
                "Signerad anteckning kan endast rättas med tillägg."));
        }

        var result = originalRecord.ReplaceWith(replacementRecord);
        if (result.IsFailure)
        {
            return Result<TEntity>.Failure(result.Error!);
        }

        await store.AddAsync(request.Replacement, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<TEntity>.Success(request.Replacement);
    }
}

public sealed class GetJournalEntityByIdHandler<TEntity>(IRepository<TEntity> store)
    : IRequestHandler<GetJournalEntityByIdQuery<TEntity>, Result<TEntity>>
    where TEntity : Entity<Guid>
{
    public async Task<Result<TEntity>> Handle(
        GetJournalEntityByIdQuery<TEntity> request, CancellationToken cancellationToken)
    {
        var entity = await store.GetByIdAsync(request.Id, cancellationToken);
        return entity is null
            ? Result<TEntity>.Failure(JournalErrors.NotFound(typeof(TEntity).Name))
            : Result<TEntity>.Success(entity);
    }
}

public sealed class ListJournalEntitiesHandler<TEntity>(IRepository<TEntity> store)
    : IRequestHandler<ListJournalEntitiesQuery<TEntity>, Result<PagedResult<TEntity>>>
    where TEntity : Entity<Guid>
{
    public async Task<Result<PagedResult<TEntity>>> Handle(
        ListJournalEntitiesQuery<TEntity> request, CancellationToken cancellationToken) =>
        Result<PagedResult<TEntity>>.Success(
            await store.ListAsync(request.PatientId, request.IncludeHistory,
                request.Page, request.PageSize, cancellationToken));
}

public sealed class SoftDeleteJournalEntityHandler<TEntity>(
    IRepository<TEntity> store,
    IJournalUnitOfWork unitOfWork,
    IJournalUserContext user)
    : IRequestHandler<SoftDeleteJournalEntityCommand<TEntity>, Result<TEntity>>
    where TEntity : Entity<Guid>
{
    public async Task<Result<TEntity>> Handle(
        SoftDeleteJournalEntityCommand<TEntity> request, CancellationToken cancellationToken)
    {
        var entity = await store.GetByIdAsync(request.Id, cancellationToken);
        if (entity is null)
        {
            return Result<TEntity>.Failure(JournalErrors.NotFound(typeof(TEntity).Name));
        }

        var result = store.SoftDelete(entity, user.UserId, DateTimeOffset.UtcNow);
        if (result.IsFailure)
        {
            return Result<TEntity>.Failure(result.Error!);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<TEntity>.Success(entity);
    }
}

public sealed class AddJournalAddendumHandler(
    IRepository<JournalEntry> journalEntries,
    IRepository<JournalAddendum> addenda,
    IJournalUnitOfWork unitOfWork,
    IJournalUserContext user,
    TimeProvider clock)
    : IRequestHandler<AddJournalAddendumCommand, Result<JournalAddendum>>
{
    public async Task<Result<JournalAddendum>> Handle(
        AddJournalAddendumCommand request, CancellationToken cancellationToken)
    {
        var entry = await journalEntries.GetByIdAsync(request.JournalEntryId, cancellationToken);
        if (entry is null)
        {
            return Result<JournalAddendum>.Failure(JournalErrors.NotFound("Diktat"));
        }

        var result = entry.AddCorrection(request.Text, user.UserId, clock.GetUtcNow());
        if (result.IsFailure)
        {
            return Result<JournalAddendum>.Failure(result.Error!);
        }

        await addenda.AddAsync(result.Value!, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return result;
    }
}


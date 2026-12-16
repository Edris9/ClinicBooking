using System.Globalization;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using MediatR;

namespace ClinicBooking.Application.Journal.Proposals;

public sealed record ProposalFieldDescriptor(string Name, string DisplayName);

public interface IProposalEntityDescriptor
{
    string Key { get; }
    string DisplayName { get; }
    Type EntityType { get; }
    IReadOnlyList<ProposalFieldDescriptor> Fields { get; }
    Task<IReadOnlyDictionary<string, string?>?> GetFieldsAsync(
        Guid targetId, CancellationToken cancellationToken);
    Result<Entity<Guid>> Build(
        Guid patientId, IReadOnlyDictionary<string, string?> fields, string userId,
        DateTimeOffset createdAt);
    Task<Result> WriteAsync(
        ChangeProposal proposal, ProposedChange change,
        IReadOnlyDictionary<string, string?> approvedFields,
        CancellationToken cancellationToken);
}

public interface IProposalEntityDescriptorRegistry
{
    IReadOnlyList<IProposalEntityDescriptor> All { get; }
    IProposalEntityDescriptor? Find(string key);
}

public sealed class ProposalEntityDescriptorRegistry(IServiceProvider services)
    : IProposalEntityDescriptorRegistry
{
    public IReadOnlyList<IProposalEntityDescriptor> All { get; } =
        ProposalEntityDescriptors.Create(services).ToArray();

    public IProposalEntityDescriptor? Find(string key) =>
        All.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));
}

public sealed class ProposalEntityDescriptor<TEntity>(
    string key,
    string displayName,
    IMediator mediator,
    IReadOnlyList<(ProposalFieldDescriptor Descriptor, Func<TEntity, string?> Value)> fields,
    Func<Guid, IReadOnlyDictionary<string, string?>, string, DateTimeOffset, Result<TEntity>> build)
    : IProposalEntityDescriptor
    where TEntity : Entity<Guid>
{
    public string Key { get; } = key;
    public string DisplayName { get; } = displayName;
    public Type EntityType => typeof(TEntity);
    public IReadOnlyList<ProposalFieldDescriptor> Fields { get; } =
        fields.Select(field => field.Descriptor).ToArray();

    public async Task<IReadOnlyDictionary<string, string?>?> GetFieldsAsync(
        Guid targetId, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetJournalEntityByIdQuery<TEntity>(targetId),
            cancellationToken);
        return result.IsSuccess
            ? fields.ToDictionary(field => field.Descriptor.Name, field => field.Value(result.Value!))
            : null;
    }

    public Result<Entity<Guid>> Build(
        Guid patientId, IReadOnlyDictionary<string, string?> values, string userId,
        DateTimeOffset createdAt)
    {
        var result = build(patientId, values, userId, createdAt);
        return result.IsSuccess
            ? Result<Entity<Guid>>.Success(result.Value!)
            : Result<Entity<Guid>>.Failure(result.Error!);
    }

    public async Task<Result> WriteAsync(
        ChangeProposal proposal, ProposedChange change,
        IReadOnlyDictionary<string, string?> approvedFields,
        CancellationToken cancellationToken)
    {
        if (change.Operation == ProposedChangeOperation.Deactivate)
        {
            return Unwrap(await mediator.Send(
                new SoftDeleteJournalEntityCommand<TEntity>(change.TargetId!.Value),
                cancellationToken));
        }

        var built = build(proposal.PatientId, approvedFields, proposal.CreatedBy, proposal.CreatedAt);
        if (built.IsFailure)
        {
            return Result.Failure(built.Error!);
        }

        if (change.Operation is ProposedChangeOperation.Update or ProposedChangeOperation.Replace)
        {
            if (typeof(TEntity) == typeof(JournalEntry))
            {
                var current = await mediator.Send(
                    new GetJournalEntityByIdQuery<JournalEntry>(change.TargetId!.Value),
                    cancellationToken);
                if (current.IsFailure)
                {
                    return Result.Failure(current.Error!);
                }

                if (current.Value!.IsSigned)
                {
                    var text = approvedFields.GetValueOrDefault(ProposalFieldNames.EditedText);
                    return Unwrap(await mediator.Send(
                        new AddJournalAddendumCommand(change.TargetId.Value, text ?? current.Value.EditedText),
                        cancellationToken));
                }
            }

            return Unwrap(await mediator.Send(
                new UpdateJournalEntityCommand<TEntity>(change.TargetId!.Value, built.Value!),
                cancellationToken));
        }

        return Unwrap(await mediator.Send(
            new CreateJournalEntityCommand<TEntity>(built.Value!), cancellationToken));
    }

    private static Result Unwrap<T>(Result<T> result) =>
        result.IsSuccess ? Result.Success() : Result.Failure(result.Error!);

    public static string Date(DateOnly? value) =>
        value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    public static string DateTime(DateTimeOffset? value) =>
        value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;
}

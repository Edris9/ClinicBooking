using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Common;

public interface IJournalUserContext
{
    bool IsAuthenticated { get; }
    string UserId { get; }
    IReadOnlySet<string> Roles { get; }
}

public interface IRepository<TEntity> where TEntity : class
{
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<TEntity>> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken);
    Task<PagedResult<TEntity>> ListAsync(
        Guid? patientId, bool includeHistory, int page, int pageSize,
        CancellationToken cancellationToken);
    Task AddAsync(TEntity entity, CancellationToken cancellationToken);
    Result SoftDelete(TEntity entity, string userId, DateTimeOffset deletedAt);
}

public interface IJournalPatientStore
{
    Task<JournalPatient?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<JournalPatient>> SearchAsync(
        string? search, bool includeInactive, int page, int pageSize,
        CancellationToken cancellationToken);
}

public interface IJournalUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
    Task<T> InTransactionAsync<T>(
        JournalDatabase database, Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken);
}

public interface IPatientAccessAuditWriter
{
    Task WriteAsync(Guid patientId, string requestName, AuditOutcome outcome,
        CancellationToken cancellationToken);
}


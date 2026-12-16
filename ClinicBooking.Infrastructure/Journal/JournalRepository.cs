using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Infrastructure.Journal;

/// <summary>Uses the supplied journal context without touching booking repositories.</summary>
public sealed class Repository<TEntity>(DbContext context)
    where TEntity : Entity<Guid>
{
    public Task<TEntity?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        context.Set<TEntity>().SingleOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken) =>
        await context.Set<TEntity>().AddAsync(entity, cancellationToken);

    public Result SoftDelete(TEntity entity, string userId, DateTimeOffset deletedAt) => entity switch
    {
        JournalPatient patient => patient.SoftDelete(userId, deletedAt),
        ClinicalRecord record => record.SoftDelete(userId, deletedAt),
        _ => throw new InvalidOperationException("The entity does not support journal soft deletion.")
    };
}

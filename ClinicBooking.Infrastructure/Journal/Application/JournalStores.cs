using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Infrastructure.Journal.Application;

public sealed class JournalRepository<TEntity>(
    PatientDbContext patientDb,
    ClinicDbContext clinicDb)
    : IRepository<TEntity>
    where TEntity : class
{
    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        GetContext().Set<TEntity>().SingleOrDefaultAsync(
            entity => EF.Property<Guid>(entity, "Id") == id, cancellationToken);

    public async Task<IReadOnlyList<TEntity>> GetByPatientIdAsync(
        Guid patientId, CancellationToken cancellationToken)
    {
        if (typeof(TEntity) == typeof(JournalPatient))
        {
            var patient = await patientDb.Patients.IgnoreQueryFilters()
                .SingleOrDefaultAsync(item => item.Id == patientId, cancellationToken);
            return patient is null ? [] : [(TEntity)(object)patient];
        }

        return await clinicDb.Set<TEntity>()
            .Where(entity => EF.Property<Guid>(entity, "PatientId") == patientId)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<TEntity>> ListAsync(
        Guid? patientId, bool includeHistory, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var set = GetContext().Set<TEntity>();
        var query = set.AsNoTracking().AsQueryable();
        if (patientId.HasValue &&
            (typeof(ClinicalRecord).IsAssignableFrom(typeof(TEntity)) ||
             typeof(TEntity) == typeof(ChangeProposal)))
        {
            query = query.Where(entity =>
                EF.Property<Guid>(entity, "PatientId") == patientId.Value);
        }

        if (includeHistory)
        {
            query = query.IgnoreQueryFilters();
        }
        else if (typeof(ClinicalRecord).IsAssignableFrom(typeof(TEntity)))
        {
            query = query.Where(entity =>
                EF.Property<Guid?>(entity, "ReplacedById") == null &&
                !EF.Property<bool>(entity, "IsDeleted"));
        }

        if (!includeHistory)
        {
            if (typeof(TEntity) == typeof(Diagnosis))
            {
                query = query.Where(entity => EF.Property<int>(entity, "Status") == (int)DiagnosisStatus.Active);
            }
            else if (typeof(TEntity) == typeof(Medication))
            {
                query = query.Where(entity => EF.Property<int>(entity, "Status") == (int)MedicationStatus.Active);
            }
            else if (typeof(TEntity) == typeof(Allergy))
            {
                query = query.Where(entity => EF.Property<int>(entity, "Status") == (int)AllergyStatus.Active);
            }
            else if (typeof(TEntity) == typeof(Referral))
            {
                query = query.Where(entity => EF.Property<int>(entity, "Status") < (int)ReferralStatus.Completed);
            }
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<TEntity>(items, page, pageSize, total);
    }

    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken) =>
        await GetContext().Set<TEntity>().AddAsync(entity, cancellationToken);

    public Result SoftDelete(TEntity entity, string userId, DateTimeOffset deletedAt) => entity switch
    {
        JournalPatient patient => patient.SoftDelete(userId, deletedAt),
        ClinicalRecord record => record.SoftDelete(userId, deletedAt),
        _ => throw new InvalidOperationException("The entity does not support journal soft deletion.")
    };

    private DbContext GetContext() =>
        typeof(TEntity) == typeof(JournalPatient) ? patientDb : clinicDb;
}

public sealed class JournalPatientStore(PatientDbContext context) : IJournalPatientStore
{
    public Task<JournalPatient?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Patients.IgnoreQueryFilters()
            .SingleOrDefaultAsync(patient => patient.Id == id && !patient.IsDeleted, cancellationToken);

    public async Task<PagedResult<JournalPatient>> SearchAsync(
        string? search, bool includeInactive, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var patients = await context.Patients.IgnoreQueryFilters().AsNoTracking()
            .Where(patient => !patient.IsDeleted)
            .ToListAsync(cancellationToken);
        var normalizedSearch = search?.Trim();
        IEnumerable<JournalPatient> query = patients;
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            var term = normalizedSearch.Replace("-", string.Empty, StringComparison.Ordinal);
            query = query.Where(patient =>
                patient.FirstName.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                patient.LastName.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                patient.Identifier.Value.Contains(term, StringComparison.Ordinal));
        }
        else if (!includeInactive)
        {
            query = query.Where(patient => patient.IsActive);
        }

        var ordered = query
            .OrderBy(patient => patient.LastName)
            .ThenBy(patient => patient.FirstName)
            .ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<JournalPatient>(items, page, pageSize, ordered.Count);
    }
}


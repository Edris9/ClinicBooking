using ClinicBooking.Application.Journal.Common;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Infrastructure.Journal.Application;

public sealed class JournalUnitOfWork(
    PatientDbContext patientDb,
    ClinicDbContext clinicDb)
    : IJournalUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        await patientDb.SaveChangesAsync(cancellationToken);
        await clinicDb.SaveChangesAsync(cancellationToken);
    }

    public async Task<T> InTransactionAsync<T>(
        JournalDatabase database, Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var context = database == JournalDatabase.Patient ? (DbContext)patientDb : clinicDb;
        if (!context.Database.IsRelational())
        {
            return await operation(cancellationToken);
        }

        if (context.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var response = await operation(cancellationToken);
        var property = response?.GetType().GetProperty("IsSuccess");
        var succeeded = property?.GetValue(response) is not false;
        if (succeeded)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            await transaction.RollbackAsync(cancellationToken);
        }

        return response;
    }
}


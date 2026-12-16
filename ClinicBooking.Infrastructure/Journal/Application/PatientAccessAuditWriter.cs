using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;
using Microsoft.EntityFrameworkCore;

namespace ClinicBooking.Infrastructure.Journal.Application;

public sealed class PatientAccessAuditWriter(
    ClinicDbContext context,
    IJournalUserContext user,
    TimeProvider clock)
    : IPatientAccessAuditWriter
{
    public async Task WriteAsync(Guid patientId, string requestName, AuditOutcome outcome,
        CancellationToken cancellationToken)
    {
        if (patientId == Guid.Empty || string.IsNullOrWhiteSpace(user.UserId))
        {
            return;
        }

        var entry = AuditLog.Create(patientId, user.UserId, requestName, "IPatientAccess",
            outcome, clock.GetUtcNow());
        if (entry.IsSuccess)
        {
            context.AuditLogs.Add(entry.Value!);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}


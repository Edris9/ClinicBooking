using ClinicBooking.Domain.Journal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ClinicBooking.Infrastructure.Journal;

/// <summary>Provides the authenticated identity responsible for a journal write.</summary>
public interface IJournalAuditActor
{
    string UserId { get; }
}

/// <summary>Records journal writes in the same database transaction as their changes.</summary>
public sealed class JournalAuditInterceptor(IJournalAuditActor actor, TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Audit(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Audit(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Audit(DbContext? context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.ChangeTracker.DetectChanges();
        var changes = context.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
        if (changes.Any(e => e.Entity is AuditLog && e.State != EntityState.Added))
        {
            throw new InvalidOperationException("Audit entries are append-only.");
        }

        if (changes.Any(e => e.State == EntityState.Deleted &&
                             e.Entity is JournalPatient or ClinicalRecord or JournalAddendum
                                 or ChangeProposal or ProposedChange))
        {
            throw new InvalidOperationException("Journal records must not be physically deleted.");
        }

        var journalChanges = changes.Where(e => e.Entity is JournalPatient or ClinicalRecord
            or JournalAddendum or ChangeProposal or ProposedChange).ToList();
        if (journalChanges.Count == 0)
        {
            return;
        }

        var userId = actor.UserId;
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("An audit actor is required for journal changes.");
        }

        var now = clock.GetUtcNow();
        foreach (var entry in journalChanges)
        {
            if (entry.Entity is JournalEntry && entry.State == EntityState.Modified &&
                entry.Property(nameof(JournalEntry.SignedAt)).OriginalValue is not null)
            {
                throw new InvalidOperationException("A signed entry cannot be modified.");
            }

            var patientId = entry.Entity switch
            {
                JournalPatient patient => patient.Id,
                ClinicalRecord record => record.PatientId,
                JournalAddendum addendum => addendum.PatientId,
                ChangeProposal proposal => proposal.PatientId,
                ProposedChange item => item.Proposal?.PatientId
                    ?? throw new InvalidOperationException("Proposed change owner is unavailable."),
                _ => throw new InvalidOperationException("Unsupported journal entity.")
            };

            if (entry.Entity is JournalPatient or ClinicalRecord)
            {
                if (entry.State == EntityState.Added)
                {
                    if ((DateTimeOffset)entry.Property("CreatedAt").CurrentValue! == default)
                    {
                        entry.Property("CreatedAt").CurrentValue = now;
                    }

                    if (string.IsNullOrWhiteSpace((string?)entry.Property("CreatedBy").CurrentValue))
                    {
                        entry.Property("CreatedBy").CurrentValue = userId;
                    }
                }
                else
                {
                    entry.Property("ModifiedAt").CurrentValue = now;
                    entry.Property("ModifiedBy").CurrentValue = userId;
                }
            }

            var audit = AuditLog.Create(patientId, userId, entry.State.ToString(),
                entry.Metadata.ClrType.Name, AuditOutcome.Succeeded, now);
            if (audit.IsFailure)
            {
                throw new InvalidOperationException("Could not create audit event.");
            }

            context.Set<AuditLog>().Add(audit.Value!);
        }
    }
}

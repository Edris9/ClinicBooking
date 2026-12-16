using ClinicBooking.Domain.Journal;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace ClinicBooking.Infrastructure.Journal;

/// <summary>Separate database for clinical journal records.</summary>
public sealed class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Diagnosis> Diagnoses => Set<Diagnosis>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<Allergy> Allergies => Set<Allergy>();
    public DbSet<Measurement> Measurements => Set<Measurement>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalAddendum> Addenda => Set<JournalAddendum>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Procedure> Procedures => Set<Procedure>();
    public DbSet<Referral> Referrals => Set<Referral>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<JournalUser> Users => Set<JournalUser>();
    public DbSet<ChangeProposal> ChangeProposals => Set<ChangeProposal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var records = modelBuilder.Entity<ClinicalRecord>();
        records.UseTpcMappingStrategy();
        records.HasKey(r => r.Id);
        records.Property(r => r.Id).ValueGeneratedNever();
        records.Property(r => r.CreatedBy).HasMaxLength(200);
        records.Property(r => r.ModifiedBy).HasMaxLength(200);
        records.Property(r => r.RowVersion).HasField("_rowVersion")
            .UsePropertyAccessMode(PropertyAccessMode.Field).IsRowVersion();
        records.HasIndex(r => new { r.PatientId, r.CreatedAt });
        records.HasQueryFilter(r => !r.IsDeleted);
        records.HasOne<Visit>().WithMany().HasForeignKey(r => r.VisitId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Visit>().ToTable("Visits");
        modelBuilder.Entity<Diagnosis>().ToTable("Diagnoses");
        modelBuilder.Entity<Medication>().ToTable("Medications");
        modelBuilder.Entity<Medication>().HasOne<Diagnosis>().WithMany()
            .HasForeignKey(m => m.DiagnosisId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Allergy>().ToTable("Allergies");
        modelBuilder.Entity<Measurement>().ToTable("Measurements");
        modelBuilder.Entity<JournalEntry>().ToTable("JournalEntries").Ignore(e => e.IsSigned);
        modelBuilder.Entity<Vaccination>().ToTable("Vaccinations");
        modelBuilder.Entity<Procedure>().ToTable("Procedures");
        modelBuilder.Entity<Referral>().ToTable("Referrals");
        modelBuilder.Entity<Document>().ToTable("Documents");

        ConfigureReplacement<Visit>(modelBuilder);
        ConfigureReplacement<Diagnosis>(modelBuilder);
        ConfigureReplacement<Medication>(modelBuilder);
        ConfigureReplacement<Allergy>(modelBuilder);
        ConfigureReplacement<Measurement>(modelBuilder);
        ConfigureReplacement<Vaccination>(modelBuilder);
        ConfigureReplacement<Procedure>(modelBuilder);
        ConfigureReplacement<Referral>(modelBuilder);
        ConfigureReplacement<Document>(modelBuilder);

        var addendum = modelBuilder.Entity<JournalAddendum>();
        addendum.ToTable("JournalAddenda");
        addendum.HasKey(a => a.Id);
        addendum.Property(a => a.Id).ValueGeneratedNever();
        addendum.HasIndex(a => new { a.PatientId, a.CreatedAt });
        addendum.HasOne<JournalEntry>().WithMany().HasForeignKey(a => a.JournalEntryId)
            .OnDelete(DeleteBehavior.Restrict);

        var audit = modelBuilder.Entity<AuditLog>();
        audit.ToTable("AuditLogs", table => table.HasTrigger("TR_AuditLogs_AppendOnly"));
        audit.HasKey(a => a.Id);
        audit.Property(a => a.Id).ValueGeneratedNever();
        audit.HasIndex(a => new { a.PatientId, a.OccurredAt });

        var user = modelBuilder.Entity<JournalUser>();
        user.ToTable("Users");
        user.HasKey(u => u.Id);
        user.Property(u => u.Id).ValueGeneratedNever();
        user.Property(u => u.Username).HasMaxLength(200).IsRequired();
        user.HasIndex(u => new { u.ClinicId, u.Username }).IsUnique();
        user.Property(u => u.FullName).HasMaxLength(200).IsRequired();
        user.Property(u => u.Role).HasMaxLength(50).IsRequired();
        user.Property(u => u.Profession).HasMaxLength(100).IsRequired();

        var proposal = modelBuilder.Entity<ChangeProposal>();
        proposal.ToTable("ChangeProposals");
        proposal.HasKey(value => value.Id);
        proposal.Property(value => value.Id).ValueGeneratedNever();
        proposal.Property(value => value.CreatedBy).HasMaxLength(200).IsRequired();
        proposal.Property(value => value.DecidedBy).HasMaxLength(200);
        proposal.HasIndex(value => new { value.PatientId, value.CreatedAt });
        proposal.Navigation(value => value.Items).HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
        proposal.OwnsMany(value => value.Items, item =>
        {
            item.ToTable("ProposedChanges");
            item.WithOwner(value => value.Proposal).HasForeignKey(value => value.ChangeProposalId);
            item.HasKey(value => value.Id);
            item.Property(value => value.Id).ValueGeneratedNever();
            item.Property(value => value.TargetEntity).HasMaxLength(100).IsRequired();
            item.Property(value => value.FieldsJson).IsRequired();
            item.Property(value => value.Confidence).HasPrecision(5, 4);
            item.Ignore(value => value.Fields);
        });

        foreach (var type in new[] { typeof(ClinicalRecord), typeof(Visit), typeof(Diagnosis), typeof(Medication),
                     typeof(Allergy), typeof(Measurement), typeof(JournalEntry), typeof(Vaccination),
                     typeof(Procedure), typeof(Referral), typeof(Document), typeof(JournalAddendum),
                     typeof(AuditLog) })
        {
            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            {
                var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                if (property.Name != nameof(JournalEntry.IsSigned) &&
                    (propertyType.IsEnum || propertyType == typeof(string) || propertyType == typeof(Guid) ||
                     propertyType == typeof(DateOnly) || propertyType == typeof(DateTimeOffset) ||
                     propertyType == typeof(bool) || propertyType == typeof(byte[])))
                {
                    modelBuilder.Entity(type).Property(property.PropertyType, property.Name);
                }
            }

        }
    }

    private static void ConfigureReplacement<T>(ModelBuilder modelBuilder) where T : ClinicalRecord<T> =>
        modelBuilder.Entity<T>().HasOne<T>().WithMany()
            .HasForeignKey(r => r.ReplacedById).OnDelete(DeleteBehavior.Restrict);
}

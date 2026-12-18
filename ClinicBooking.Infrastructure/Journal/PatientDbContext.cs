using ClinicBooking.Domain.Journal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace ClinicBooking.Infrastructure.Journal;

/// <summary>Separate database for journal patient identities.</summary>
public sealed class PatientDbContext(DbContextOptions<PatientDbContext> options) : DbContext(options)
{
    public DbSet<JournalPatient> Patients => Set<JournalPatient>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var patient = modelBuilder.Entity<JournalPatient>();
        patient.ToTable("Patients");
        patient.HasKey(p => p.Id);
        patient.Property(p => p.Id).ValueGeneratedNever();
        patient.Property(p => p.Identifier)
            .HasConversion(new ValueConverter<PatientIdentifier, string>(
                id => IdentifierStorage.Format(id), value => IdentifierStorage.Parse(value)))
            .HasMaxLength(14).IsRequired();
        patient.HasIndex(p => p.Identifier).IsUnique();
        patient.Property(p => p.FirstName).HasMaxLength(200).IsRequired();
        patient.Property(p => p.LastName).HasMaxLength(200).IsRequired();
        patient.Property(p => p.BirthDate);
        patient.Property(p => p.CreatedAt);
        patient.Property(p => p.CreatedBy).HasMaxLength(200).IsRequired();
        patient.Property(p => p.ModifiedBy).HasMaxLength(200);
        patient.Property(p => p.RowVersion).HasField("_rowVersion")
            .UsePropertyAccessMode(PropertyAccessMode.Field).IsRowVersion();
        patient.HasQueryFilter(p => !p.IsDeleted && p.IsActive);
        patient.Property(p => p.IsActive);
        patient.Property(p => p.IsTestIdentity);
        patient.Property(p => p.ClinicId);
        patient.Property(p => p.BookingPatientId);
        patient.HasIndex(p => p.BookingPatientId).IsUnique();

        patient.OwnsOne(p => p.Contact, contact =>
        {
            contact.ToTable("PatientContacts");
            contact.OwnsOne(c => c.RegisteredAddress, ConfigureAddress);
            contact.OwnsOne(c => c.PostalAddress, ConfigureAddress);
            contact.OwnsOne(c => c.TemporaryAddress, ConfigureAddress);
            contact.Property(c => c.UnstructuredAddress);
        });
        patient.OwnsOne(p => p.Demographics, owned => owned.ToTable("PatientDemographics"));
        patient.OwnsOne(p => p.CareRelationship, owned => owned.ToTable("PatientCareRelationships"));
        patient.OwnsOne(p => p.Consent, owned => owned.ToTable("PatientConsents"));
        patient.OwnsOne(p => p.Coverage, owned => owned.ToTable("PatientCoverage"));
        patient.OwnsMany(p => p.NextOfKin, owned =>
        {
            owned.ToTable("PatientNextOfKin");
            owned.WithOwner().HasForeignKey("PatientId");
            owned.Property<Guid>("Id").ValueGeneratedOnAdd();
            owned.HasKey("Id");
        });
        patient.Navigation(p => p.NextOfKin).HasField("_nextOfKin").UsePropertyAccessMode(PropertyAccessMode.Field);
        patient.OwnsMany(p => p.Representatives, owned =>
        {
            owned.ToTable("PatientRepresentatives");
            owned.WithOwner().HasForeignKey("PatientId");
            owned.Property<Guid>("Id").ValueGeneratedOnAdd();
            owned.HasKey("Id");
        });
        patient.Navigation(p => p.Representatives).HasField("_representatives").UsePropertyAccessMode(PropertyAccessMode.Field);
        patient.OwnsMany(p => p.Flags, owned =>
        {
            owned.ToTable("PatientFlags");
            owned.WithOwner().HasForeignKey("PatientId");
            owned.HasKey(f => f.Id);
            owned.Property(f => f.Id).ValueGeneratedNever();
        });
        patient.Navigation(p => p.Flags).HasField("_flags").UsePropertyAccessMode(PropertyAccessMode.Field);

        var audit = modelBuilder.Entity<AuditLog>();
        audit.ToTable("AuditLogs", table => table.HasTrigger("TR_AuditLogs_AppendOnly"));
        audit.HasKey(a => a.Id);
        audit.Property(a => a.Id).ValueGeneratedNever();
        audit.Property(a => a.PatientId);
        audit.Property(a => a.UserId);
        audit.Property(a => a.Action);
        audit.Property(a => a.ResourceType);
        audit.Property(a => a.Outcome);
        audit.Property(a => a.OccurredAt);
        audit.HasIndex(a => new { a.PatientId, a.OccurredAt });
    }

    private static void ConfigureAddress(
        Microsoft.EntityFrameworkCore.Metadata.Builders.OwnedNavigationBuilder<PatientContact, Address> address)
    {
        address.Property(a => a.Street);
        address.Property(a => a.CareOf);
        address.Property(a => a.PostalCode);
        address.Property(a => a.City);
        address.Property(a => a.Country);
    }
}

internal static class IdentifierStorage
{
    public static string Format(PatientIdentifier identifier) => identifier switch
    {
        PersonNumber => "P:" + identifier.Value,
        ReserveNumber => "R:" + identifier.Value,
        _ => throw new InvalidOperationException("Unknown patient identifier type.")
    };

    public static PatientIdentifier Parse(string value)
    {
        if (value.StartsWith("P:", StringComparison.Ordinal))
        {
            var result = PersonNumber.Create(value[2..]);
            return result.IsSuccess ? result.Value! : throw new InvalidOperationException("Invalid stored personal number.");
        }

        if (value.StartsWith("R:", StringComparison.Ordinal))
        {
            var result = ReserveNumber.Create(value[2..]);
            return result.IsSuccess ? result.Value! : throw new InvalidOperationException("Invalid stored reserve number.");
        }

        throw new InvalidOperationException("Unknown stored patient identifier type.");
    }
}

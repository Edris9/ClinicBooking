using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ClinicBooking.Infrastructure.Journal;

/// <summary>Creates a patient model for offline migration generation.</summary>
public sealed class PatientDesignTimeFactory : IDesignTimeDbContextFactory<PatientDbContext>
{
    public PatientDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PatientDbContext>()
            .UseSqlServer("Server=localhost,1434;Database=PatientDB_v2;Integrated Security=true",
                sql => sql.MigrationsAssembly("ClinicBooking.Journal.Migrations"))
            .Options);
}

/// <summary>Creates a clinical model for offline migration generation.</summary>
public sealed class ClinicDesignTimeFactory : IDesignTimeDbContextFactory<ClinicDbContext>
{
    public ClinicDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ClinicDbContext>()
            .UseSqlServer("Server=localhost,1434;Database=ClinicDB_v2;Integrated Security=true",
                sql => sql.MigrationsAssembly("ClinicBooking.Journal.Migrations"))
            .Options);
}

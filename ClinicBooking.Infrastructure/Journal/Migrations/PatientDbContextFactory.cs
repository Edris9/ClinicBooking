using ClinicBooking.Infrastructure.Journal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

public sealed class PatientDbContextFactory
    : IDesignTimeDbContextFactory<PatientDbContext>
{
    public PatientDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ClinicBooking__PatientConnectionString")
            ?? "Server=(localdb)\\mssqllocaldb;Database=PatientDB_v2;Trusted_Connection=True;";
        var options = new DbContextOptionsBuilder<PatientDbContext>()
            .UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly("ClinicBooking.Journal.Migrations"))
            .Options;

        return new PatientDbContext(options);
    }
}

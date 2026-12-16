using Microsoft.Data.SqlClient;

namespace ClinicBooking.Infrastructure.Journal;

/// <summary>Builds separate local SQL Server connection strings for journal databases.</summary>
public static class JournalSqlConnection
{
    public static string Build(string database, string password, bool isDevelopment)
    {
        if (database is not ("PatientDB_v2" or "ClinicDB_v2"))
        {
            throw new ArgumentException("Only the journal databases are permitted.", nameof(database));
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new ArgumentException("The SQL Server password is required.", nameof(password));
        }

        return new SqlConnectionStringBuilder
        {
            DataSource = "localhost,1434",
            InitialCatalog = database,
            UserID = "sa",
            Password = password,
            Encrypt = true,
            TrustServerCertificate = isDevelopment
        }.ConnectionString;
    }
}

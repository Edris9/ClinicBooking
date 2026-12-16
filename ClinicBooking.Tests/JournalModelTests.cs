using ClinicBooking.Domain.Journal;
using ClinicBooking.Infrastructure.Journal;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;
using PatientContext = ClinicBooking.Infrastructure.Journal.PatientDbContext;
using JournalContext = ClinicBooking.Infrastructure.Journal.ClinicDbContext;

public class JournalModelTests
{
    [Fact]
    public void PatientModelHasConcurrencyAndSoftDelete()
    {
        var options = new DbContextOptionsBuilder<PatientContext>()
            .UseSqlServer("Server=localhost;Database=PatientDB_v2;Integrated Security=true")
            .Options;
        using var context = new PatientContext(options);
        var entity = context.Model.FindEntityType(typeof(JournalPatient))!;
        Assert.True(entity.FindProperty(nameof(JournalPatient.RowVersion))!.IsConcurrencyToken);
        Assert.NotNull(entity.GetQueryFilter());
    }

    [Fact]
    public void ClinicalModelHasConcurrencyAndSoftDelete()
    {
        var options = new DbContextOptionsBuilder<JournalContext>()
            .UseSqlServer("Server=localhost;Database=ClinicDB_v2;Integrated Security=true")
            .Options;
        using var context = new JournalContext(options);
        var entity = context.Model.FindEntityType(typeof(ClinicalRecord))!;
        Assert.True(entity.FindProperty(nameof(ClinicalRecord.RowVersion))!.IsConcurrencyToken);
        Assert.NotNull(entity.GetQueryFilter());
    }

    [Fact]
    public void ConnectionStringEscapesPasswordAndLimitsDatabases()
    {
        var password = $"test;{Guid.NewGuid():N}=example";
        var result = new SqlConnectionStringBuilder(
            JournalSqlConnection.Build("PatientDB_v2", password, true));
        Assert.Equal(password, result.Password);
        Assert.Equal("localhost,1434", result.DataSource);
        Assert.True(result.TrustServerCertificate);
        Assert.False(new SqlConnectionStringBuilder(
            JournalSqlConnection.Build("ClinicDB_v2", "test", false)).TrustServerCertificate);
        Assert.Throws<ArgumentException>(() => JournalSqlConnection.Build("booking", "test", true));
    }

    [Fact]
    public async Task RepositoryHidesSoftDeletedPatients()
    {
        var options = new DbContextOptionsBuilder<PatientContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var context = new PatientContext(options);
        var repository = new Repository<JournalPatient>(context);
        var now = DateTimeOffset.UtcNow;
        var patient = JournalPatient.Create(Guid.NewGuid(), ReserveNumber.Create("199001010018").Value!,
            "Test", "Patient", new DateOnly(1990, 1, 1), now, "tester", true).Value!;
        await repository.AddAsync(patient, default);
        await context.SaveChangesAsync();
        Assert.NotNull(await repository.GetAsync(patient.Id, default));
        Assert.True(repository.SoftDelete(patient, "tester", now).IsSuccess);
        await context.SaveChangesAsync();
        Assert.Null(await repository.GetAsync(patient.Id, default));
        Assert.True(patient.IsTestIdentity);
    }

    [Fact]
    public async Task AuditInterceptorRecordsWritesAndRejectsHardDeletion()
    {
        var interceptor = new JournalAuditInterceptor(new TestActor(), TimeProvider.System);
        var options = new DbContextOptionsBuilder<PatientContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(interceptor).Options;
        using var context = new PatientContext(options);
        var now = DateTimeOffset.UtcNow;
        var patient = JournalPatient.Create(Guid.NewGuid(), ReserveNumber.Create("199001010018").Value!,
            "Test", "Patient", new DateOnly(1990, 1, 1), now, "tester", true).Value!;
        context.Patients.Add(patient);
        await context.SaveChangesAsync();
        var audit = await context.AuditLogs.SingleAsync();
        Assert.Equal(patient.Id, audit.PatientId);
        Assert.Equal("tester", audit.UserId);
        context.Patients.Remove(patient);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    private sealed class TestActor : IJournalAuditActor
    {
        public string UserId => "tester";
    }
}

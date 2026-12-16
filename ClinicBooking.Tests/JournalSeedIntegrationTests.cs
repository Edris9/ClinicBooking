using ClinicBooking.Application.Journal;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Application.Journal.Patients;
using ClinicBooking.Domain.Journal;
using ClinicBooking.Infrastructure.Journal;
using ClinicBooking.Infrastructure.Journal.Application;
using ClinicBooking.Infrastructure.Journal.Seed;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Hosting;
using Moq;
using JournalClinicDbContext = ClinicBooking.Infrastructure.Journal.ClinicDbContext;
using Xunit;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class JournalSeedCollection : ICollectionFixture<JournalSeedDatabaseFixture>
{
    public const string Name = "Journal seed database";
}

public sealed class JournalSeedDatabaseFixture : IAsyncLifetime
{
    private readonly string _databaseId = Guid.NewGuid().ToString();

    public DbContextOptions<PatientDbContext> PatientOptions { get; private set; } = null!;
    public DbContextOptions<JournalClinicDbContext> ClinicOptions { get; private set; } = null!;
    public string DataDirectory { get; private set; } = null!;
    public JournalSeedResult FirstResult { get; private set; } = null!;
    public JournalSeedResult SecondResult { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        PatientOptions = new DbContextOptionsBuilder<PatientDbContext>()
            .UseInMemoryDatabase("patients-" + _databaseId)
            .Options;
        ClinicOptions = new DbContextOptionsBuilder<JournalClinicDbContext>()
            .UseInMemoryDatabase("clinic-" + _databaseId)
            .Options;

        await using var patientDb = new PatientDbContext(PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(ClinicOptions);
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns(Environments.Development);
        var seed = new JournalSeedService(
            patientDb, clinicDb, NullLogger<JournalSeedService>.Instance, environment.Object);
        DataDirectory = FindDataDirectory();
        FirstResult = await seed.SeedAsync(DataDirectory);
        SecondResult = await seed.SeedAsync(DataDirectory);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static string FindDataDirectory()
    {
        var startDirectories = new[]
        {
            new DirectoryInfo(AppContext.BaseDirectory),
            new DirectoryInfo(Directory.GetCurrentDirectory())
        };

        foreach (var startDirectory in startDirectories)
        {
            var directory = startDirectory;
            while (directory is not null)
            {
                var dataDirectory = Path.Combine(directory.FullName, "data");
                if (File.Exists(Path.Combine(dataDirectory, "patients.csv")))
                {
                    return dataDirectory;
                }

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException("Repository data directory was not found.");
    }
}

[Collection(JournalSeedCollection.Name)]
public sealed class JournalSeedIntegrationTests
{
    private readonly JournalSeedDatabaseFixture _fixture;

    public JournalSeedIntegrationTests(JournalSeedDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public void SourceCountsMatchExpectedPhaseThreeData()
    {
        var expected = new Dictionary<string, int>
        {
            ["patients"] = 10,
            ["users"] = 6,
            ["visits"] = 47,
            ["diagnoses"] = 23,
            ["medications"] = 33,
            ["allergies"] = 4,
            ["measurements"] = 59,
            ["dictations"] = 11
        };

        Assert.Equal(expected.OrderBy(item => item.Key), _fixture.FirstResult.SourceCounts.OrderBy(item => item.Key));
        Assert.Empty(_fixture.FirstResult.Discrepancies);
        Assert.Empty(_fixture.FirstResult.Orphans);
    }

    [Fact]
    public async Task AllClinicPatientAndClinicalReferencesExist()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var patientIds = await patientDb.Patients.IgnoreQueryFilters().Select(patient => patient.Id).ToListAsync();
        var clinicalPatientIds = await clinicDb.Visits.Select(row => row.PatientId)
            .Union(clinicDb.Diagnoses.Select(row => row.PatientId))
            .Union(clinicDb.Medications.Select(row => row.PatientId))
            .Union(clinicDb.Allergies.Select(row => row.PatientId))
            .Union(clinicDb.Measurements.Select(row => row.PatientId))
            .Union(clinicDb.JournalEntries.Select(row => row.PatientId))
            .Distinct()
            .ToListAsync();
        Assert.All(clinicalPatientIds, patientId => Assert.Contains(patientId, patientIds));

        var medicationIds = await clinicDb.Medications.Select(row => row.Id).ToListAsync();
        var replacementIds = await clinicDb.Medications
            .Where(row => row.ReplacedById.HasValue)
            .Select(row => row.ReplacedById!.Value)
            .ToListAsync();
        Assert.All(replacementIds, replacementId => Assert.Contains(replacementId, medicationIds));

        var diagnosisIds = await clinicDb.Diagnoses.Select(row => row.Id).ToListAsync();
        var indicationIds = await clinicDb.Medications
            .Where(row => row.DiagnosisId.HasValue)
            .Select(row => row.DiagnosisId!.Value)
            .ToListAsync();
        Assert.All(indicationIds, indicationId => Assert.Contains(indicationId, diagnosisIds));
    }

    [Fact]
    public async Task ErikTimelineContainsSertralineAllergyAndDiscontinuation()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var erikId = await patientDb.Patients
            .Where(patient => patient.FirstName == "Erik" && patient.LastName == "Nyström")
            .Select(patient => patient.Id)
            .SingleAsync();

        var allergy = await clinicDb.Allergies
            .SingleAsync(row => row.PatientId == erikId && row.Substance == "Sertralin");
        var discontinued = await clinicDb.Medications
            .SingleAsync(row => row.PatientId == erikId && row.DrugName == "Sertralin" &&
                row.Status == MedicationStatus.Discontinued);

        Assert.Contains("exantem", allergy.Reaction, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("klåda", allergy.Reaction, StringComparison.OrdinalIgnoreCase);
        Assert.NotNull(discontinued.EndDate);
        Assert.NotNull(discontinued.ReplacedById);
    }

    [Fact]
    public async Task AllDictationsAreSignedAndImmutable()
    {
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var dictations = await clinicDb.JournalEntries.ToListAsync();

        Assert.Equal(13, dictations.Count);
        Assert.Equal(11, dictations.Count(dictation => dictation.IsSigned));
        Assert.All(dictations.Where(dictation => dictation.IsSigned), dictation =>
        {
            Assert.True(dictation.IsSigned);
            Assert.Equal("seed-import", dictation.Model);
            Assert.Equal("n/a", dictation.ModelVersion);
            Assert.True(dictation.Edit("changed", dictation.SignedBy, dictation.SignedAt!.Value).IsFailure);
        });
    }

    [Fact]
    public async Task InactivePatientRemainsHiddenAndSecondSeedDoesNotAddRows()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);

        var kerstin = await patientDb.Patients.IgnoreQueryFilters()
            .SingleAsync(patient => patient.FirstName == "Kerstin" && patient.LastName == "Åkesson");
        Assert.False(kerstin.IsActive);
        Assert.DoesNotContain(await patientDb.Patients.Select(patient => patient.Id).ToListAsync(), id => id == kerstin.Id);

        Assert.Equal(_fixture.FirstResult.DatabaseCounts, _fixture.SecondResult.DatabaseCounts);
        Assert.All(_fixture.SecondResult.Adjustments, adjustment => Assert.Equal(0, adjustment.RowCount));
        Assert.Equal(10, await patientDb.Patients.IgnoreQueryFilters().CountAsync());
        Assert.Equal(6, await clinicDb.Users.CountAsync());
        Assert.Equal(47, await clinicDb.Visits.CountAsync());
        Assert.Equal(23, await clinicDb.Diagnoses.CountAsync());
        Assert.Equal(33, await clinicDb.Medications.CountAsync());
        Assert.Equal(4, await clinicDb.Allergies.CountAsync());
        Assert.Equal(59, await clinicDb.Measurements.CountAsync());
        Assert.Equal(13, await clinicDb.JournalEntries.CountAsync());
        Assert.Equal(2, await clinicDb.JournalEntries.CountAsync(entry => entry.SignedAt == null));
        Assert.Equal(3, await clinicDb.ChangeProposals.CountAsync());
    }

    [Fact]
    public async Task PatientSelectorQueryReturnsAllTenSeededPatients()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(_fixture.PatientOptions);
        services.AddSingleton(_fixture.ClinicOptions);
        services.AddScoped<PatientDbContext>();
        services.AddScoped<JournalClinicDbContext>();
        services.AddScoped<IJournalUserContext, SeedTestUser>();
        services.AddScoped<IJournalPatientStore, JournalPatientStore>();
        services.AddScoped(typeof(IRepository<>), typeof(JournalRepository<>));
        services.AddScoped<IJournalUnitOfWork, JournalUnitOfWork>();
        services.AddScoped<IPatientAccessAuditWriter, SeedTestAuditWriter>();
        services.AddJournalApplication();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var result = await mediator.Send(new ListJournalPatientsQuery(
            Page: 1, PageSize: 100, IncludeInactive: true));

        Assert.True(result.IsSuccess);
        Assert.Equal(10, result.Value!.TotalCount);
        Assert.Equal(10, result.Value.Items.Count);
        Assert.All(result.Value.Items, patient =>
            Assert.False(string.IsNullOrWhiteSpace(patient.FirstName)));
    }

    [Fact]
    public async Task SeedRejectsNonDevelopmentEnvironment()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns(Environments.Production);
        var seed = new JournalSeedService(patientDb, clinicDb,
            NullLogger<JournalSeedService>.Instance, environment.Object);
        await Assert.ThrowsAsync<InvalidOperationException>(() => seed.SeedAsync(_fixture.DataDirectory));
    }

    private sealed class SeedTestUser : IJournalUserContext
    {
        public bool IsAuthenticated => true;
        public string UserId => "seed-test";
        public IReadOnlySet<string> Roles { get; } =
            new HashSet<string>([JournalRoles.Practitioner, JournalRoles.Admin]);
    }

    private sealed class SeedTestAuditWriter : IPatientAccessAuditWriter
    {
        public Task WriteAsync(Guid patientId, string requestName, AuditOutcome outcome,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

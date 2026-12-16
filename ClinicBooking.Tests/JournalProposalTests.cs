using ClinicBooking.Application.Journal;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Domain.Journal;
using ClinicBooking.Infrastructure.Journal;
using ClinicBooking.Infrastructure.Journal.Application;
using ClinicBooking.Medicine;
using ClinicBooking.SharedKernel;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using JournalClinicDbContext = ClinicBooking.Infrastructure.Journal.ClinicDbContext;

public sealed class JournalProposalTests : IClassFixture<JournalSeedDatabaseFixture>
{
    private readonly JournalSeedDatabaseFixture _fixture;

    public JournalProposalTests(JournalSeedDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task AcceptErikProposalCreatesMedicationAndLinksReplacement()
    {
        await using var provider = BuildServices();
        await using var scope = provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await using var patientDb = scope.ServiceProvider.GetRequiredService<PatientDbContext>();
        await using var clinicDb = scope.ServiceProvider.GetRequiredService<JournalClinicDbContext>();
        var erikId = await patientDb.Patients
            .Where(patient => patient.FirstName == "Erik")
            .Select(patient => patient.Id)
            .SingleAsync();
        var proposal = await clinicDb.ChangeProposals
            .Include(item => item.Items)
            .SingleAsync(item => item.PatientId == erikId);
        var originalId = proposal.Items.Single().TargetId!.Value;

        var result = await mediator.Send(new AcceptChangeProposalCommand(proposal.Id));

        Assert.True(result.IsSuccess);
        var original = await clinicDb.Medications.SingleAsync(item => item.Id == originalId);
        var replacement = await clinicDb.Medications.SingleAsync(item => item.Id == original.ReplacedById);
        Assert.Equal("112,5 mg", replacement.Strength);
        Assert.Equal(ChangeProposalStatus.Accepted, result.Value!.Status);
    }

    [Fact]
    public async Task AcceptLinneaProposalResolvesPlaceholderFromNewJournalData()
    {
        await using var provider = BuildServices();
        await using var scope = provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        await using var patientDb = scope.ServiceProvider.GetRequiredService<PatientDbContext>();
        await using var clinicDb = scope.ServiceProvider.GetRequiredService<JournalClinicDbContext>();
        var linneaId = await patientDb.Patients
            .Where(patient => patient.FirstName == "Linnéa")
            .Select(patient => patient.Id)
            .SingleAsync();
        var proposal = await clinicDb.ChangeProposals
            .Include(item => item.Items)
            .SingleAsync(item => item.PatientId == linneaId);

        var result = await mediator.Send(new AcceptChangeProposalCommand(proposal.Id));

        Assert.True(result.IsSuccess);
        var entry = await clinicDb.JournalEntries
            .Where(item => item.PatientId == linneaId && item.CreatedAt >= new DateTimeOffset(2025, 3, 2, 0, 0, 0, TimeSpan.Zero))
            .OrderByDescending(item => item.CreatedAt)
            .FirstAsync();
        Assert.Contains("Icke-organisk insomni", entry.EditedText);
        Assert.DoesNotContain("{{diagnos:", entry.EditedText);
    }

    [Fact]
    public async Task PlaceholderResolverUsesDiagnosisAndMedicationCodes()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var resolver = new PlaceholderResolver(
            new JournalRepository<Diagnosis>(patientDb, clinicDb),
            new JournalRepository<Medication>(patientDb, clinicDb));
        var erikId = await patientDb.Patients
            .Where(patient => patient.FirstName == "Erik")
            .Select(patient => patient.Id)
            .SingleAsync();

        var text = await resolver.ResolveAsync(
            erikId, "Bedömning {{diagnos:F32.2}}, behandling {{medicin:N06AX16}}.", default);

        Assert.Contains("Svår depressiv episod", text);
        Assert.Contains("Venlafaxin", text);
        Assert.DoesNotContain("{{", text);
    }

    [Fact]
    public async Task FakeTextStructurerReturnsReviewableTestProposal()
    {
        var proposal = await new FakeTextStructurer().ProposeAsync(
            Guid.NewGuid(), "patienten mår bättre", default);

        Assert.Equal(ChangeProposalSource.Ai, proposal.Source);
        Assert.Equal(ChangeProposalStatus.Draft, proposal.Status);
        Assert.True(proposal.IsTestData);
        Assert.Single(proposal.Items);
        Assert.Equal(JournalEntityNames.Dictation, proposal.Items[0].TargetEntity);
    }

    private ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(_fixture.PatientOptions);
        services.AddSingleton(_fixture.ClinicOptions);
        services.AddScoped<PatientDbContext>();
        services.AddScoped<JournalClinicDbContext>();
        services.AddScoped<IJournalUserContext, ProposalTestUser>();
        services.AddScoped(typeof(IRepository<>), typeof(JournalRepository<>));
        services.AddScoped<IJournalUnitOfWork, JournalUnitOfWork>();
        services.AddScoped<IJournalPatientStore, JournalPatientStore>();
        services.AddScoped<IPatientAccessAuditWriter, RecordingProposalAudit>();
        services.AddJournalApplication();
        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private sealed class ProposalTestUser : IJournalUserContext
    {
        public bool IsAuthenticated => true;
        public string UserId => DevelopmentJournalUser.Id;
        public IReadOnlySet<string> Roles { get; } =
            new HashSet<string>([JournalRoles.Practitioner, JournalRoles.Admin]);
    }

    private sealed class RecordingProposalAudit : IPatientAccessAuditWriter
    {
        public Task WriteAsync(Guid patientId, string requestName, AuditOutcome outcome,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }
}


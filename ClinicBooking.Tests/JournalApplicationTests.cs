using AutoMapper;
using ClinicBooking.Application.Journal.Behaviors;
using ClinicBooking.Application.Journal;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Application.Journal.Patients;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Application.Journal.Timeline;
using ClinicBooking.Domain.Journal;
using ClinicBooking.Infrastructure.Journal;
using ClinicBooking.Infrastructure.Journal.Application;
using ClinicBooking.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using MediatR;
using Moq;
using Xunit;
using JournalClinicDbContext = ClinicBooking.Infrastructure.Journal.ClinicDbContext;

[Collection(JournalSeedCollection.Name)]
public sealed class JournalApplicationTests
{
    private readonly JournalSeedDatabaseFixture _fixture;

    public JournalApplicationTests(JournalSeedDatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task PatientListMasksIdentifiersHidesInactiveAndSearchesThem()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var handler = new ListJournalPatientsHandler(
            new JournalPatientStore(patientDb),
            Mock.Of<ClinicBooking.Application.Patients.IBookingPatientLookup>(),
            CreateMapper());

        var active = await handler.Handle(new ListJournalPatientsQuery(PageSize: 20), default);
        Assert.True(active.IsSuccess);
        Assert.Equal(9, active.Value!.TotalCount);
        Assert.DoesNotContain(active.Value.Items, patient => patient.LastName == "Åkesson");
        Assert.All(active.Value.Items, patient =>
            Assert.Matches(@"^\d{8}-XXXX$", patient.MaskedIdentifier));

        var searched = await handler.Handle(new ListJournalPatientsQuery("Åkesson"), default);
        Assert.True(searched.IsSuccess);
        var inactive = Assert.Single(searched.Value!.Items);
        Assert.Equal("Kerstin", inactive.FirstName);
        Assert.False(inactive.IsActive);
    }

    [Fact]
    public async Task PatientListSupportsPaging()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var handler = new ListJournalPatientsHandler(
            new JournalPatientStore(patientDb),
            Mock.Of<ClinicBooking.Application.Patients.IBookingPatientLookup>(),
            CreateMapper());

        var result = await handler.Handle(new ListJournalPatientsQuery(Page: 2, PageSize: 4), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(9, result.Value!.TotalCount);
        Assert.Equal(3, result.Value.TotalPages);
        Assert.Equal(4, result.Value.Items.Count);
    }

    [Fact]
    public async Task ErikTimelineCombinesSertralineAllergyAndDiscontinuationNewestFirst()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var erikId = await patientDb.Patients
            .Where(patient => patient.FirstName == "Erik")
            .Select(patient => patient.Id)
            .SingleAsync();
        var handler = CreateTimelineHandler(patientDb, clinicDb);

        var result = await handler.Handle(new TimelineQuery(erikId), default);

        Assert.True(result.IsSuccess);
        var timeline = result.Value!;
        Assert.True(timeline.SequenceEqual(timeline.OrderByDescending(item => item.Date)));
        Assert.Contains(timeline, item => item.Type == "Allergy" && item.Title == "Sertralin" &&
                                          item.Details!.Contains("exantem", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(timeline, item => item.Type == "Medication" &&
                                          item.Title.StartsWith("Sertralin", StringComparison.Ordinal) &&
                                          item.Status == "Discontinued");
    }

    [Fact]
    public async Task SignedDictationIsCorrectedThroughAddendum()
    {
        await using var patientDb = new PatientDbContext(_fixture.PatientOptions);
        await using var clinicDb = new JournalClinicDbContext(_fixture.ClinicOptions);
        var entry = await clinicDb.JournalEntries.FirstAsync();
        var originalText = entry.EditedText;
        var handler = new AddJournalAddendumHandler(
            new JournalRepository<JournalEntry>(patientDb, clinicDb),
            new JournalRepository<JournalAddendum>(patientDb, clinicDb),
            new JournalUnitOfWork(patientDb, clinicDb),
            new TestUserContext(),
            TimeProvider.System);

        var result = await handler.Handle(
            new AddJournalAddendumCommand(entry.Id, "RÃ¤ttelse frÃ¥n test"), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(entry.Id, result.Value!.JournalEntryId);
        Assert.Equal(originalText, entry.EditedText);
        Assert.True(entry.Edit("fÃ¶rsÃ¶k att skriva Ã¶ver", "tester", TimeProvider.System.GetUtcNow()).IsFailure);
    }

    [Fact]
    public async Task GenericUpdateCreatesReplacementInsteadOfOverwriting()
    {
        var patientOptions = new DbContextOptionsBuilder<PatientDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var clinicOptions = new DbContextOptionsBuilder<JournalClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var patientDb = new PatientDbContext(patientOptions);
        await using var clinicDb = new JournalClinicDbContext(clinicOptions);
        var patientId = Guid.NewGuid();
        var now = TimeProvider.System.GetUtcNow();
        var original = Allergy.Create(patientId, null, "Penicillin", null, "Urtikaria", "Allvarlig",
            AllergyStatus.Active, DateOnly.FromDateTime(now.UtcDateTime), now, "tester").Value!;
        clinicDb.Allergies.Add(original);
        await clinicDb.SaveChangesAsync();
        var replacement = Allergy.Create(patientId, null, "Penicillin", null, "Anafylaxi", "Allvarlig",
            AllergyStatus.Active, DateOnly.FromDateTime(now.UtcDateTime), now.AddMinutes(1), "tester").Value!;
        var handler = new UpdateJournalEntityHandler<Allergy>(
            new JournalRepository<Allergy>(patientDb, clinicDb),
            new JournalUnitOfWork(patientDb, clinicDb));

        var result = await handler.Handle(
            new UpdateJournalEntityCommand<Allergy>(original.Id, replacement), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(replacement.Id, original.ReplacedById);
        Assert.Equal("Anafylaxi", replacement.Reaction);
        Assert.Equal(2, await clinicDb.Allergies.CountAsync());
    }

    [Fact]
    public async Task PatientReadIsWrittenToAppendOnlyAuditLog()
    {
        var options = new DbContextOptionsBuilder<JournalClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var clinicDb = new JournalClinicDbContext(options);
        var writer = new PatientAccessAuditWriter(clinicDb, new TestUserContext(), TimeProvider.System);
        var patientId = Guid.NewGuid();

        await writer.WriteAsync(patientId, nameof(GetJournalPatientByIdQuery),
            AuditOutcome.Succeeded, default);

        var audit = await clinicDb.AuditLogs.SingleAsync();
        Assert.Equal(patientId, audit.PatientId);
        Assert.Equal("tester", audit.UserId);
        Assert.Equal(nameof(GetJournalPatientByIdQuery), audit.Action);
    }

    [Fact]
    public async Task ValidationReturnsFailureInsteadOfThrowing()
    {
        var behavior = new JournalValidationBehavior<ListJournalPatientsQuery,
            Result<PagedResult<JournalPatientSummary>>>(
            [new ListJournalPatientsQueryValidator()]);
        var invoked = false;

        var result = await behavior.Handle(
            new ListJournalPatientsQuery(Page: 0), _ =>
            {
                invoked = true;
                return Task.FromResult(Result<PagedResult<JournalPatientSummary>>.Success(
                    new PagedResult<JournalPatientSummary>([], 1, 20, 0)));
            }, default);

        Assert.True(result.IsFailure);
        Assert.False(invoked);
        Assert.Equal("Journal.Validation", result.Error!.Code);
    }

    [Fact]
    public async Task AuthorizationReturnsForbiddenAndAuditStillRunsForPatientRead()
    {
        var user = new TestUserContext(isAuthenticated: true, roles: new HashSet<string>());
        var authorization = new AuthorizationBehavior<TimelineQuery,
            Result<IReadOnlyList<TimelineItem>>>(user);
        var authorizationResult = await authorization.Handle(
            new TimelineQuery(Guid.NewGuid()), _ =>
                Task.FromResult(Result<IReadOnlyList<TimelineItem>>.Success([])), default);
        Assert.Equal("Journal.Forbidden", authorizationResult.Error!.Code);

        var writer = new RecordingAuditWriter();
        var audit = new PatientAccessAuditBehavior<TimelineQuery,
            Result<IReadOnlyList<TimelineItem>>>(writer);
        var patientId = Guid.NewGuid();
        await audit.Handle(new TimelineQuery(patientId), _ => Task.FromResult(authorizationResult), default);

        Assert.Equal(patientId, writer.PatientIds.Single());
        Assert.Equal(AuditOutcome.Denied, writer.Outcomes.Single());
    }

    [Fact]
    public async Task CommandPipelineSelectsPatientDatabaseTransaction()
    {
        var transaction = new RecordingUnitOfWork();
        var identifier = ReserveNumber.Create("199001010018").Value!;
        var patient = JournalPatient.Create(Guid.NewGuid(), identifier, "Test", "Patient",
            new DateOnly(1990, 1, 1), DateTimeOffset.UtcNow, "tester").Value!;
        var behavior = new TransactionBehavior<CreateJournalEntityCommand<JournalPatient>,
            Result<JournalPatient>>(transaction);

        var result = await behavior.Handle(new CreateJournalEntityCommand<JournalPatient>(patient),
            _ => Task.FromResult(Result<JournalPatient>.Success(patient)), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(JournalDatabase.Patient, transaction.Database);
    }

    [Fact]
    public async Task RegisteredMediatRPipelineResolvesPatientQuery()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(_fixture.PatientOptions);
        services.AddSingleton(_fixture.ClinicOptions);
        services.AddScoped<PatientDbContext>();
        services.AddScoped<JournalClinicDbContext>();
        services.AddScoped<IJournalUserContext, TestUserContext>();
        services.AddScoped<IJournalPatientStore, JournalPatientStore>();
        services.AddScoped(typeof(IRepository<>), typeof(JournalRepository<>));
        services.AddScoped<IJournalUnitOfWork, JournalUnitOfWork>();
        services.AddScoped<IPatientAccessAuditWriter, RecordingAuditWriter>();
        services.AddJournalApplication();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await using var scope = provider.CreateAsyncScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var auditWriter = (RecordingAuditWriter)scope.ServiceProvider
            .GetRequiredService<IPatientAccessAuditWriter>();
        var genericHandler = scope.ServiceProvider.GetRequiredService<
            IRequestHandler<CreateJournalEntityCommand<JournalPatient>, Result<JournalPatient>>>();
        var updateHandler = scope.ServiceProvider.GetRequiredService<
            IRequestHandler<UpdateJournalEntityCommand<Allergy>, Result<Allergy>>>();
        var getHandler = scope.ServiceProvider.GetRequiredService<
            IRequestHandler<GetJournalEntityByIdQuery<JournalPatient>, Result<JournalPatient>>>();
        var listHandler = scope.ServiceProvider.GetRequiredService<
            IRequestHandler<ListJournalEntitiesQuery<JournalPatient>, Result<PagedResult<JournalPatient>>>>();

        Assert.IsType<CreateJournalEntityHandler<JournalPatient>>(genericHandler);
        Assert.IsType<UpdateJournalEntityHandler<Allergy>>(updateHandler);
        Assert.IsType<GetJournalEntityByIdHandler<JournalPatient>>(getHandler);
        Assert.IsType<ListJournalEntitiesHandler<JournalPatient>>(listHandler);
        var result = await mediator.Send(new ListJournalPatientsQuery(PageSize: 1));

        Assert.True(result.IsSuccess);
        Assert.Single(result.Value!.Items);
        Assert.Equal(9, result.Value.TotalCount);
        Assert.Single(auditWriter.PatientIds);
    }

    private static TimelineQueryHandler CreateTimelineHandler(
        PatientDbContext patientDb, JournalClinicDbContext clinicDb) =>
        new(
            new JournalRepository<Visit>(patientDb, clinicDb),
            new JournalRepository<Diagnosis>(patientDb, clinicDb),
            new JournalRepository<Medication>(patientDb, clinicDb),
            new JournalRepository<Allergy>(patientDb, clinicDb),
            new JournalRepository<Measurement>(patientDb, clinicDb),
            new JournalRepository<JournalEntry>(patientDb, clinicDb));

    private static IMapper CreateMapper()
    {
        var configuration = new MapperConfiguration(
            expression => expression.AddProfile<JournalPatientMappingProfile>(),
            NullLoggerFactory.Instance);
        return configuration.CreateMapper();
    }

    private sealed class TestUserContext(
        bool isAuthenticated = true,
        IReadOnlySet<string>? roles = null) : IJournalUserContext
    {
        public bool IsAuthenticated { get; } = isAuthenticated;
        public string UserId => "tester";
        public IReadOnlySet<string> Roles { get; } =
            roles ?? new HashSet<string>([JournalRoles.Practitioner, JournalRoles.Admin]);
    }

    private sealed class RecordingAuditWriter : IPatientAccessAuditWriter
    {
        public List<Guid> PatientIds { get; } = [];
        public List<AuditOutcome> Outcomes { get; } = [];

        public Task WriteAsync(Guid patientId, string requestName, AuditOutcome outcome,
            CancellationToken cancellationToken)
        {
            PatientIds.Add(patientId);
            Outcomes.Add(outcome);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingUnitOfWork : IJournalUnitOfWork
    {
        public JournalDatabase? Database { get; private set; }
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public async Task<T> InTransactionAsync<T>(
            JournalDatabase database, Func<CancellationToken, Task<T>> operation,
            CancellationToken cancellationToken)
        {
            Database = database;
            return await operation(cancellationToken);
        }
    }
}


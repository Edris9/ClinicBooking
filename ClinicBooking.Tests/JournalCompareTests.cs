using System.Net;
using Bunit;
using ClinicBooking.Application.Journal;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Domain.Journal;
using ClinicBooking.Infrastructure.Journal;
using ClinicBooking.Infrastructure.Journal.Application;
using ClinicBooking.SharedKernel;
using ClinicBooking.Web.Features.ChangeProposalIngest;
using ClinicBooking.Web.Features.Compare;
using ClinicBooking.Web.Features.PatientSelection;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Services;
using Xunit;
using JournalClinicDbContext = ClinicBooking.Infrastructure.Journal.ClinicDbContext;

public sealed class JournalCompareTests
{
    [Fact]
    public async Task DiffBuilderHasDescriptorCoverageForEveryJournalEntity()
    {
        var services = BuildEmptyServices();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var registry = scope.ServiceProvider.GetRequiredService<IProposalEntityDescriptorRegistry>();
        var builder = scope.ServiceProvider.GetRequiredService<IProposalDiffBuilder>();
        var proposal = ChangeProposal.Create(Guid.NewGuid(), Guid.NewGuid(),
            ChangeProposalSource.Fake, DateTimeOffset.UtcNow, "test", true).Value!;
        foreach (var descriptor in registry.All)
        {
            var field = descriptor.Fields.First();
            var item = ProposedChange.Create(Guid.NewGuid(), descriptor.Key,
                ProposedChangeOperation.Create, null,
                new Dictionary<string, string?> { [field.Name] = "new" }, 1m, "source").Value!;
            proposal.AddItem(item);
        }

        var result = await builder.BuildAsync(proposal, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            new[]
            {
                JournalEntityNames.Diagnosis,
                JournalEntityNames.Medication,
                JournalEntityNames.Allergy,
                JournalEntityNames.Measurement,
                JournalEntityNames.Visit,
                JournalEntityNames.Dictation,
                JournalEntityNames.Vaccination,
                JournalEntityNames.Procedure,
                JournalEntityNames.Referral,
                JournalEntityNames.Document
            }.Order(),
            registry.All.Select(descriptor => descriptor.Key).Order());
        Assert.Equal(registry.All.Count, result.Value!.Count);
        Assert.All(result.Value, change => Assert.Equal(ChangeKind.Added, change.ChangeKind));
    }

    [Fact]
    public async Task EndpointRejectsMissingKeyAndNonLoopback()
    {
        var source = new Mock<IProposalSource>();
        var request = ValidRequest();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ai:IngestKey"] = "secret"
            }).Build();
        var noKeyContext = Context(IPAddress.Loopback);
        var noKey = await ChangeProposalIngestEndpoints.SubmitAsync(
            noKeyContext, request, source.Object, configuration, default);

        var remoteContext = Context(IPAddress.Parse("192.0.2.10"));
        remoteContext.Request.Headers[ChangeProposalIngestEndpoints.ApiKeyHeader] = "secret";
        var remote = await ChangeProposalIngestEndpoints.SubmitAsync(
            remoteContext, request, source.Object, configuration, default);

        Assert.IsType<UnauthorizedHttpResult>(noKey.Result);
        Assert.IsType<ForbidHttpResult>(remote.Result);
        source.Verify(instance => instance.SubmitAsync(
            It.IsAny<SubmitChangeProposalCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DiffBuilderMarksChangedOldValueAsConflict()
    {
        var descriptor = new Mock<IProposalEntityDescriptor>();
        descriptor.SetupGet(instance => instance.Key).Returns(JournalEntityNames.Medication);
        descriptor.SetupGet(instance => instance.Fields).Returns(
            [new ProposalFieldDescriptor(ProposalFieldNames.Strength, "Styrka")]);
        descriptor.Setup(instance => instance.GetFieldsAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, string?>
            {
                [ProposalFieldNames.Strength] = "Current"
            });
        var registry = new Mock<IProposalEntityDescriptorRegistry>();
        registry.Setup(instance => instance.Find(JournalEntityNames.Medication))
            .Returns(descriptor.Object);
        var proposal = ProposalWithStrengthChange();
        proposal.Items[0].CaptureBaseline(new Dictionary<string, string?>
        {
            [ProposalFieldNames.Strength] = "Baseline"
        });

        var result = await new ProposalDiffBuilder(registry.Object)
            .BuildAsync(proposal, default);

        Assert.True(result.IsSuccess);
        Assert.True(result.Value![0].HasConflict);
        Assert.Equal("Current", result.Value[0].OldValue);
    }

    [Fact]
    public async Task AcceptDoesNotExecuteRejectedRows()
    {
        var proposal = ProposalWithStrengthChange();
        var repository = new Mock<IRepository<ChangeProposal>>();
        repository.Setup(instance => instance.GetByIdAsync(
                proposal.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(proposal);
        var executor = new Mock<IProposedChangeExecutor>();
        var diff = new Mock<IProposalDiffBuilder>();
        diff.Setup(instance => instance.BuildAsync(proposal, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<IReadOnlyList<FieldChange>>.Success(
            [
                new FieldChange(proposal.Items[0].Id, JournalEntityNames.Medication,
                    proposal.Items[0].TargetId, ProposalFieldNames.Strength, "Styrka",
                    "100 mg", "112,5 mg", ChangeKind.Changed, 1m, "source")
            ]));
        var handler = new AcceptChangeProposalHandler(
            repository.Object, executor.Object, Mock.Of<IJournalUnitOfWork>(),
            new CompareTestUser(), TimeProvider.System, diff.Object,
            Mock.Of<IProposalEntityDescriptorRegistry>());

        var result = await handler.Handle(new AcceptChangeProposalCommand(
            proposal.Id,
            [
                new ProposalFieldDecision(proposal.Items[0].Id,
                    ProposalFieldNames.Strength, FieldReviewDecision.Reject)
            ]), default);

        Assert.True(result.IsSuccess);
        executor.Verify(instance => instance.ExecuteAsync(
            It.IsAny<ChangeProposal>(), It.IsAny<ProposedChange>(),
            It.IsAny<IReadOnlyDictionary<string, string?>>(),
            It.IsAny<CancellationToken>()), Times.Never);
        Assert.Contains(ProposalFieldNames.Strength, proposal.Items[0].RejectedFields);
    }

    [Fact]
    public void ProposalReviewShowsWaitingState()
    {
        using var context = new TestContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddMudServices();
        var mediator = new Mock<IMediator>();
        mediator.Setup(instance => instance.Send(
                It.IsAny<ListJournalEntitiesQuery<ChangeProposal>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<PagedResult<ChangeProposal>>.Success(
                new PagedResult<ChangeProposal>([], 1, 100, 0)));
        context.Services.AddSingleton(mediator.Object);
        context.Services.AddSingleton(Mock.Of<IProposalDiffBuilder>());
        context.Services.AddSingleton(Mock.Of<IProposalEntityDescriptorRegistry>());
        context.Services.AddSingleton(new SelectedPatientState());

        var cut = context.RenderComponent<ProposalReview>(
            parameters => parameters.Add(component => component.PatientId, Guid.NewGuid()));

        Assert.Contains("Väntar på förslag", cut.Markup);
    }

    private static ChangeProposalIngestRequest ValidRequest() => new()
    {
        PatientId = Guid.NewGuid(),
        Source = ChangeProposalSource.Fake,
        Items =
        [
            new ChangeProposalIngestItem
            {
                TargetEntity = JournalEntityNames.Dictation,
                Operation = ProposedChangeOperation.Create,
                Fields = new Dictionary<string, string?>
                {
                    [ProposalFieldNames.RawText] = "source",
                    [ProposalFieldNames.EditedText] = "proposal",
                    [ProposalFieldNames.Language] = "sv",
                    [ProposalFieldNames.Model] = "fake",
                    [ProposalFieldNames.ModelVersion] = "1"
                },
                SourceText = "source"
            }
        ]
    };

    private static ChangeProposal ProposalWithStrengthChange()
    {
        var proposal = ChangeProposal.Create(Guid.NewGuid(), Guid.NewGuid(),
            ChangeProposalSource.Fake, DateTimeOffset.UtcNow, "test", true).Value!;
        var change = ProposedChange.Create(Guid.NewGuid(), JournalEntityNames.Medication,
            ProposedChangeOperation.Replace, Guid.NewGuid(),
            new Dictionary<string, string?>
            {
                [ProposalFieldNames.Strength] = "112,5 mg"
            }, 1m, "source").Value!;
        proposal.AddItem(change);
        return proposal;
    }

    private static DefaultHttpContext Context(IPAddress address)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = address;
        return context;
    }

    private static ServiceCollection BuildEmptyServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(new DbContextOptionsBuilder<PatientDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        services.AddSingleton(new DbContextOptionsBuilder<JournalClinicDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        services.AddScoped<PatientDbContext>();
        services.AddScoped<JournalClinicDbContext>();
        services.AddScoped<IJournalUserContext, CompareTestUser>();
        services.AddScoped(typeof(IRepository<>), typeof(JournalRepository<>));
        services.AddScoped<IJournalUnitOfWork, JournalUnitOfWork>();
        services.AddScoped<IJournalPatientStore, JournalPatientStore>();
        services.AddScoped<IPatientAccessAuditWriter, CompareAuditWriter>();
        services.AddJournalApplication();
        return services;
    }

    private sealed class CompareTestUser : IJournalUserContext
    {
        public bool IsAuthenticated => true;
        public string UserId => "compare-test";
        public IReadOnlySet<string> Roles { get; } =
            new HashSet<string>([JournalRoles.Practitioner, JournalRoles.Admin]);
    }

    private sealed class CompareAuditWriter : IPatientAccessAuditWriter
    {
        public Task WriteAsync(Guid patientId, string requestName, AuditOutcome outcome,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

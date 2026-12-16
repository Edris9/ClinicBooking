using Bunit;
using ClinicBooking.Application.Journal.Patients;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using ClinicBooking.Web.Features.Dictation;
using ClinicBooking.Web.Features.Journal;
using ClinicBooking.Web.Features.PatientSelection;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Services;
using Xunit;

public sealed class DictationComponentTests : IDisposable
{
    private readonly Bunit.TestContext _context = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IConversationSession> _conversation = new();
    private readonly SelectedPatientState _patientState = new();

    public DictationComponentTests()
    {
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddMudServices();
        _context.Services.AddSingleton(_mediator.Object);
        _context.Services.AddSingleton(_conversation.Object);
        _context.Services.AddSingleton(_patientState);
        _context.Services.AddSingleton<IJournalDescriptorRegistry>(
            new JournalDescriptorRegistry());
    }

    [Fact]
    public void StartConversationIsDisabledWithoutPatient()
    {
        var cut = _context.RenderComponent<DictationOverview>();

        var start = cut.FindAll("button")
            .Single(button => button.TextContent.Contains("Starta samtal"));

        Assert.True(start.HasAttribute("disabled"));
    }

    [Fact]
    public async Task StartConversationIsEnabledForSelectedPatientAndInvokesSession()
    {
        var patient = CreatePatient();
        _patientState.Select(patient);
        _mediator.Setup(instance => instance.Send(
                It.IsAny<ListJournalEntitiesQuery<Allergy>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<PagedResult<Allergy>>.Success(
                new PagedResult<Allergy>([], 1, 100, 0)));
        var cut = _context.RenderComponent<DictationOverview>();
        var start = cut.FindAll("button")
            .Single(button => button.TextContent.Contains("Starta samtal"));

        Assert.False(start.HasAttribute("disabled"));
        await start.ClickAsync(new MouseEventArgs());

        _conversation.Verify(
            instance => instance.StartAsync(patient.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void SelectedPatientViewDoesNotRenderCrudActions()
    {
        _patientState.Select(CreatePatient());
        _mediator.Setup(instance => instance.Send(
                It.IsAny<ListJournalEntitiesQuery<Allergy>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<PagedResult<Allergy>>.Success(
                new PagedResult<Allergy>([], 1, 100, 0)));

        var cut = _context.RenderComponent<DictationOverview>();
        var buttonTexts = cut.FindAll("button")
            .Select(button => button.TextContent.Trim())
            .ToArray();

        Assert.DoesNotContain(buttonTexts, text => text is "Ny" or "Ändra" or "Ta bort");
        Assert.DoesNotContain(cut.FindAll("button"), button =>
            button.GetAttribute("aria-label") is "Ändra" or "Ta bort");
    }

    public void Dispose() => _context.Dispose();

    private static JournalPatientDetails CreatePatient() =>
        new(Guid.NewGuid(), "Ada", "Lovelace", "20000101-XXXX",
            new DateOnly(1990, 1, 1), true, false, Guid.NewGuid());
}

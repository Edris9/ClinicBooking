using Bunit;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Application.Journal.Patients;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using ClinicBooking.Web.Features.Journal;
using ClinicBooking.Web.Features.PatientSelection;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

public sealed class JournalComponentTests : IDisposable
{
    private readonly Bunit.TestContext _context = new();

    public JournalComponentTests()
    {
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddMudServices();
    }

    [Fact]
    public void DataTableRendersJournalColumnsAndRows()
    {
        var allergy = Allergy.Create(Guid.NewGuid(), null, "Penicillin", null, "Urtikaria",
            "Allvarlig", AllergyStatus.Active, new DateOnly(2025, 1, 1),
            DateTimeOffset.UtcNow, "tester").Value!;

        var cut = _context.RenderComponent<DataTable<Allergy>>(parameters => parameters
            .Add(component => component.Items, [allergy])
            .Add(component => component.Columns,
                [new EntityColumn<Allergy>("Substans", item => item.Substance)]));

        Assert.Contains("Substans", cut.Markup);
        Assert.Contains("Penicillin", cut.Markup);
    }

    [Fact]
    public async Task EntityDialogSubmitsFormValues()
    {
        var descriptor = new JournalDescriptorRegistry().All.OfType<EntityDescriptor<Allergy>>().Single();
        IReadOnlyDictionary<string, string>? saved = null;
        var cut = _context.RenderComponent<EntityDialog<Allergy>>(parameters => parameters
            .Add(component => component.Open, true)
            .Add(component => component.Descriptor, descriptor)
            .Add(component => component.Saved, EventCallback.Factory.Create<IReadOnlyDictionary<string, string>>(
                this, values => saved = values)));

        var inputs = cut.FindAll("input");
        for (var index = 0; index < inputs.Count && index < descriptor.Fields.Count; index++)
        {
            inputs[index].Change(index == 3 ? "2025-01-01" : $"value-{index}");
        }
        await cut.FindAll("button").Single(button => button.TextContent.Contains("Spara"))
            .ClickAsync(new MouseEventArgs());

        Assert.NotNull(saved);
        Assert.Equal(descriptor.Fields.Count, saved!.Count);
    }

    [Fact]
    public async Task PatientPickerLoadsSeededPatientsAndUpdatesSelectedState()
    {
        var patients = Enumerable.Range(1, 10)
            .Select(index => new JournalPatientSummary(
                Guid.NewGuid(), $"Förnamn{index}", $"Efternamn{index}",
                $"2000010{index}-XXXX", true, Guid.NewGuid()))
            .ToArray();
        var detail = new JournalPatientDetails(
            patients[0].Id, patients[0].FirstName, patients[0].LastName,
            patients[0].MaskedIdentifier, new DateOnly(2000, 1, 1), true, true, patients[0].ClinicId);
        var mediator = new Mock<IMediator>();
        mediator.Setup(instance => instance.Send(It.IsAny<ListJournalPatientsQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<PagedResult<JournalPatientSummary>>.Success(
                new PagedResult<JournalPatientSummary>(patients, 1, 100, patients.Length)));
        mediator.Setup(instance => instance.Send(It.IsAny<GetJournalPatientByIdQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<JournalPatientDetails>.Success(detail));
        var state = new SelectedPatientState();
        _context.Services.AddSingleton(mediator.Object);
        _context.Services.AddSingleton(state);

        var cut = _context.RenderComponent<PatientPicker>();
        await cut.InvokeAsync(() => Task.Delay(10));
        cut.FindAll(".mud-list-item").First().Click();

        Assert.Same(detail, state.Selected);
        Assert.Equal(10, cut.FindAll(".mud-list-item").Count);
    }

    public void Dispose() => _context.Dispose();
}


using ClinicBooking.Application.Journal.Records;
using ClinicBooking.SharedKernel;
using ClinicBooking.Web.Features.Journal;
using MediatR;
using Microsoft.AspNetCore.Components;

namespace ClinicBooking.Web.Features.Dictation;

public sealed partial class DictationJournalGrid<TEntity> : ComponentBase
    where TEntity : Entity<Guid>
{
    [Inject] public IMediator Mediator { get; set; } = null!;

    [Parameter, EditorRequired] public EntityDescriptor<TEntity> Descriptor { get; set; } = null!;
    [Parameter, EditorRequired] public Guid PatientId { get; set; }
    [Parameter] public bool IncludeHistory { get; set; }

    private List<TEntity> Items { get; } = [];
    private bool Loading { get; set; }
    private string? Error { get; set; }
    private Guid? _loadedPatientId;
    private bool? _loadedIncludeHistory;

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedPatientId == PatientId && _loadedIncludeHistory == IncludeHistory)
        {
            return;
        }

        Loading = true;
        Error = null;
        var result = await Mediator.Send(
            new ListJournalEntitiesQuery<TEntity>(PatientId, IncludeHistory, 1, 100));
        if (result is null || result.IsFailure || result.Value is null)
        {
            Error = result?.Error?.Message ?? "Journalposterna kunde inte hämtas.";
            Items.Clear();
        }
        else
        {
            Items.Clear();
            Items.AddRange(result.Value.Items);
            _loadedPatientId = PatientId;
            _loadedIncludeHistory = IncludeHistory;
        }

        Loading = false;
    }
}

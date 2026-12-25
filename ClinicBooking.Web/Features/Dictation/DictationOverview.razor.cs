using System.Net.Http.Json;
using ClinicBooking.Application.Journal.Patients;
using ClinicBooking.Application.Journal.Records;
using ClinicBooking.Domain.Journal;
using ClinicBooking.SharedKernel;
using ClinicBooking.Web.Features.Journal;
using ClinicBooking.Web.Features.PatientSelection;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace ClinicBooking.Web.Features.Dictation;

public sealed partial class DictationOverview : ComponentBase, IDisposable
{
    [Inject] public IJournalDescriptorRegistry Registry { get; set; } = null!;
    [Inject] public SelectedPatientState PatientState { get; set; } = null!;
    [Inject] public IMediator Mediator { get; set; } = null!;
    [Inject] public IConversationSession ConversationSession { get; set; } = null!;
    [Inject] public IHttpClientFactory HttpClientFactory { get; set; } = null!;
    private string? _originalText;
    private string? _adjustedText;
    private string? _textAdjustmentError;
    private bool _isAdjustingText;
    private bool ShowPatientPicker { get; set; }
    private bool IncludeHistory { get; set; }
    private string? Error { get; set; }
    private List<Allergy> BannerAllergies { get; } = [];
    private HashSet<string> ExpandedSections { get; } = [];

    protected override async Task OnInitializedAsync()
    {
        PatientState.Changed += PatientChanged;
        await LoadBannerAllergiesAsync();
    }

    private void OpenPatientPicker() => ShowPatientPicker = true;

    private Task PatientSelectedAsync(JournalPatientDetails _)
    {
        ShowPatientPicker = false;
        return Task.CompletedTask;
    }

    private void PatientChanged() =>
        _ = InvokeAsync(async () =>
        {
            ExpandedSections.Clear();
            await LoadBannerAllergiesAsync();
            StateHasChanged();
        });

    private async Task LoadBannerAllergiesAsync()
    {
        BannerAllergies.Clear();
        Error = null;
        if (PatientState.Selected is not { } patient)
        {
            return;
        }

        var result = await Mediator.Send(
            new ListJournalEntitiesQuery<Allergy>(patient.Id, false, 1, 100));
        if (result is null || result.IsFailure || result.Value is null)
        {
            Error = result?.Error?.Message ?? "Allergier kunde inte hämtas.";
            return;
        }

        BannerAllergies.AddRange(result.Value.Items);
    }

    private Task StartConversationAsync() =>
        ConversationSession.StartAsync(PatientState.Selected!.Id);

    private Task HistoryChangedAsync(bool value)
    {
        IncludeHistory = value;
        return Task.CompletedTask;
    }

    private async Task UploadTestDataAsync(IBrowserFile file)
    {
        if (file is null)
            return;

        long maxFileSize = 1024 * 1024 * 5; // 5 MB
        using var stream = file.OpenReadStream(maxFileSize);
        using var reader = new StreamReader(stream);

        _originalText = await reader.ReadToEndAsync();
        _adjustedText = _originalText;
        _textAdjustmentError = null;
        _isAdjustingText = true;
        await InvokeAsync(StateHasChanged);

        try
        {
            using var response = await HttpClientFactory
                .CreateClient("BookingApi")
                .PostAsJsonAsync("/api/text/adjust", _originalText);
            response.EnsureSuccessStatusCode();

            using var jsonDoc = await System.Text.Json.JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var root = jsonDoc.RootElement;
            var content = root.TryGetProperty("text", out var textElement)
                ? textElement.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(content))
                throw new InvalidOperationException("Tomt svar från modellen.");
            _adjustedText = content.Trim();
        }
        catch (HttpRequestException)
        {
            _textAdjustmentError = "Textjusteringen misslyckades. Originaltexten visas.";
        }
        catch (TaskCanceledException)
        {
            _textAdjustmentError = "Textjusteringen tog för lång tid. Originaltexten visas.";
        }
        catch (System.Text.Json.JsonException)
        {
            _textAdjustmentError = "Textjusteringen returnerade ett ogiltigt svar. Originaltexten visas.";
        }
        catch (InvalidOperationException)
        {
            _textAdjustmentError = "Textjusteringen returnerade ingen text. Originaltexten visas.";
        }
        finally
        {
            _isAdjustingText = false;
        }
    }

    private void ToggleSection(string key)
    {
        if (!ExpandedSections.Add(key))
        {
            ExpandedSections.Remove(key);
        }
    }

    private static Type ReadOnlyGridType(IEntityDescriptor descriptor) =>
        typeof(DictationJournalGrid<>).MakeGenericType(descriptor.EntityType);

    private Dictionary<string, object?> GridParameters(IEntityDescriptor descriptor) =>
        new()
        {
            [nameof(DictationJournalGrid<Allergy>.Descriptor)] = descriptor,
            [nameof(DictationJournalGrid<Allergy>.PatientId)] = PatientState.Selected!.Id,
            [nameof(DictationJournalGrid<Allergy>.IncludeHistory)] = IncludeHistory
        };

    public void Dispose() => PatientState.Changed -= PatientChanged;
}

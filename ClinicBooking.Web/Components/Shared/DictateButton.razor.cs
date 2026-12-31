using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ClinicBooking.Web.Components.Shared;

public sealed partial class DictateButton : IAsyncDisposable
{
    private const string SttServiceUrlConfigurationKey = "Stt:ServiceUrl";
    private IJSObjectReference? _module;
    private readonly Guid _recordingId = Guid.NewGuid();
    private IReadOnlyList<MicrophoneOption> _microphones = [];
    private string? _selectedMicrophone;
    private string? _status;
    private string? _error;
    private bool _isRecording;
    private bool _isProcessing;

    [Inject] public IJSRuntime JavaScript { get; set; } = null!;
    [Inject] public IConfiguration Configuration { get; set; } = null!;

    [Parameter] public string? Value { get; set; }
    [Parameter] public EventCallback<string?> ValueChanged { get; set; }
    [Parameter, EditorRequired] public string TargetId { get; set; } = string.Empty;
    [Parameter] public string? SttUrl { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            _module = await JavaScript.InvokeAsync<IJSObjectReference>(
                "import",
                "./js/dictate-button.js");
            var microphones = await _module.InvokeAsync<MicrophoneOption[]>(
                "enumerateInputDevices");
            if (microphones is null)
            {
                throw new InvalidOperationException("Mikrofonlistan kunde inte hämtas.");
            }

            _microphones = microphones;
            _selectedMicrophone = _microphones.FirstOrDefault()?.DeviceId;
            StateHasChanged();
        }
        catch (JSException exception)
        {
            SetError(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            SetError(exception.Message);
        }
    }

    private async Task ToggleRecordingAsync()
    {
        if (_isRecording)
        {
            await StopAndTranscribeAsync();
            return;
        }

        if (_module is null)
        {
            SetError("Mikrofonfunktionen kunde inte startas.");
            return;
        }

        _error = null;
        _status = null;
        try
        {
            await _module.InvokeVoidAsync(
                "startRecording",
                _recordingId,
                _selectedMicrophone);
            _isRecording = true;
            _status = "Spelar in";
            var microphones = await _module.InvokeAsync<MicrophoneOption[]>(
                "enumerateInputDevices");
            if (microphones is null)
            {
                throw new InvalidOperationException("Mikrofonlistan kunde inte hämtas.");
            }

            _microphones = microphones;
        }
        catch (JSException exception)
        {
            if (_isRecording)
            {
                await CancelRecordingAsync();
                _isRecording = false;
            }

            SetError(exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            if (_isRecording)
            {
                await CancelRecordingAsync();
                _isRecording = false;
            }

            SetError(exception.Message);
        }
    }

    private async Task StopAndTranscribeAsync()
    {
        if (_module is null)
        {
            SetError("Mikrofonfunktionen kunde inte startas.");
            return;
        }

        _isRecording = false;
        _isProcessing = true;
        _error = null;
        _status = "Bearbetar";
        try
        {
            var sttUrl = SttUrl ?? Configuration[SttServiceUrlConfigurationKey];
            if (string.IsNullOrWhiteSpace(sttUrl))
            {
                throw new InvalidOperationException(
                    "STT-adressen saknas i konfigurationen.");
            }

            var text = await _module.InvokeAsync<string>(
                "stopAndTranscribe",
                _recordingId,
                sttUrl);
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new InvalidOperationException(
                    "STT-tjänsten returnerade ingen text.");
            }

            var updatedValue = await _module.InvokeAsync<string>(
                "insertText",
                TargetId,
                Value ?? string.Empty,
                text.Trim());
            await ValueChanged.InvokeAsync(updatedValue);
            _status = "Klart";
        }
        catch (JSException exception)
        {
            await CancelRecordingAsync();
            SetError(exception.Message);
        }
        catch (TaskCanceledException)
        {
            await CancelRecordingAsync();
            SetError("STT-tjänsten tog för lång tid. Försök igen.");
        }
        catch (InvalidOperationException exception)
        {
            await CancelRecordingAsync();
            SetError(exception.Message);
        }
        finally
        {
            _isProcessing = false;
        }
    }

    private void SetError(string message)
    {
        _error = message;
        _status = "Fel";
    }

    private async Task CancelRecordingAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("cancelRecording", _recordingId);
        }
        catch (JSDisconnectedException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("cancelRecording", _recordingId);
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
    }

    public sealed record MicrophoneOption(string DeviceId, string Label);
}

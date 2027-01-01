using Bunit;
using ClinicBooking.Web.Components.Shared;
using ClinicBooking.Stt.Button;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using MudBlazor.Services;
using Xunit;

public sealed class DictationComponentTests : IDisposable
{
    private readonly Bunit.TestContext _context = new();
    private readonly Bunit.BunitJSModuleInterop _module;

    public DictationComponentTests()
    {
        _context.JSInterop.Mode = JSRuntimeMode.Loose;
        _context.Services.AddMudServices();
        _context.Services.AddSttClient("http://127.0.0.1:5050");
        _module = _context.JSInterop.SetupModule(
            "./_content/ClinicBooking.Stt.Button/js/dictate-button.js");
        _module.SetupVoid("startRecording");
    }

    [Fact]
    public async Task DictationTextIsSentToTheBoundField()
    {
        string? updatedText = null;
        _module.Setup<string>("stopAndTranscribe", _ => true)
            .SetResult("Dikterad text.");

        var cut = _context.RenderComponent<DictateButton>(parameters => parameters
            .Add(component => component.TargetId, "dictation-text")
            .Add(component => component.Value, "Befintlig text.")
            .Add(component => component.ValueChanged,
                EventCallback.Factory.Create<string?>(
                    this,
                    value => updatedText = value)));

        await cut.Find("button").ClickAsync(new MouseEventArgs());
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        Assert.True(
            updatedText == "Befintlig text. Dikterad text.",
            $"Bound value: {updatedText ?? "<null>"}; UI: {cut.Markup}");
        Assert.Contains("Klart", cut.Markup);
    }

    [Fact]
    public async Task UnavailableSttServiceIsShownInTheComponent()
    {
        _module.Setup<string>("stopAndTranscribe", _ => true)
            .SetException(new JSException(
                "STT-tjänsten kunde inte nås. Kontrollera att den körs."));

        var cut = _context.RenderComponent<DictateButton>(parameters => parameters
            .Add(component => component.TargetId, "dictation-text"));

        await cut.Find("button").ClickAsync(new MouseEventArgs());
        await cut.Find("button").ClickAsync(new MouseEventArgs());

        Assert.True(
            cut.Markup.Contains("STT-tjänsten kunde inte nås", StringComparison.Ordinal),
            cut.Markup);
        Assert.Contains("role=\"alert\"", cut.Markup);
    }

    public void Dispose() => _context.Dispose();

}

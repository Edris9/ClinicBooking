using ClinicBooking.Stt.Button;
using ClinicBooking.Stt.Samples;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();
builder.Services.AddSttClient(
    builder.Configuration["Stt:ServiceUrl"] ?? "http://127.0.0.1:5050",
    builder.Configuration["Stt:ApiKey"]);

var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.Run();

public partial class Program { }

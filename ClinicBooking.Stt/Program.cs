using System.Net;
using ClinicBooking.Stt;

var builder = WebApplication.CreateBuilder(args);
var sttOptions = builder.Configuration.GetSection(SttOptions.SectionName)
    .Get<SttOptions>() ?? new SttOptions();

var listenAddress = new Uri(sttOptions.ListenUrl);
builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(IPAddress.Loopback, listenAddress.Port);
    options.Limits.MaxRequestBodySize =
        sttOptions.MaxFileBytes + SttOptions.MultipartOverheadBytes;
});
builder.Services.AddStt(builder.Configuration);

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors(SttOptions.CorsPolicy);
app.MapTranscriptionEndpoints();
app.Run();

public partial class Program { }

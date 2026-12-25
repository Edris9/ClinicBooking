using ClinicBooking.Application.Journal;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Infrastructure.Journal;
using ClinicBooking.Infrastructure.Journal.Seed;
using ClinicBooking.Infrastructure.Journal.Application;
using ClinicBooking.Application.Journal.Proposals;
using ClinicBooking.Ai;
using ClinicBooking.Web.Features.PatientSelection;
using ClinicBooking.Web.Features.Journal;
using ClinicBooking.Web.Features.ChangeProposalIngest;
using ClinicBooking.Web.Features.Dictation;
using Microsoft.EntityFrameworkCore;
using AutoMapper;
using MediatR;
using ClinicBooking.Infrastructure.Service;
using ClinicBooking.Application.Patients;
using ClinicBooking.Infrastructure.Patients;
using JournalClinicDbContext = ClinicBooking.Infrastructure.Journal.ClinicDbContext;
using BookingClinicDbContext = ClinicDbContext;
using ClinicBooking.Web.Components;
using ClinicBooking.Web;
using MudBlazor.Services;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddControllers();
builder.Services.AddMudServices();
builder.WebHost.UseUrls("http://127.0.0.1:5036");
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<JournalAuditActor>();
builder.Services.AddScoped<IJournalAuditActor>(services => services.GetRequiredService<JournalAuditActor>());
builder.Services.AddScoped<IJournalUserContext, JournalCurrentUser>();
builder.Services.AddScoped<JournalAuditInterceptor>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(JournalRepository<>));
builder.Services.AddScoped<IJournalPatientStore, JournalPatientStore>();
builder.Services.AddScoped<IJournalUnitOfWork, JournalUnitOfWork>();
builder.Services.AddScoped<IPatientAccessAuditWriter, PatientAccessAuditWriter>();
builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssembly(typeof(BookAppointmentHandler).Assembly);
    configuration.TypeEvaluator = type =>
        type.Namespace?.StartsWith(
            "ClinicBooking.Application.Journal",
            StringComparison.Ordinal) != true;
});
builder.Services.AddAutoMapper(configuration =>
    configuration.AddProfile<MappingProfile>());
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IBookingPatientSync, BookingPatientSync>();
builder.Services.AddScoped<IBookingPatientLookup, BookingPatientLookup>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddJournalApplication();
builder.Services.AddAi(builder.Configuration);
builder.Services.AddScoped<SelectedPatientState>();
builder.Services.AddScoped<IConversationSession, NoOpConversationSession>();
builder.Services.AddSingleton<IJournalDescriptorRegistry, JournalDescriptorRegistry>();
builder.Services.AddHttpClient<IFakeProposalSource, FakeProposalSource>(client =>
    client.BaseAddress = new Uri("http://127.0.0.1:5036"));
builder.Services.AddHttpClient("BookingApi", client =>
    client.BaseAddress = new Uri("http://127.0.0.1:5036"));
builder.Services.AddHttpClient<IEmailService, BrevoEmailService>();
builder.Services.AddHttpClient<TextAdjustService>(c =>
{
    c.BaseAddress = new Uri("http://localhost:11434");
    c.Timeout = TimeSpan.FromMinutes(5);
});

builder.Services.AddDbContext<BookingClinicDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

var sqlPassword = new ConfigurationBuilder().AddUserSecrets<Program>(optional: true)
    .Build()["Sql:Password"]
    ?? throw new InvalidOperationException("Sql:Password saknas i user-secrets.");

builder.Services.AddDbContext<PatientDbContext>((services, options) =>
{
    options.UseSqlServer(JournalSqlConnection.Build("PatientDB_v2", sqlPassword, builder.Environment.IsDevelopment()),
        sql => sql.MigrationsAssembly("ClinicBooking.Journal.Migrations"));
    options.AddInterceptors(services.GetRequiredService<JournalAuditInterceptor>());
});
builder.Services.AddDbContext<JournalClinicDbContext>((services, options) =>
{
    options.UseSqlServer(JournalSqlConnection.Build("ClinicDB_v2", sqlPassword, builder.Environment.IsDevelopment()),
        sql => sql.MigrationsAssembly("ClinicBooking.Journal.Migrations"));
    options.AddInterceptors(services.GetRequiredService<JournalAuditInterceptor>());
});
builder.Services.AddScoped<JournalSeedService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    scope.ServiceProvider.GetRequiredService<JournalAuditActor>().UseDevelopmentSeed();
    var patientDb = scope.ServiceProvider.GetRequiredService<PatientDbContext>();
    var clinicDb = scope.ServiceProvider.GetRequiredService<JournalClinicDbContext>();
    await patientDb.Database.MigrateAsync();
    await clinicDb.Database.MigrateAsync();
    var bookingDb = scope.ServiceProvider.GetRequiredService<BookingClinicDbContext>();
    await bookingDb.Database.MigrateAsync();
    var seedDirectory = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath,"..", "data"));
    await scope.ServiceProvider.GetRequiredService<JournalSeedService>().SeedAsync(seedDirectory);
}

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<IBookingPatientSync>()
        .ReconcileAsync(CancellationToken.None);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsync("Ett fel har inträffat.");
    }));
}

app.UseStaticFiles();
app.UseAntiforgery();
app.MapChangeProposalIngest();
app.MapControllers();
app.MapHealthChecks("/health/transcriber", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = registration => registration.Name == TranscriberHealthCheck.Name,
    ResponseWriter = async (context, report) =>
    {
        var result = report.Entries[TranscriberHealthCheck.Name];
        await context.Response.WriteAsJsonAsync(new
        {
            status = result.Status.ToString(),
            provider = result.Data["provider"],
            modelExists = result.Data["modelExists"]
        }, context.RequestAborted);
    }
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

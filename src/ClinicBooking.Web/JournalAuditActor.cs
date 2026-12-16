using System.Security.Claims;
using ClinicBooking.Infrastructure.Journal;
using ClinicBooking.Domain.Journal;

namespace ClinicBooking.Web;

internal sealed class JournalAuditActor(
    IHttpContextAccessor accessor,
    IHostEnvironment environment) : IJournalAuditActor
{
    private bool _isSeed;

    public string UserId
    {
        get
        {
            if (_isSeed)
            {
                return "seed-import";
            }

            if (environment.IsDevelopment() &&
                accessor.HttpContext?.User.Identity?.IsAuthenticated != true)
            {
                return DevelopmentJournalUser.Id;
            }

            var user = accessor.HttpContext?.User;
            var id = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user?.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(id))
            {
                throw new InvalidOperationException("En autentiserad journalanvändare krävs för ändringar.");
            }

            return id;
        }
    }

    public void UseDevelopmentSeed() => _isSeed = true;
}

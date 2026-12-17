using System.Security.Claims;
using ClinicBooking.Application.Journal.Common;
using ClinicBooking.Domain.Journal;

namespace ClinicBooking.Web;

internal sealed class JournalCurrentUser(
    IHttpContextAccessor accessor,
    IHostEnvironment environment) : IJournalUserContext
{
    private bool UseDevelopmentUser =>
        environment.IsDevelopment() && accessor.HttpContext?.User.Identity?.IsAuthenticated != true;

    public bool IsAuthenticated =>
        UseDevelopmentUser || accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public string UserId =>
        UseDevelopmentUser
            ? DevelopmentJournalUser.Id
            : accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";

    public IReadOnlySet<string> Roles =>
        UseDevelopmentUser
            ? new HashSet<string>([JournalRoles.Practitioner, JournalRoles.Admin],
                StringComparer.OrdinalIgnoreCase)
            : accessor.HttpContext?.User.FindAll(ClaimTypes.Role).Select(claim => claim.Value)
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
              ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
}

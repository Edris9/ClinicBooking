using ClinicBooking.SharedKernel;

namespace ClinicBooking.Application.Journal.Common;

public static class JournalErrors
{
    public static Error NotFound(string resource) =>
        new("Journal.NotFound", $"{resource} hittades inte.");

    public static readonly Error Forbidden =
        new("Journal.Forbidden", "Användaren saknar behörighet.");

    public static readonly Error Unauthenticated =
        new("Journal.Unauthenticated", "Autentisering krävs.");

    public static Error Validation(string message) =>
        new("Journal.Validation", message);
}


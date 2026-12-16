namespace ClinicBooking.Medicine.Ai;

internal static class TranscriptionModelPath
{
    public static bool Exists(string? path) =>
        !string.IsNullOrWhiteSpace(path) &&
        (File.Exists(path) || Directory.Exists(path));
}

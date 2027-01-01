namespace ClinicBooking.Stt;

/// <summary>Text and runtime metadata returned for a completed audio clip.</summary>
public sealed record TranscriptionResponse(string Text, long DurationMs, string Runtime);

/// <summary>Provider and model readiness without loading the transcription model.</summary>
public sealed record TranscriptionHealthResponse(
    string Provider,
    string ModelStatus,
    string Runtime);

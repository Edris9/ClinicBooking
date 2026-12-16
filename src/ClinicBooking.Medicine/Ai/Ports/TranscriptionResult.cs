namespace ClinicBooking.Medicine.Ai.Ports;

/// <summary>Represents completed transcription metadata and text.</summary>
/// <param name="Text">The transcribed text.</param>
/// <param name="Language">The language used for transcription.</param>
/// <param name="Model">The model or provider name.</param>
/// <param name="ModelVersion">The model or provider version.</param>
/// <param name="Duration">The audio duration.</param>
public sealed record TranscriptionResult(
    string Text,
    string Language,
    string Model,
    string ModelVersion,
    TimeSpan Duration);

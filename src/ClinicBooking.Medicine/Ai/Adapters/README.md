# Adapters

## Syfte
Implementera AI-portarna med utbytbara C#-adaptrar.

## Innehåll
- `FakeTranscriber` returnerar ett deterministiskt testresultat.
- `WhisperNetTranscriber` är ett skal som verifierar modellens sökväg.

## Hur den används
`AddMedicine` väljer adapter via `Transcription:Provider`.

## Beroenden
AI-portar, SharedKernel `Result` och konfigurationsoptions.

## Designbeslut
Whisper.net-biblioteket anropas inte och modellen laddas aldrig i detta steg.
`WhisperNetTranscriber` returnerar `Result.Failure` i stället för att kasta
för en saknad modell.

## Status
Modell och Whisper.net-anrop återstår.

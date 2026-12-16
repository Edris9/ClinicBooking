# ClinicBooking.Medicine

## Syfte
Tillhandahåller medicinska AI-portar och utbytbara C#-adaptrar.

## Innehåll
- `Ai/Ports/`: gränssnitt och transkriptionsresultat.
- `Ai/Adapters/`: Fake- och Whisper.net-skal.
- `Ai/TranscriptionOptions.cs`: provider- och modellkonfiguration.

## Hur den används
`AddMedicine(configuration)` väljer transcriber från `Transcription:Provider`.
Standardprovidern är `Fake`. Health checken `transcriber` rapporterar provider
och om den konfigurerade modellens sökväg finns utan att ladda modellen.

## Beroenden
Refererar Domain och SharedKernel samt ASP.NET Core för DI, options och health checks.

## Designbeslut
Inga ljudfiler laddas, lagras eller skickas vidare. Whisper.net-anrop,
extraktion, LLM, mikrofon och SignalR ingår inte i detta steg.

## Status
Modell och Whisper.net-anrop återstår.

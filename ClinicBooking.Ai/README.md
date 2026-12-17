# ClinicBooking.Ai

## Syfte
Samlar konfiguration och gemensam registrering för tal till text.

## Innehåll
`TranscriptionOptions`, providerkonstanter, modellstatus och health check.

## Hur den används
Backend konfigurerar `Transcription` och anropar `AddAi`. Providervalet
sker vid start; okända provider-värden stoppar starten med ett tydligt fel.

## Beroenden
ASP.NET Core DI, options, configuration och health checks.

## Designbeslut
All validering av modellstatus är lokal filsystemkontroll. Ingen modell laddas.

## Status
Modell och Whisper.net-anrop återstår.

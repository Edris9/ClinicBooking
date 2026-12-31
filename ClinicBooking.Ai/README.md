# ClinicBooking.Ai

## Syfte
Samlar konfiguration och gemensam registrering för tal till text.

## Innehåll
`TranscriptionOptions`, providerkonstanter, modellstatus och health check.

## Hur den används
STT-värden konfigurerar `Ai:Transcriber` (`Fake` eller `Whisper`) och
`Ai:Whisper:ModelPath` och anropar `AddAi`. Provider-valet sker vid start;
okända värden stoppar starten med ett tydligt fel.

## Beroenden
ASP.NET Core DI, options, configuration och health checks.

## Designbeslut
Modellstatus kontrolleras lokalt. Whisper.net laddar modellen först vid
transkribering och återanvänder den sedan.

## Status
Whisper.net med CUDA 12 före CPU-reserv är implementerat. GPU-körning kräver
CUDA Toolkit 12.4.1+ och Visual C++ 2022 x64 Redistributable på Windows.

# ClinicBooking.Stt.Api

## Syfte
Ta emot ett ljudklipp och returnera transkriberad text utan medicinsk tolkning.

## Innehåll
Minimal API, `ITranscriber`, Fake- och Whisper.net-adapter, ljudnormalisering,
hälsokontroll, Problem Details och OpenAPI-dokument.

## Hur den används
Kör `dotnet run --project ClinicBooking.Stt\Api\ClinicBooking.Stt.Api.csproj`.
API:t lyssnar på `Stt:ListenUrl` (standard `http://127.0.0.1:5050`) och har
`POST /v1/transcribe`, `GET /health` och `GET /openapi/v1.json`.

Fake är standard. Whisper väljs med `Stt:Transcriber=Whisper` och en lokal
`Stt:Whisper:ModelPath`. `Stt:ApiKey` är valfri; när den är satt krävs
`X-Api-Key` på transkriberingsanrop. `Stt:AllowedOrigin`,
`Stt:MaxFileBytes` och `Stt:MaxDurationSeconds` konfigurerar CORS och gränser.

## Beroenden
.NET 8, Whisper.net och NAudio. Inga andra ClinicBooking-projekt eller paket
för databas, journal, bokning, MediatR eller EF Core.

## Designbeslut
Multipart-ljud läses och bearbetas i minnet, utan tillfälliga ljudfiler.
Transkriberad text skrivs inte i loggar. API:t binder som standard endast till
loopback; fel returneras med tydliga HTTP-statusar och Problem Details.

## Status
Fake och Whisper.net, normalisering till 16 kHz mono PCM, CORS, API-nyckel,
storleks-/längdgränser, hälsa och OpenAPI är implementerade. Whisper
integrationsprov kräver Windows, ljudfil och lokal modell.

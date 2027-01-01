# ClinicBooking.Stt

## Syfte
Fristående tal-till-text utan koppling till patient, journal, bokning eller databas.

## Innehåll
- `Api/`: ASP.NET Core-tjänst med `POST /v1/transcribe` och `GET /health`.
- `Button/`: MudBlazor Razor-klassbibliotek och JS som statisk webbresurs.
- `Tests/`: API-, knapp-, Whisper- och arkitekturtester.
- `Samples/`: minimal MudBlazor-app som visar integrationen.

## Hur den används
API:t lyssnar som standard på `http://127.0.0.1:5050`. Health finns på
`/health` och OpenAPI-dokumentet på `/openapi/v1.json`. Fake är standard;
Whisper aktiveras med `Stt:Transcriber=Whisper` och
`Stt:Whisper:ModelPath=<lokal-modell>`.

Lägg till `ClinicBooking.Stt/Button/ClinicBooking.Stt.Button.csproj`, registrera
`builder.Services.AddMudServices()` och
`builder.Services.AddSttClient(url, apiKey?)`, och använd knappen intill
ett bundet fält:

```razor
<textarea @bind="_text" @bind:event="oninput"></textarea>
<DictateButton @bind-Value="_text" TargetId="transcript" />
```

### Integration i fyra steg
1. Referera `ClinicBooking.Stt.Button.csproj`.
2. Registrera MudBlazor och `AddSttClient("http://127.0.0.1:5050", apiKey?)`.
3. Lägg till `@using ClinicBooking.Web.Components.Shared`.
4. Lägg `<DictateButton @bind-Value="..." TargetId="..."/>` intill textfältet.

## Beroenden
- API: .NET 8, Whisper.net och NAudio.
- Button: .NET 8 och MudBlazor.
- API:t och knappen refererar inga ClinicBooking-domän-, applikations- eller
  infrastrukturprojekt.

## Designbeslut
API-adress, CORS-origin, API-nyckel, max filstorlek och max ljudlängd styrs av
`Stt`-konfigurationen. Standardgränserna är 25 MiB och 120 sekunder. API:t
accepterar en valfri `X-Api-Key`; ljud och normaliserat WAV hålls i minnet och
transkriberad text loggas inte. Texten läggs endast till det bundna fältet.
Webbläsarkoden använder `getUserMedia`, `MediaRecorder` och `fetch`.

## Status
Fake, Whisper.net, hälsa, CORS, API-nyckel, storleks-/längdgränser,
Problem Details och OpenAPI är implementerade. Safari och iOS har inte testats.

# ClinicBooking.Stt.Button

## Syfte
Återanvändbar MudBlazor-knapp som transkriberar tal till ett bundet textfält.

## Innehåll
`DictateButton`, `AddSttClient(url, apiKey?)` och
`wwwroot/js/dictate-button.js` som statisk webbresurs.

## Hur den används
Registrera `builder.Services.AddMudServices()` och
`builder.Services.AddSttClient("http://127.0.0.1:5050", apiKey?)`. Lägg till
`@using ClinicBooking.Web.Components.Shared` och bind knappen till fältet:

```razor
<DictateButton @bind-Value="_text" TargetId="transcript" />
```

JavaScript-modulen publiceras under
`_content/ClinicBooking.Stt.Button/js/dictate-button.js`.

## Beroenden
.NET 8, Blazor och MudBlazor. Projektet refererar inget annat
ClinicBooking-projekt.

## Designbeslut
Inspelning sker med `getUserMedia` och `MediaRecorder`; ljud skickas direkt med
`fetch`. Komponenten tolkar inte texten. API-adress och valfri API-nyckel
registreras via `AddSttClient`; fel visas i komponenten.

## Status
Används av ClinicBooking.Web och täcks av bUnit-tester. Safari och iOS har inte
testats.

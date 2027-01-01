# ClinicBooking.Stt.Samples

## Syfte
Visa den minsta fristående MudBlazor-integrationen med STT-knappen.

## Innehåll
En Blazor Server-sida med ett bundet textfält och `DictateButton`.

## Hur den används
Kör STT API separat och starta sedan:
`dotnet run --project ClinicBooking.Stt\Samples\ClinicBooking.Stt.Samples.csproj`.

### Integration i fyra steg
1. Referera `ClinicBooking.Stt.Button.csproj`.
2. Registrera `AddMudServices()` och `AddSttClient(url, apiKey?)`.
3. Importera knappens namespace.
4. Bind `<DictateButton @bind-Value="..." TargetId="..."/>` till textfältet.

## Beroenden
.NET 8, MudBlazor och ClinicBooking.Stt.Button.

## Designbeslut
Demot gör endast tal-till-text; ingen patient-, journal-, boknings- eller
databaslogik ingår.

## Status
Minimal körbar demo. Safari och iOS har inte testats.

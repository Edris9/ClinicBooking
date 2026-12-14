# ClinicBooking.Web
## Syfte
Blazor Server-gränssnittet för den lokala journalappen.

## Innehåll
- Components/Layout: gemensam MudBlazor-layout.
- Components/Pages: routade sidor.
- Properties: lokala startprofiler.
- Program.cs: host-, MudBlazor- och Blazor Server-konfiguration.

## Hur den används
Starta med `dotnet run --project src\ClinicBooking.Web\ClinicBooking.Web.csproj`.

## Beroenden
Refererar Application. MudBlazor används för UI-komponenter.

## Designbeslut
Appen kör InteractiveServer och lyssnar lokalt på 127.0.0.1.

## Status
◻ Webbskalet är påbörjat; inloggning och journalfunktioner återstår.

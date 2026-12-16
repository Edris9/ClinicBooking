# ClinicBooking.Web
## Syfte
Blazor Server-gränssnittet för den lokala journalappen.

## Innehåll
- Components/Layout: gemensam MudBlazor-layout.
- Components/Pages: routade sidor.
- Properties: lokala startprofiler.
- Program.cs: host-, MudBlazor- och Blazor Server-konfiguration.
- JournalAuditActor.cs: identifierar journalens skrivande användare eller utvecklingsseed.
- JournalCurrentUser.cs: ger Application lagrets användar-ID och roller.
- `Program.cs` registrerar journalens MediatR-pipeline, stores, audit och transaktioner.
- Features/Journal: descriptorstyrda flikar med DataTable och EntityDialog.
- Features/PatientSelection: patientpicker, selected patient state och banner.
- Features/AiDictation: feature-flaggad tom AI-dikteringssida.

## Hur den används
Starta med `dotnet run --project src\ClinicBooking.Web\ClinicBooking.Web.csproj`.

## Beroenden
Refererar Application. MudBlazor används för UI-komponenter.

## Designbeslut
Appen kör InteractiveServer och lyssnar lokalt på 127.0.0.1.

## Status
✔ Journalens generiska Web-skal och seedade demonstration är implementerade.
◻ Inloggning och externt API/UI-flöde återstår.

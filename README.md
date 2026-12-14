# ClinicBooking

Ett lokalt studentprojekt för en journalapp i C#, Blazor Server och MudBlazor.
Appen använder endast påhittad testdata. Riktiga patientdata får inte användas förrän
behörighetsbedömning enligt patientdatalagen, GDPR och MDR är genomförd.

## Lösning

- `ClinicBooking.sln` innehåller den befintliga bokningslösningen och de nya journalprojekten.

## Teknik

- .NET 8
- Blazor Server med Interactive Server
- MudBlazor
- Central paketversionering via `Directory.Packages.props`
- SharedKernel med Result, paginering och gemensamma basklasser
- Påbörjat domänlager med identitetsvalidering, signering och versionshanterade diagnoser och läkemedel

## Arkitektur

- Python är en separat, lokal AI-tjänst för ASR med faster-whisper och KB-Whisper.
  Den ska bara lyssna på localhost och ändras inte utan uttryckligt besked.
- C# med ASP.NET Core och Clean Architecture ansvarar för hela backend:
  domän, databas, inloggning, audit, CRUD, tidslinje och affärslogik.
- Blazor Server med MudBlazor är hela frontend; React används inte.
- Webbläsaren kommunicerar bara med C#. Den planerade Python-integreringen
  anropas av C# via `ITranscriber` i `ClinicBooking.Medicine`, aldrig direkt
  från webbläsaren. Integreringen är ännu inte implementerad.
- Egen JavaScript får bara användas för mikrofonen med `getUserMedia` via JS interop.

## Starta det påbörjade webbskalet

```powershell
dotnet restore ClinicBooking.sln
dotnet build ClinicBooking.sln
dotnet run --project src\ClinicBooking.Web\ClinicBooking.Web.csproj
```

Öppna appen på `http://127.0.0.1:5036`. Webappen lyssnar endast lokalt.

## Projektstruktur

```text
src/
  ClinicBooking.SharedKernel/
  ClinicBooking.Web/
  ClinicBooking.Medicine/
ClinicBooking.Domain/
ClinicBooking.Application/
ClinicBooking.Infrastructure/
ClinicBooking.API/
tests/
```

## Utvecklingsstatus

Fas 1 innehåller SharedKernel, ett Blazor Server-skal och ett tomt Medicine-projekt.
Fas 2 innehåller en separat journalpatient och journalens domänobjekt.
Separata journaldatabaser, inloggning och journalfunktioner är inte implementerade.
Python används inte av webbskalet och AI-integrering är uppskjuten.
Webbskalet saknar inloggning och får inte användas med patientdata.

## Designbeslut

De befintliga bokningsprojekten och deras heltals-ID behålls. Journalens patient
är en separat GUID-baserad entitet utan koppling till bokningspatienten.
Framtida koppling (nullable JournalPatientId på bokningspatienten).
Reservnummer behandlas som lokala tolvställiga identiteter utan kontrollsiffra;
tilldelning och unikhet återstår. Databasmappning, versionskontroll och skydd för
append-only-loggning implementeras i senare faser.
Inställningarna under `src` påverkar bara de nya projekten och ändrar inte den
befintliga lösningens paketversioner eller varningsnivå.

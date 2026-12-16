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
docker start sql_server_container
dotnet user-secrets set "Sql:Password" "<SQL-lösenord>" --project src\ClinicBooking.Web\ClinicBooking.Web.csproj
dotnet restore ClinicBooking.sln
dotnet build ClinicBooking.sln
dotnet run --project src\ClinicBooking.Web\ClinicBooking.Web.csproj
```

SQL Server ska lyssna på `localhost,1434`. Vid start i Development körs
migrationer och seed från repositoryts `data\`. Öppna `http://127.0.0.1:5036`.
Webbappen lyssnar endast lokalt.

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
Fas 3 har separata journaldatabaser, migrationer, seed och audit för skrivningar.
Fas 4 har journalens Application-pipeline, patientqueries, tidslinje och
historiksbaserade commands. Bokningskodens handlers och pipeline är oförändrade.
Fas 5 kopplar journalens Webb-UI till Application via MediatR och generisk
`IRepository<T>`, samt granskningsbara ChangeProposals och standarddescriptors.
Läsaudit finns i Application-pipelinen. Journalens generiska Web-skal är implementerat;
inloggning och publikt API återstår.
Python används inte av webbskalet och AI-integrering är uppskjuten.
Webbskalet saknar inloggning och får inte användas med patientdata.

## Designbeslut

De befintliga bokningsprojekten och deras heltals-ID behålls. Journalens patient
är en separat GUID-baserad entitet utan koppling till bokningspatienten.

## Standardväg för journaldata

All journaldata läses och ändras genom en enda väg:
`UI/annan modul → IMediator (Command/Query) → Handler → IRepository<T>`.
UI, sidor och andra moduler får inte använda journalens `DbContext` direkt.
Historikändringar skapar ny rad med `ReplacedById`; signerade diktat rättas via
Addendum. AI får endast skapa `ChangeProposal`; behandlaren godkänner den med
ordinarie commands.
Framtida koppling (nullable JournalPatientId på bokningspatienten).
Reservnummer behandlas som lokala tolvställiga identiteter utan kontrollsiffra;
tilldelning återstår. Databasen kontrollerar identitetens unikhet.
CSV-seed i Development ska importera testpersonnummer som reservnummer med
`IsTestIdentity = true`, utan att ändra kontrollsiffran. Om substans saknas används
läkemedelsnamnet; saknad diktatmodell och modellversion anges som `seed-import`
respektive `n/a`. Seed ska sammanfatta antal och justeringar utan personuppgifter.

`PatientDB_v2` och `ClinicDB_v2` är separata SQL Server-databaser. SQL Server
kan inte använda främmande nycklar mellan databaser; patientreferenser valideras
vid seed, medan löpande validering tillkommer i applikationslagret. Audit lagras
atomärt i respektive databas och loggarnas SQL-trigger hindrar ändring och radering.
JournalUser lagrar endast användarmetadata, aldrig inloggningsuppgifter.
Lösenordet hämtas från `Sql:Password`; servercertifikatet betros endast i Development.
Inställningarna under `src` påverkar bara de nya projekten och ändrar inte den
befintliga lösningens paketversioner eller varningsnivå.

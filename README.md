# ClinicBooking

Ett lokalt studentprojekt för en journalapp i C#, Blazor Server och MudBlazor.
Appen använder endast påhittad testdata. Riktiga patientdata får inte användas förrän
behörighetsbedömning enligt patientdatalagen, GDPR och MDR är genomförd.

## Lösning

`ClinicBooking.sln` innehåller en modular monolith med ett enda ASP.NET-värdprojekt:
`ClinicBooking.Web`. Bokning, journal, patientadministration, betalning och AI-portar
körs i samma process men hålls separerade i projekt efter ansvar.

## Teknik

- .NET 8
- Blazor Server med Interactive Server
- MudBlazor
- Central paketversionering för projekten under `src`
- SharedKernel med Result, paginering och gemensamma basklasser
- Påbörjat domänlager med identitetsvalidering, signering och versionshanterade diagnoser och läkemedel

## Arkitektur och designmönster

Projektet använder **Clean Architecture** tillsammans med följande etablerade mönster:

- **CQRS/Mediator:** ändringar representeras av commands och läsningar av queries.
  ASP.NET MVC-controllers och Blazor-komponenter anropar MediatR, inte repositories.
- **Repository Pattern:** EF Core finns endast i Infrastructure. Domän och Application
  beror på portgränssnitt.
- **Ports and Adapters:** `ClinicBooking.Ai` äger AI-portar och utbytbara adaptrar.
  Fake- och Whisper.net-skal kan bytas utan att ändra Web eller Application.
- **Unit of Work och pipelines:** journalkommandon delar transaktion-, validerings-,
  auktoriserings- och auditbeteenden.
- **Composition Root:** `ClinicBooking.Web/Program.cs` är den enda platsen som
  kopplar implementationer till DI.

Beroenderiktningen är:

```text
ClinicBooking.Web
  ├─> ClinicBooking.Application ─> ClinicBooking.Domain ─> SharedKernel
  ├─> ClinicBooking.Infrastructure
  └─> ClinicBooking.Ai

ClinicBooking.Infrastructure ─> Application/Domain
ClinicBooking.Ai             ─> Domain/SharedKernel
```

`ClinicBooking.Web` innehåller UI, controllers och DI-sammansättning. De gamla,
separata API-, WebAssembly- och notifications-hostarna är borttagna. Brevo-anrop
är nu en Infrastructure-adapter bakom `IEmailService`.

`ClinicBooking.Ai` ligger i repositoryts rot som fristående C#-projekt. AI läser
endast konfiguration och modellstatus; ingen modell laddas och ingen transkribering
eller extraktion körs i detta steg.

## Starta den samlade webbappen

```powershell
docker start sql_server_container
dotnet user-secrets set "Sql:Password" "<SQL-lösenord>" --project ClinicBooking.Web\ClinicBooking.Web.csproj
dotnet restore ClinicBooking.sln
dotnet build ClinicBooking.sln
dotnet run --project ClinicBooking.Web\ClinicBooking.Web.csproj
```

CRUD-API:erna och den nya Blazor Server-frontenden finns på
`http://127.0.0.1:5036`:

- `/api/patients`
- `/api/doctors`
- `/api/appointments`
- `/api/payments`

Varje patient kräver ett befintligt läkare-ID i `responsiblePhysician`. Migrationen
tilldelar alla befintliga patienter en standardläkare om databasen saknar läkare.
Patient- och journalmodellerna kopplas bestående via `BookingPatientId`.
`BookingPatientSync` avstämmer data vid start och synkroniserar därefter create,
update och delete. Journalens gamla patienter importeras till bokningsdatabasen;
nya bokningspatienter får journalpost. Ansvarig läkare hämtas alltid från den enda
gemensamma `Doctors`-tabellen. Journalens fysiska auditdatabas är fortsatt separat,
men båda delarna visar samma logiska patientmängd.

SQL Server ska lyssna på `localhost,1434`. Vid start i Development körs
migrationer och seed från repositoryts `data\`. Öppna `http://127.0.0.1:5036`.
Webbappen lyssnar endast lokalt.

## Projektstruktur

```text
ClinicBooking.Domain/
ClinicBooking.SharedKernel/
ClinicBooking.Web/
ClinicBooking.Application/
ClinicBooking.Infrastructure/
ClinicBooking.Ai/
  Ports/
  Adapters/
tests/
```

## Utvecklingsstatus

Fas 1 innehåller SharedKernel och ett Blazor Server-skal.
Fas 2 innehåller en separat journalpatient och journalens domänobjekt.
Fas 3 har separata journaldatabaser, migrationer, seed och audit för skrivningar.
Fas 4 har journalens Application-pipeline, patientqueries, tidslinje och
historiksbaserade commands. Bokningskodens handlers och pipeline är oförändrade.
Fas 5 kopplar journalens Webb-UI till Application via MediatR och generisk
`IRepository<T>`, samt granskningsbara ChangeProposals och standarddescriptors.
Läsaudit finns i Application-pipelinen. Journalens generiska Web-skal är implementerat;
inloggning och publikt API återstår.
AI-integrering är uppskjuten. Standardprovidern är `Fake`.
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
Alla C#-projekt ligger i repositoryts rot. Gemensamma bygginställningar finns i
rotens `Directory.Build.props`.

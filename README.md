# ClinicBooking

Ett lokalt studentprojekt för en journalapp i C#, Blazor Server och MudBlazor.
Appen använder endast påhittad testdata. Riktiga patientdata får inte användas förrän
behörighetsbedömning enligt patientdatalagen, GDPR och MDR är genomförd.

## Lösning

`ClinicBooking.sln` innehåller webbappen `ClinicBooking.Web` och den fristående
ASP.NET Core-tjänsten `ClinicBooking.Stt`. Bokning, journal,
patientadministration och betalning körs i webbappen; STT körs separat.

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
- **Composition Root:** `ClinicBooking.Web/Program.cs` och
  `ClinicBooking.Stt/Program.cs` kopplar varsin värds beroenden till DI.

Beroenderiktningen är:

```mermaid
flowchart LR
    Browser[Webbläsare]
    STT[ClinicBooking.Stt<br/>127.0.0.1:5050]
    Web[ClinicBooking.Web<br/>127.0.0.1:5036]
    DB[(Appens databaser)]
    Browser -->|Ljudklipp| STT
    STT -->|Transkriberad text| Browser
    Browser -->|Redigerad text vid Spara| Web
    Web --> DB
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

`ClinicBooking.Ai` innehåller de återanvändbara transkriberingsportarna och
adaptrarna. `ClinicBooking.Stt` är en separat ASP.NET Core minimal API på
`127.0.0.1:5050`; den har ingen databas och ljudet går aldrig via webbappens
backend. Fake är standard och Development använder Whisper.net med modellvägen
`Ai:Whisper:ModelPath`. Modellen laddas en gång och transkriberingar köas.
Webbläsaren skickar ett helt ljudklipp direkt till STT-tjänsten. Texten visas i
ett redigerbart fält och sparas först när användaren väljer formulärets vanliga
Spara.

## Starta webbappen och STT tillsammans

```powershell
docker start sql_server_container
dotnet user-secrets set "Sql:Password" "<SQL-lösenord>" --project ClinicBooking.Web\ClinicBooking.Web.csproj
dotnet restore ClinicBooking.sln
dotnet build ClinicBooking.sln
```

I VS Code väljer du **ClinicBooking + STT** under **Run and Debug**. Profilen
bygger lösningen, startar båda projekten och öppnar webbappen på
`http://127.0.0.1:5036`. Whisper kräver en lokal modell konfigurerad via
`Ai:Whisper:ModelPath`; STT-tjänstens status visas på
`http://127.0.0.1:5050/health`.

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
ClinicBooking.Stt/
  Middleware/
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
inloggning och publikt API återstår. Webbläsardiktering använder den fristående
STT-tjänsten. Den sparar inte journalutkast; formulärens vanliga Spara-flöde används.
Webbskalet saknar inloggning och får inte användas med patientdata.

## Designbeslut

De befintliga bokningsprojekten och deras heltals-ID behålls. Journalens patient
är en separat GUID-baserad entitet utan koppling till bokningspatienten.

## Standardväg för journaldata

All journaldata läses och ändras genom en enda väg:
`UI/annan modul → IMediator (Command/Query) → Handler → IRepository<T>`.
UI, sidor och andra moduler får inte använda journalens `DbContext` direkt.
Historikändringar skapar ny rad med `ReplacedById`; signerade diktat rättas via
Addendum. AI-analys får endast skapa `ChangeProposal`, som behandlaren godkänner
med ordinarie commands. STT skapar inga journalposter. Användaren granskar och
redigerar texten; först formulärets vanliga Spara skickar den via ordinarie command.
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

## Manuell test av diktering

1. Ställ in `Ai:Whisper:ModelPath` för STT-tjänsten på en lokal Whisper-modell.
   `ggml-model.bin` är standardrekommendationen; `q5_0` är en mindre reserv.
2. Starta STT-tjänsten i en terminal:

   ```powershell
   $env:Ai__Whisper__ModelPath = "D:\models\ggml-model.bin"
   dotnet run --project ClinicBooking.Stt\ClinicBooking.Stt.csproj
   ```

3. Starta webbappen i en annan terminal:

   ```powershell
   dotnet run --project ClinicBooking.Web\ClinicBooking.Web.csproj
   ```

4. Öppna `http://127.0.0.1:5036/dictations`, tillåt mikrofonen, spela in och
   stoppa. Granska och ändra texten i fältet. Dikteringsvyn sparar ingenting;
   på journalformulär går texten till backend först när vanligt Spara används.
   STT-tjänsten lyssnar på `127.0.0.1:5050` och använder ingen databas.

Mikrofonåtkomst fungerar på `localhost`/`127.0.0.1` utan HTTPS. På andra värdnamn
kräver webbläsaren en säker kontext.

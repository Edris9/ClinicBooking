## 1. Vad appen gör

ClinicBooking är en lokal .NET 8-app för bokning och journalhantering.
Det äldre bokningsflödet hanterar patienter, läkare, tider och betalningar. Det
nyare journalsystemet visar journaluppgifter, förslag och diktering.
Appen är en testprototyp och ska inte användas med riktiga patientuppgifter.
## 2. Mappstruktur

Trädet visar källkodens mappar, högst två nivåer.

```text
.
├── .github/ — CI-arbetsflöden.
│   └── workflows/ — Bygg- och testjobb.
├── ClinicBooking.Ai/ — AI- och transkriberingsdelar.
│   ├── Adapters/ — Fake och Whisper.NET.
│   ├── AdjustingTextModel/ — Hjälpfiler för textjustering.
│   └── Ports/ — AI-gränssnitt.
├── ClinicBooking.Stt/ — Fristående STT minimal API, ljud in och text ut.
│   ├── Middleware/ — Problem Details för förväntade STT-fel.
│   └── transcribe.http — Manuella requests för hälsa och transkribering.
├── ClinicBooking.Application/ — Gammalt bokningsflöde och nytt journalflöde.
│   ├── Commands/ — Skrivkommandon för främst bokning.
│   ├── Queries/ — Läsfrågor för bokning.
│   └── Journal/ — Journalens kommandon, frågor och regler.
├── ClinicBooking.Domain/ — Gammal bokningsdomän och ny journaldomän.
│   ├── Entities/ — Bokningens entiteter.
│   ├── Interfaces/ — Bokningens gränssnitt.
│   └── Journal/ — Journalens domänmodeller.
├── ClinicBooking.Infrastructure/ — Databas och externa tjänster.
│   ├── Journal/ — Nya journaldatabaser, seed och audit.
│   ├── Migrations/ — Äldre bokningsdatabasens migrationer.
│   ├── Persistence/ — Bokningens databas.
│   ├── Repositories/ — Bokningens databasåtkomst.
│   └── Service/ — Externa tjänster, bland annat e-post.
├── ClinicBooking.SharedKernel/ — Delade grundtyper och hjälptyper.
├── ClinicBooking.Web/ — Blazor Server, API och båda användarflödena.
│   ├── Components/ — Sidor och layout.
│   ├── Controllers/ — HTTP-API och äldre inloggningsendpoints.
│   ├── Features/ — Ny journal, patientval, jämförelse och diktering.
│   ├── Properties/ — Lokala startinställningar.
│   └── wwwroot/ — Webbläsarkod och statiska filer.
├── ClinicBooking.Tests/ — Tester för bokning, journal och diktering.
│   ├── Commands/ — Kommandotester.
│   └── Payments/ — Betalningstester.
├── tests/ — Separata tester för nya journalens domän.
│   └── ClinicBooking.Domain.Tests/ — Journal- och domänregler.
├── data/ — CSV-testdata som används av journalens seed.
├── TestData/ — Lokala testfiler; kontrollera att de inte innehåller persondata.
├── terraform/ — Infrastrukturkod och spårade state-filer.
├── ClinicBooking.API/ — Kvarlämnad mapp utan aktiv källkod.
├── ClinicBooking.Client/ — Kvarlämnad mapp utan aktiv källkod.
├── ClinicBooking.Notifications/ — Kvarlämnad mapp utan aktiv källkod.
└── BlazorApp1/ — Kvarlämnad byggmapp, inte del av aktuell app.
```
## 3. Så hänger lagren ihop

```mermaid
flowchart LR
    Browser[Webbläsare]
    STT[ClinicBooking.Stt<br/>127.0.0.1:5050]
    Web[ClinicBooking.Web<br/>127.0.0.1:5036]
    App[Application / Domain]
    Infra[Infrastructure]
    DB[(Appens databaser)]
    Browser -->|Ljud| STT
    STT -->|Text| Browser
    Browser -->|Ändrad text vid Spara| Web
    Web --> App --> Infra --> DB
```

Webbläsaren skickar ljudet direkt till STT; webbappens backend tar aldrig emot
ljudet. STT har ingen databas och inget direkt beroende på Application, Domain
eller Infrastructure. Infrastructure tillhandahåller databasimplementationer åt
Application. Referenser: Web → Application/Infrastructure/Ai/Migrations; STT → Ai;
Application → Domain; Domain → SharedKernel; Infrastructure → Application/Domain;
Ai → Domain/SharedKernel; Migrationsprojektet → Infrastructure.
## 4. Databaser

- `ClinicBookingDb` — äldre bokning, standardanslutning LocalDB. Tabeller:
  `Doctors`, `Patients`, `Appointments`, `Departments`, `Users`, `Payments`.
- `PatientDB_v2` — journalpatienter på SQL Server-port `1434`. Tabeller:
  `Patients`, `PatientContacts`, `PatientDemographics`, `AuditLogs`.
- `ClinicDB_v2` — kliniska journaldata på port `1434`. Tabeller:
  `Visits`, `Diagnoses`, `Medications`, `Allergies`, `Measurements`,
  `JournalEntries`, `JournalAddenda`, `AuditLogs`, `ChangeProposals`,
  `ProposedChanges`.

I Development körs EF Core-migrationer för alla tre databaser vid start. Sedan
importerar `JournalSeedService` CSV-filer från `data/`; seed kan köras igen.
`docker-compose.yml` exponerar `1433`, inte journalens konfigurerade `1434`.
## 5. Standardvägen för data

Exempel: behandlaren väljer patient och godkänner ett förslag i jämförelsen.
Web skickar `AcceptChangeProposalCommand` via MediatR till Application.
Handlern validerar och sparar genom journalens databasgränssnitt; Infrastructure
sparar ändringen och audit.

## 6. Funktioner som FUNGERAR idag (bocka av) och som INTE gör det eller är platshållare.

- [x] Välj patient: sökning och val fungerar; identifieraren visas maskerad.
- [x] Journal-flikar: separata journaltyper visas för vald patient.
- [x] Jämför diktat/ChangeProposal: förslag kan granskas, godkännas och avvisas.
  AI-källan är inte en färdig medicinsk LLM.
- [x] Diktering: webbläsaren skickar ett helt ljudklipp direkt till den fristående
  STT-tjänsten. Texten är redigerbar och sparas inte automatiskt.
- [x] STT: `/transcribe` och `/health` kör på `127.0.0.1:5050`, oberoende av
  appens databaser.
- [ ] AI-diktering-sidan `/ai-dictation` är en platshållare och avstängd.
- [~] LLM-textjustering finns via lokal Ollama, men skapar inte journalförslag.
- [~] Inloggnings- och registrerings-API finns, men journalens UI skyddas inte.

## 7. AI-delen

- Portar: `ITranscriber` för tal och `ITextStructurer` för strukturerade förslag.
  `ITextStructurer` saknar implementation.
- Fake-adapter: `FakeTranscriber` returnerar förutbestämd testtext.
- Riktig adapter: `WhisperNetTranscriber` kör lokal GGML-modell, som inte finns
  i Git. STT Development väljer Whisper; standardkonfigurationen väljer Fake.
- `TextAdjustService` anropar lokal Ollama på `11434`, utan AI-port.
- STT lyssnar på `127.0.0.1:5050`; webbappen tillåts av CORS som
  `http://127.0.0.1:5036`. Ljud passerar inte appens backend.

## 8. Så startar man allt lokalt

SQL Server måste svara på `localhost:1434`. Lägg lösenordet lokalt i User Secrets.

```powershell
docker start sql_server_container
dotnet user-secrets set "Sql:Password" "<LOKALT_SQL_LOSENORD>" --project ClinicBooking.Web\ClinicBooking.Web.csproj
dotnet restore ClinicBooking.sln
dotnet build ClinicBooking.sln
```

Starta båda tjänsterna tillsammans i VS Code genom att välja
**ClinicBooking + STT** under **Run and Debug**. Profilen bygger lösningen,
öppnar webbappen på `http://127.0.0.1:5036` och startar STT på port `5050`.
Whisper kräver en lokal modell via `Ai:Whisper:ModelPath`.

Alternativt kan tjänsterna startas i separata terminaler:

```powershell
$env:Ai__Whisper__ModelPath = "D:\models\ggml-model.bin"
dotnet run --project ClinicBooking.Stt\ClinicBooking.Stt.csproj
```

```powershell
dotnet run --project ClinicBooking.Web\ClinicBooking.Web.csproj
```

Öppna `http://127.0.0.1:5036`. Appen använder databaserna som vanligt;
STT-tjänsten gör det inte. Development kör migrationer och CSV-seed i
webbappen. Whisper kräver en lokal modell via `Ai:Whisper:ModelPath` och
Whisper/CUDA-beroenden; annars välj Fake.

## 9. Känd skuld och risker

- Aktiva projekt ligger i reporoten i stället för en gemensam `src/`.
- Testerna är delade mellan `ClinicBooking.Tests/` och `tests/`.
- Äldre API-, Client- och Notifications-mappar innehåller byggrester, inte källkod.
- Docker-porten `1433`, journalporten `1434` och bokningens LocalDB-standard
  behöver samordnas.
- Inloggning skyddar inte journalen; appen är inte redo för patientdata.
- Den äldre inloggningskoden behöver säkerhetsgranskas innan den används.
- AI-diktering är en platshållare; textjustering kräver separat Ollama.
- Whisper-modellen saknas i repot och dess lokala sökväg måste ställas in.
- Terraform-state-filer är spårade i Git och kan innehålla känslig information.
- Granska `TestData/` och konfiguration i Git efter personuppgifter och hemligheter.

## 10. Nästa steg

- Samla applikationsprojekt under `src/` och tester under `tests/`.
- Gör databasportar och lokala startinstruktioner enhetliga.
- Bygg och testa autentisering samt behörigheter innan journalen delas.
- Koppla en riktig, granskbar AI-förslagskälla till ChangeProposal.
- Sluta spåra state- och privata testfiler efter att innehåll granskats.

- **Ligger alla projekt där de ska?** Nej. Samla projekt i `src/` och tester i
  `tests/`. Flytten är inte gjord.
- **Vilka spårade filer bör ses över?** Tre Terraform-state-filer är spårade.
  Inga ljud-, modell-, `.db`-, SQLite- eller riktiga `.env`-filer hittades.
  `.env.example` är en exempelmall.

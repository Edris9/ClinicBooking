ROLL
Du är senior .NET-arkitekt. Bygg en professionell, LOKAL (ingen deploy) journalapp
i C# och Blazor Server, inspirerad av Medplum App (sidomeny, patientsida med flikar,
tidslinje, sökbara tabeller). Appen är ett studentprojekt: endast PÅHITTAD testdata,
allt ska vara gratis att köra.

FÖRSTA STEGET (Fas 0): Läs det befintliga C#-projektet i <SÖKVÄG_TILL_BEFINTLIGT_PROJEKT>
och Python/React-projektet i D:\ttslocall. Sammanfatta vad som kan återanvändas.
Skriv ingen kod förrän du har presenterat sammanfattningen. Ändra INTE Python-ASR-koden
(Backend/ med faster-whisper och modellen i Backend/models). Den blir en separat tjänst.

══════════════════════════════════════════
1. TEKNIKVAL (alla gratis)
══════════════════════════════════════════
- .NET 8 LTS (eller senaste LTS), Blazor Server (InteractiveServer), MudBlazor
- EF Core + SQL Server (Docker-container "sql_server_container", localhost,1434)
- Databaser: PatientDB (endast identitet) och ClinicDB (kliniska data). Två DbContext.
  Kliniska tabeller refererar BARA patient_id (Guid), aldrig namn/personnummer.
- MediatR (CQRS), FluentValidation, Mapster (eller AutoMapper), Serilog
- Hl7.Fhir.R4 (Firely SDK) endast i mapping-lager för framtida FHIR-export
- Tester: xUnit, FluentAssertions, NSubstitute, bUnit
- Hemligheter (lösenord) via dotnet user-secrets, ALDRIG i appsettings eller Git.
  Bygg anslutningssträngen med SqlConnectionStringBuilder så specialtecken i
  lösenord inte bryter den. TrustServerCertificate=true endast i Development.

══════════════════════════════════════════
2. SOLUTION-STRUKTUR (Clean Architecture, modulär monolit)
══════════════════════════════════════════
ClinicApp.sln
├─ src/
│  ├─ ClinicApp.SharedKernel      (basklasser, Result<T>, Guard, paginering, IClock,
│  │                               Entity<TId>, IAuditable, ISoftDeletable, ValueObject)
│  ├─ ClinicApp.Domain            (entiteter, värdeobjekt, enums, domänregler)
│  ├─ ClinicApp.Application       (CQRS: Commands, Queries, Handlers, DTOs, Validators,
│  │                               Pipeline Behaviors, abstraktioner för repositories)
│  ├─ ClinicApp.Infrastructure    (EF Core, repositories, konfigurationer, migrationer,
│  │                               seed från CSV, audit-interceptor, ICurrentUser)
│  ├─ ClinicApp.Medicine          (SEPARAT .csproj för medicin + AI, se avsnitt 6)
│  └─ ClinicApp.Web               (Blazor Server, MudBlazor, features)
├─ tests/  (ett testprojekt per src-projekt)
├─ asr/    (befintlig Python-ASR-tjänst, orörd)
├─ DATA/   (befintliga CSV-filer, används av seed)
└─ README.md

Beroenderiktning: Web → Application → Domain → SharedKernel.
Infrastructure → Application. Medicine → Domain + SharedKernel.
Application får referera Medicine-abstraktioner. Domain får inte känna till något annat.

══════════════════════════════════════════
3. WEB-PROJEKTET: EN MAPP PER FUNKTION ("vertical slices")
══════════════════════════════════════════
Varje funktion är en egen mapp med ALLT som hör ihop: sida, code-behind,
komponenter, modeller, README.md.

ClinicApp.Web/
├─ Layout/
│  ├─ MainLayout.razor (+ .razor.cs)
│  └─ README.md
├─ Features/
│  ├─ Sidebar/             NavMenu.razor, NavMenu.razor.cs, NavItem-modell, README.md
│  ├─ Dashboard/           DashboardPage.razor, DashboardPage.razor.cs, widgets/, README.md
│  ├─ Patients/
│  │   ├─ PatientList/     (sökbar tabell, sidindelning)
│  │   ├─ PatientPicker/   (dialog "Välj patient")
│  │   ├─ PatientDetails/  (demografi, kontakt, närstående, samtycken)
│  │   ├─ PatientEdit/     (skapa/ändra)
│  │   └─ README.md
│  ├─ Journal/             ← VIKTIGAST: flik som visar HELA journalen
│  │   ├─ JournalPage.razor + .razor.cs   (flikar: Översikt, Tidslinje, Diagnoser,
│  │   │                                    Mediciner, Allergier, Besök, Mätvärden,
│  │   │                                    Diktat/Anteckningar, Vaccinationer,
│  │   │                                    Åtgärder, Remisser, Dokument)
│  │   ├─ Tabs/            en mapp per flik, var och en med komponent + code-behind
│  │   └─ README.md
│  ├─ Dictation/           (inspelning, live-text, redigera, signera)
│  ├─ Compare/             (jämför dagens diktat med tidigare)
│  ├─ MedicationOverview/  (aktuella mediciner, interaktion/allergivarning)
│  └─ Settings/
├─ Shared/                 ÅTERANVÄNDBARA komponenter (se avsnitt 5)
├─ Services/               UI-tjänster (SelectedPatientState, MicrophoneService, NotificationService)
├─ wwwroot/js/microphone.js (ENDAST mikrofon via getUserMedia, JS interop)
└─ Program.cs

Regler för Blazor:
- Varje .razor har en code-behind (.razor.cs, partial class). Ingen logik i markup.
- Komponenter anropar MediatR (IMediator) eller Application-tjänster, aldrig DbContext.
- Vald patient hålls i en scoped tjänst SelectedPatientState (endast i minnet,
  inte localStorage), med event OnChange. Alla features läser den.
- Spela in-knappen är inaktiverad tills en patient är vald (patientsäkerhet).
- "Om patient" i sidomenyn heter "Välj patient". Vald patient visas i layoutens
  header och under "Selected Microphone" på inspelningssidan (namn, födelsedatum, id).
- Dark/light mode via MudThemeProvider. Medplum-lik, ren och professionell stil.

══════════════════════════════════════════
4. APPLICATION: COMMANDS, QUERIES, HANDLERS (CRUD)
══════════════════════════════════════════
Mappar per aggregat, t.ex.:
Application/Patients/{Commands, Queries, Dtos, Validators, Mappings, README.md}
Application/Clinical/{Diagnoses, Medications, Allergies, Visits, Measurements,
  Dictations, Vaccinations, Procedures, Referrals, Timeline}/...

- Command = skriver (Create/Update/Deactivate/Sign). Query = läser (GetById, List, Search).
  Varje handler gör EN sak.
- Pipeline Behaviors (skrivs EN gång, gäller alla requests):
  1) LoggingBehavior  2) ValidationBehavior (FluentValidation)
  3) AuthorizationBehavior (roll/behörighet via attribut [RequiresRole])
  4) AuditBehavior: alla requests som implementerar markörgränssnittet
     IPatientAccess skriver en rad i AuditLog (userId, patientId, åtgärd, tid,
     resurstyp, resultat). Gäller även LÄSNING.
  5) TransactionBehavior för commands.
- Resultat returneras som Result<T> (inga exceptions för förväntade fel).
- Sidindelning: PagedResult<T> + PagedQuery-bas. Filter via Specification-mönster.
- Tidslinjen: TimelineQuery(patientId, types[], from, to) slår ihop alla kliniska
  tabeller till TimelineItem { Date, Type, Title, Details, UserId, VisitId, Status },
  nyast först.

ÅTERANVÄNDNING (viktigt – ingen kodupprepning):
- Generiska basklasser/handlers för standard-CRUD:
  CreateEntityHandler<TEntity,TDto>, UpdateEntityHandler<...>, GetByIdHandler<...>,
  ListEntitiesHandler<...>. Specifika handlers skrivs bara när affärsregler skiljer sig.
- Generisk IRepository<T> + Repository<T> i Infrastructure, med specialiserade
  repositories endast vid behov.
- Gemensam mapping-konfiguration, en gemensam validator-bas för t.ex. datumintervall.

══════════════════════════════════════════
5. ÅTERANVÄNDBARA BLAZOR-KOMPONENTER (Shared/)
══════════════════════════════════════════
Bygg generiska komponenter en gång och använd överallt:
- DataTable<TItem> (kolumndefinitioner, sök, sortering, sidindelning, tom-state)
- EntityDialog<TModel> (skapa/ändra, validering, spara/avbryt)
- ConfirmDialog, PageHeader, SectionCard, StatusChip, EmptyState, LoadingState
- Timeline<TItem> (MudTimeline) med filter per typ
- PatientBanner (namn, ålder, personnummer maskerat, varningar/allergier)
- CodeBadge (visar ICD-10/ATC/SNOMED-kod + text)
- ReadOnlyField/FieldGroup för detaljvyer
Tabs i Journal ska bygga på DataTable<T> + EntityDialog<T>. Skriv inte samma
tabell- eller dialogkod två gånger.

══════════════════════════════════════════
6. ClinicApp.Medicine (SEPARAT CSPROJ, hit kopplas AI)
══════════════════════════════════════════
ClinicApp.Medicine/
├─ Terminology/   ICodeSystem, Icd10SeCatalog, AtcCatalog, SnomedLookup (ladda från
│                 lokal CSV/JSON, sökning på kod och text), README.md
├─ Safety/        AllergyChecker, InteractionChecker (regler i data, inte hårdkodat),
│                 DuplicateTherapyChecker, README.md
├─ Ai/
│  ├─ Ports/      ITranscriber, ITextStructurer, IMedicalTermNormalizer,
│  │              ISummarizer (gränssnitt + request/response-modeller)
│  ├─ Adapters/   PythonAsrTranscriber (HTTP/WebSocket mot Python-tjänsten),
│  │              OllamaTextStructurer (lokal LLM), FakeTranscriber, FakeTextStructurer
│  ├─ Prompts/    promptmallar som filer, versionsmärkta
│  └─ README.md
└─ DependencyInjection.cs  (AddMedicine(IConfiguration), byt adapter via konfiguration)

Regler: Domain/Application känner bara till Ports. Adapter väljs i konfiguration
("Ai:Transcriber": "Fake" | "PythonAsr"). Börja med Fake-adaptrar så allt går att
köra utan GPU. AI-förslag är ALLTID utkast: behandlaren granskar och signerar.
Spara både RawText (från ASR) och EditedText, samt modell och version.

══════════════════════════════════════════
7. DOMÄNMODELL: PATIENT (allt en patient kan ha)
══════════════════════════════════════════
Patient (aggregate root, i PatientDB):
- Id (Guid, pseudonym-ID), Personnummer (värdeobjekt med validering: 12 siffror,
  Luhn, samordningsnummer, reservnummer), förnamn, tilltalsnamn, mellannamn,
  efternamn, födelsedatum, juridiskt kön, könsidentitet (valfritt), civilstånd,
  nationalitet, modersmål, tolkbehov + språk, avliden (datum), skyddad identitet/
  sekretessmarkering (bool), spärr (bool)
- Kontaktuppgifter: folkbokföringsadress, postadress, vistelseadress (Address-
  värdeobjekt: gata, c/o, postnummer, ort, land), mobil, hemtelefon, arbetstelefon,
  e-post, föredragen kontaktväg, tid att nå, OK att lämna meddelande (bool)
- Närstående: lista (namn, relation, telefon, e-post, får få information, är
  ombud, är kontaktperson vid nödläge)
- Ställföreträdare: vårdnadshavare, god man/förvaltare, fullmakt (period)
- Vårdrelation: listad vårdcentral, fast vårdkontakt, ansvarig läkare, remittent
- Samtycken: sammanhållen journalföring, nationell patientöversikt (spärr), datum
- Försäkring/betalning: frikort-datum, försäkringsbolag (valfritt)
- Varningar/flaggor: smittsamhet, våldsrisk, suicidrisk, läkemedelsöverkänslighet,
  tolk behövs, fallrisk (Flag-entitet med typ, text, giltig från/till)
- Antropometri hämtas från mätvärden, inte lagras här
- Metadata: CreatedAt/By, ModifiedAt/By, RowVersion (concurrency), IsDeleted
  (mjuk radering, aldrig hård radering av patientdata)

Kliniska entiteter (i ClinicDB, alla med PatientId, VisitId?, metadata ovan):
- Visit/Encounter: typ, orsak, plats, behandlare, start/slut, status
- Diagnosis: ICD-10-SE-kod, SNOMED-kod (valfri), beskrivning, status
  (misstänkt/aktuell/avslutad), debut, avslutad, allvarlighetsgrad, sida,
  ställd av, anteckning, ReplacedById
- Medication: ATC-kod, substans, läkemedelsnamn, styrka, form, dos, frekvens,
  administreringsväg, start, slut, indikation (→ DiagnosisId), ordinerad av,
  status (aktiv/utsatt/avslutad), utsättningsorsak, ReplacedById, NPL-id (valfri)
- Allergy/Intolerans: substans, kod, reaktion, allvarlighetsgrad, status, datum
- Measurement/Observation: typ (blodtryck, puls, vikt, längd, BMI, HbA1c, ...),
  LOINC-kod (valfri), värde, enhet, referensintervall, tidpunkt
- Dictation/JournalEntry: RawText, EditedText, språk, modell+version, status
  (utkast/signerad), signerad av/tid
- Addendum: tillägg till signerad anteckning
- Vaccination, Procedure (KVÅ-kod), Referral (remiss), Document (metadata)
- AuditLog (egen tabell, append-only)

REGLER:
- Skriv aldrig över klinisk historik. Ändring = ny rad + gamla markeras som ersatt
  (ReplacedById, status, slutdatum). Signerade anteckningar är oföränderliga;
  rättelser görs som Addendum.
- Mjuk radering via IsDeleted. Hård radering är förbjuden för klinisk data.
- Datum: UTC i databasen, lokal tid (Europe/Stockholm) i UI.
- Använd koder (ICD-10-SE, ATC) som kodfält + visningstext.

══════════════════════════════════════════
8. JOURNAL-FLIKEN (krav)
══════════════════════════════════════════
- Visa HELA journalen för vald patient: PatientBanner överst (namn, ålder, varningar,
  allergier), därunder flikar enligt avsnitt 3.
- "Översikt": aktuella diagnoser, aktiva mediciner, allergier, senaste mätvärden,
  senaste anteckning.
- "Tidslinje": alla händelser, filter på typ och datum, sök, nyast först.
- Varje flik: "Aktuellt" / "Hela historiken"-växlare. Historik visar även avslutade
  och ersatta rader.
- Alla flikar bygger på samma DataTable<T>/EntityDialog<T>.
- Lazy-loading: en flik hämtar sin data först när den öppnas.
- Läsning av journalen loggas i AuditLog.

══════════════════════════════════════════
9. DIKTAT OCH ASR
══════════════════════════════════════════
- Mikrofon: liten JS-modul (getUserMedia + AudioWorklet) via JS interop, listar
  mikrofoner med enumerateDevices. Ljudet strömmas via SignalR-hubb (DictationHub)
  till servern, som vidarebefordrar till Python-ASR via ITranscriber.
- Webbläsaren pratar aldrig direkt med Python-tjänsten.
- Fas 1 använder FakeTranscriber. Riktig ASR kopplas in sist.
- Ljud sparas INTE som standard (konfigurerbart, default = radera efter transkribering).

══════════════════════════════════════════
10. SÄKERHET (lokalt men rätt byggt)
══════════════════════════════════════════
- Inloggning: ASP.NET Core Identity (lokala testanvändare från seed), roller:
  Admin, Behandlare, Läsbehörig. ICurrentUser-abstraktion så SITHS/BankID kan
  bytas in senare.
- Alla sidor [Authorize]. Kestrel lyssnar endast på localhost.
- Personnummer maskeras i listor (ÅÅÅÅMMDD-XXXX) och visas helt först i detaljvy
  (och då loggas visningen).
- Inga patientdata i loggar (Serilog: inga personnummer/namn i meddelanden).
- Anti-forgery, inputvalidering, parametriserade frågor via EF.
- Row-level filter: global query filter för IsDeleted.

══════════════════════════════════════════
11. README.md I VARJE MAPP (obligatoriskt)
══════════════════════════════════════════
Varje mapp (projekt, Features/*, Shared, Layout, Application/*, Infrastructure/*,
Medicine/*) ska ha en README.md med exakt denna mall:
  # <Mappnamn>
  ## Syfte            (1–3 meningar)
  ## Innehåll         (fil för fil: vad den gör)
  ## Hur den används  (kort exempel)
  ## Beroenden        (vad den refererar och vad som refererar den)
  ## Designbeslut     (varför det är gjort så)
  ## Status           (✔ klart / ◻ kvar / ⚠ känt problem)
Uppdatera README i samma ändring som koden. En fas är inte klar om README saknas.
Rot-README beskriver hur man startar allt lokalt (Docker SQL, migrationer, seed,
ASR-tjänst, webbapp).

══════════════════════════════════════════
12. KODKVALITET OCH ÅTERANVÄNDNING
══════════════════════════════════════════
- DRY: finns samma logik två gånger → flytta till SharedKernel/Shared/basklass.
- SOLID, små klasser, nullable reference types på, warnings as errors.
- .editorconfig, Directory.Build.props (gemensamma inställningar),
  Directory.Packages.props (central paketversionering).
- Inga "magic strings": konstanter för roller, policies, kodsystem.
- Asynkront hela vägen med CancellationToken.
- XML-dokumentation på publika gränssnitt.
- Seed: läs CSV-filerna i DATA/ (patients → PatientDB; övriga → ClinicDB) med
  riktiga datatyper, primär- och främmande nycklar, index på PatientId och datum.
  Seed körs endast i Development och är idempotent.
- EF-migrationer per DbContext.

══════════════════════════════════════════
13. FASER (stoppa och rapportera efter varje)
══════════════════════════════════════════
Fas 0  Analys av befintliga projekt, föreslå återanvändning. STOPP.
Fas 1  Solution, projekt, SharedKernel, Directory.Build.props, tom Web med layout. 
Fas 2  Domain (alla entiteter + värdeobjekt + domäntester).
Fas 3  Infrastructure: DbContexts, konfigurationer, migrationer, generiska repos,
       seed från CSV, audit-interceptor.
Fas 4  Application: pipeline behaviors, generiska CRUD-handlers, Patient- och
       Timeline-queries, tester.
Fas 5  Web: layout, Sidebar, Dashboard, Shared-komponenter, inloggning.
Fas 6  Patients: lista, "Välj patient"-dialog, detaljer, skapa/ändra,
       SelectedPatientState.
Fas 7  Journal: alla flikar + tidslinje.
Fas 8  Medicine-projektet: terminologi, säkerhetskontroller, AI-portar + Fake-adaptrar.
Fas 9  Dictation: mikrofon, SignalR, spara diktat, signering, Compare.
Fas 10 Koppla riktig Python-ASR + Ollama via adaptrar. Slutlig README-genomgång.

Efter varje fas: bygg, kör alla tester, uppdatera README, lista vad som ändrats
och vad som återstår. Ändra inget utanför aktuell fas.

ARBETSSÄTT
- Fråga bara om något blockerar. Annars: anta, skriv antagandet i README under
  "Designbeslut" och fortsätt.
- Använd endast påhittad data. Inga riktiga patientuppgifter någonstans.
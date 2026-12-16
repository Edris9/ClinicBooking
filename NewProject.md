KONTEXT (korrigering, gäller före allt annat)
Vi arbetar i det BEFINTLIGA repot ClinicBooking (ASP.NET Core 8, Clean Architecture,
MediatR/CQRS, EF Core, AutoMapper, JWT). Skapa ingen ny solution och använd inte
namnen ClinicApp.*. Alla projekt heter ClinicBooking.*.
Mål: bygga en LOKAL journalapp (ingen deploy) i Blazor Server, inspirerad av
Medplum App (sidomeny, patientsida med flikar, tidslinje). Studentprojekt:
endast PÅHITTAD data, allt gratis.

STEG 0 (innan du skriver mer kod): läs repot och rapportera
1. Vad som redan finns i Domain, Application, Infrastructure, API.
2. Vad du redan gjort (personnummervalidering, regler för signerade anteckningar).
3. Vilken fas du är i enligt fasplanen nedan.
4. Vad som kan återanvändas och vad som måste ändras.
Fortsätt sedan från din nuvarande fas. Gör inte om det som redan är klart.

BEFINTLIGT SOM SKA BEHÅLLAS
- Doctor, Patient, Appointment, Department, User och deras endpoints/migrationer.
- AutoMapper (byt INTE till Mapster), MediatR, JWT i API:t.
- Befintlig databas (clinicbooking-db-1, port 1433) lämnas orörd.
- Python-ASR (PS D:\c#\Clean Arc\ClinicBooking> faster-whisper) ändras inte.
  Den blir en separat tjänst.
- Utöka befintlig Patient-entitet via migration. Ta inte bort Appointment-kopplingen.

PROJEKTSTRUKTUR (lägg till, ersätt inget)
ClinicBooking.SharedKernel   (nytt: Entity<T>, Result<T>, Guard, PagedResult, IClock,
                              IAuditable, ISoftDeletable, ValueObject)
ClinicBooking.Domain         (utöka: journal-entiteter, värdeobjekt, regler)
ClinicBooking.Application    (utöka: Commands/Queries/Handlers, behaviors)
ClinicBooking.Infrastructure (utöka: nya DbContexts, repos, seed, audit)
ClinicBooking.Medicine       (nytt, SEPARAT csproj: terminologi, säkerhet, AI)
ClinicBooking.Web            (nytt: Blazor Server + MudBlazor)
ClinicBooking.API            (behåll)
tests/ ett testprojekt per src-projekt (xUnit, FluentAssertions, NSubstitute, bUnit)
Beroenden: Web → Application → Domain → SharedKernel. Infrastructure → Application.
Medicine → Domain + SharedKernel. Domain får inte känna till något annat.

DATABAS
- SQL Server i Docker: "sql_server_container", localhost,1434.
- Två NYA DbContexts: PatientDbContext (PatientDB, endast identitet) och
  ClinicDbContext (ClinicDB, kliniska data). Kliniska tabeller refererar bara
  PatientId (Guid), aldrig namn eller personnummer.
- Lösenord via dotnet user-secrets, aldrig i appsettings eller Git. Bygg
  anslutningssträngen med SqlConnectionStringBuilder (lösenordet har specialtecken).
  TrustServerCertificate=true endast i Development.
- Seed från CSV i repositoryts data\-mapp (patients, users, visits, diagnoses, medications,
  allergies, measurements, dictations) med riktiga datatyper, primär- och främmande
  nycklar och index på PatientId och datum. Idempotent, endast Development.
- Migrationer per DbContext. Datum i UTC i databasen, Europe/Stockholm i UI.

DOMÄNMODELL
Patient (PatientDB): Id (Guid, pseudonym), Personnummer (värdeobjekt: 12 siffror,
Luhn, samordningsnummer, reservnummer), för-, tilltalsnamn, mellannamn, efternamn,
födelsedatum, juridiskt kön, civilstånd, nationalitet, modersmål, tolkbehov,
avliden, skyddad identitet, spärr. Kontakt: folkbokförings-, post- och vistelseadress
(Address-värdeobjekt), mobil, hem-, arbetstelefon, e-post, föredragen kontaktväg,
OK att lämna meddelande. Närstående (relation, telefon, får information, ombud,
nödkontakt). Ställföreträdare (vårdnadshavare, god man, fullmakt). Vårdrelation
(vårdcentral, fast vårdkontakt, ansvarig läkare, remittent). Samtycken
(sammanhållen journalföring, spärr). Försäkring/frikort. Flaggor (smitta, våldsrisk,
suicidrisk, läkemedelsöverkänslighet, tolk, fallrisk; typ, text, giltig från/till).
Metadata: CreatedAt/By, ModifiedAt/By, RowVersion, IsDeleted.

Kliniska entiteter (ClinicDB, alla med PatientId, VisitId?, metadata):
Visit, Diagnosis (ICD-10-SE, SNOMED valfri, status, debut, avslutad, ReplacedById),
Medication (ATC, substans, styrka, form, dos, frekvens, väg, start, slut, indikation
→ DiagnosisId, status, utsättningsorsak, ReplacedById), Allergy, Measurement (typ,
LOINC valfri, värde, enhet, referens, tid), JournalEntry/Dictation (RawText,
EditedText, språk, modell+version, status utkast/signerad, signerad av/tid),
Addendum, Vaccination, Procedure (KVÅ), Referral, Document (metadata),
AuditLog (append-only).

REGLER
- Skriv aldrig över klinisk historik: ändring = ny rad, gamla markeras ersatta.
- Signerade anteckningar är oföränderliga. Rättelser sker som Addendum.
- Mjuk radering (IsDeleted), aldrig hård radering av klinisk data.
- Global query filter för IsDeleted.

APPLICATION (återanvändning, ingen upprepning)
- Command skriver, Query läser, en handler gör en sak. Result<T> i stället för exceptions.
- Pipeline behaviors (en gång för alla requests): Logging, Validation
  (FluentValidation), Authorization ([RequiresRole]), Audit (alla IPatientAccess-
  requests loggas, även läsning), Transaction (commands).
- Generiska CRUD-handlers: CreateEntityHandler<TEntity,TDto>, UpdateEntityHandler,
  GetByIdHandler, ListEntitiesHandler. Specifika handlers endast vid egna regler.
- Generisk IRepository<T>. PagedResult<T>. Specification-mönster för filter.
- TimelineQuery(patientId, types[], from, to) slår ihop alla kliniska tabeller till
  TimelineItem { Date, Type, Title, Details, UserId, VisitId, Status }, nyast först.

WEB (Blazor Server, MudBlazor): EN MAPP PER FUNKTION
ClinicBooking.Web/
  Layout/ (MainLayout.razor + .razor.cs)
  Features/
    Sidebar/ (NavMenu.razor + .razor.cs)
    Dashboard/
    Patients/ {PatientList, PatientPicker ("Välj patient"-dialog), PatientDetails, PatientEdit}
    Journal/ {JournalPage + Tabs/ med en mapp per flik}
    Dictation/ Compare/ MedicationOverview/ Settings/
  Shared/ (återanvändbara komponenter)
  Services/ (SelectedPatientState, MicrophoneService, NotificationService)
  wwwroot/js/microphone.js (endast mikrofon via getUserMedia + JS interop)
Regler:
- Varje .razor har code-behind (.razor.cs). Ingen logik i markup.
- Komponenter anropar IMediator, aldrig DbContext.
- SelectedPatientState: scoped, endast i minnet, event OnChange.
- Spela in-knappen är inaktiverad tills patient är vald.
- "Om patient" heter "Välj patient". Vald patient visas i headern och under
  "Selected Microphone" (namn, födelsedatum, id).
- Inloggning: cookie-auth för Blazor via ICurrentUser-abstraktion (SITHS/BankID senare).
  JWT behålls i API:t. Roller: Admin, Behandlare, Läsbehörig. Alla sidor [Authorize].
  Kestrel lyssnar endast på localhost.
- Personnummer maskeras i listor (ÅÅÅÅMMDD-XXXX), visas helt i detaljvy (loggas).
- Inga patientdata i loggar.

ÅTERANVÄNDBARA KOMPONENTER (Shared/), bygg en gång
DataTable<TItem> (sök, sortering, sidindelning, tom-state), EntityDialog<TModel>,
ConfirmDialog, PageHeader, SectionCard, StatusChip, EmptyState, LoadingState,
Timeline<TItem>, PatientBanner (namn, ålder, maskerat personnummer, varningar,
allergier), CodeBadge (ICD-10/ATC/SNOMED), ReadOnlyField/FieldGroup.
Journal-flikarna bygger på DataTable<T> + EntityDialog<T>. Ingen tabell- eller
dialogkod skrivs två gånger.

JOURNAL-FLIKEN (viktigast)
PatientBanner överst, flikar: Översikt, Tidslinje, Diagnoser, Mediciner, Allergier,
Besök, Mätvärden, Diktat/Anteckningar, Vaccinationer, Åtgärder, Remisser, Dokument.
- Översikt: aktuella diagnoser, aktiva mediciner, allergier, senaste mätvärden,
  senaste anteckning.
- Tidslinje: filter på typ och datum, sök, nyast först.
- Varje flik har växlare "Aktuellt" / "Hela historiken" (historik visar avslutade
  och ersatta rader).
- Lazy-loading per flik. Läsning loggas i AuditLog.

ClinicBooking.Medicine (SEPARAT csproj, hit kopplas AI)
  Terminology/ (ICodeSystem, Icd10SeCatalog, AtcCatalog, SnomedLookup från lokal CSV/JSON)
  Safety/ (AllergyChecker, InteractionChecker med regler i data, DuplicateTherapyChecker)
  Ai/Ports/ (ITranscriber, ITextStructurer, IMedicalTermNormalizer, ISummarizer)
  Ai/Adapters/ (PythonAsrTranscriber, OllamaTextStructurer, FakeTranscriber, FakeTextStructurer)
  Ai/Prompts/ (versionsmärkta promptfiler)
  DependencyInjection.cs: AddMedicine(config), adapter väljs i konfiguration
  ("Ai:Transcriber": "Fake" | "PythonAsr"). Börja med Fake.
AI-förslag är alltid utkast. Behandlaren granskar och signerar. Spara RawText,
EditedText, modell och version.

DIKTAT
Mikrofon via JS interop (getUserMedia + AudioWorklet, enumerateDevices). Ljud strömmas
via SignalR (DictationHub) till servern, som anropar ITranscriber. Webbläsaren pratar
aldrig direkt med Python. Ljud sparas inte som standard.

README.md I VARJE MAPP (obligatoriskt), mall:
  # <Mappnamn> / ## Syfte / ## Innehåll (fil för fil) / ## Hur den används /
  ## Beroenden / ## Designbeslut / ## Status (✔ klart, ◻ kvar, ⚠ problem)
Uppdatera README i samma ändring som koden. Fas är inte klar utan README.
Rot-README beskriver hur allt startas lokalt. "How to start.md" skrivs när allt är klart.

KODKVALITET
DRY, SOLID, nullable på, warnings as errors, .editorconfig, Directory.Build.props,
Directory.Packages.props, inga magic strings (konstanter för roller/policies/kodsystem),
async med CancellationToken, XML-doc på publika gränssnitt.

FASER (fortsätt från din nuvarande, stoppa och rapportera efter varje)
Fas 1  SharedKernel, nya projekt, tom Web med layout
Fas 2  Domain: alla entiteter, värdeobjekt, domäntester
Fas 3  Infrastructure: DbContexts, konfigurationer, migrationer, generiska repos,
       seed från CSV, audit-interceptor
Fas 4  Application: behaviors, generiska CRUD-handlers, Patient- och Timeline-queries
Fas 5  Web: layout, Sidebar, Dashboard, Shared-komponenter, inloggning
Fas 6  Patients: lista, "Välj patient", detaljer, skapa/ändra, SelectedPatientState
Fas 7  Journal: alla flikar + tidslinje
Fas 8  Medicine: terminologi, säkerhet, AI-portar + Fake-adaptrar
Fas 9  Dictation: mikrofon, SignalR, signering, Compare
Fas 10 Riktig Python-ASR + Ollama via adaptrar, slutlig README-genomgång
Efter varje fas: bygg, kör tester, uppdatera README, lista ändringar och det som återstår.
Ändra inget utanför aktuell fas.

ARBETSSÄTT
Fråga bara om något blockerar. Annars anta, skriv antagandet i README under
"Designbeslut" och fortsätt. Endast påhittad data.
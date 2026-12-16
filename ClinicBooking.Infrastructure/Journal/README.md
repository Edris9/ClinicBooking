# Journal
## Syfte
Separat persistens för journalen utan ändringar i bokningsdatabasen.
## Innehåll
- `PatientDbContext.cs`: patientidentiteter och tillhörande data.
- `ClinicDbContext.cs`: kliniska journalobjekt och logghändelser.
- `JournalDesignTimeFactories.cs`: modeller för migrationsgenerering utan lösenord.
- `JournalRepository.cs`: generiskt journalrepository med domänstyrd mjukradering.
- `JournalSqlConnection.cs`: anslutningar till de två tillåtna journaldatabaserna.
- `JournalAuditInterceptor.cs`: granskningshändelser och skydd mot hård radering.
- `Migrations`: separata SQL Server-migrationer och migrationsassembly.
- `Seed`: idempotent Development-import från CSV.
## Hur den används
Konfigurera varje DbContext med sin egen SQL Server-anslutning.
## Beroenden
Domain, SharedKernel och Entity Framework Core.
## Designbeslut
Patientdata och kliniska data lagras separat och kopplas endast med patientens GUID.
SQL Server tillåter inte främmande nycklar mellan databaserna; applikationslagret
måste validera patientreferenser vid framtida skrivningar. Skrivningar auditeras
i samma databas som ändringen. SQL-triggers skyddar loggarna mot ändring och radering.
## Status
✔ SQL Server-migrationer, seed och audit för skrivningar är verifierade.
◻ Läsloggning och autentiserad användarhantering tillkommer senare.

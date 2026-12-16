# Migrations
## Syfte
Håller journalens databasmigrationer separerade.
## Innehåll
- `Patient`: migrationer för patientidentiteter.
- `Clinic`: migrationer för kliniska data.
- `ClinicBooking.Journal.Migrations.csproj`: separat migrationsassembly.
## Hur den används
Välj uttryckligen rätt DbContext vid EF Core-kommandon.
## Beroenden
Entity Framework Core och journalens DbContexts.
## Designbeslut
Bokningsdatabasens migrationer ändras inte. En separat assembly undviker
namnkollision med bokningens befintliga `ClinicDbContext`-snapshot.
## Status
✔ Migrationerna har körts mot de separata SQL Server-databaserna.

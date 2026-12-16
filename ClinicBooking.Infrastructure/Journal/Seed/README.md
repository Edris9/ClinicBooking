# Seed
## Syfte
Importerar enbart syntetiska CSV-data i Development.
## Innehåll
- `CsvSeedReader.cs`: läser CSV-fält och kontrollerar kolumner.
- `JournalSeedService.cs`: validerar och importerar journaldata idempotent.
- `JournalSeedResult.cs`: sammanfattar antal och avvikelser.
## Hur den används
Webbskalet kör seed efter migrationer med data från repositoryts `data\`-mapp.
## Beroenden
Journalens DbContexts och .NET hosting.
## Designbeslut
Testidentiteter importeras som reservnummer. Saknad substans kopieras från
läkemedelsnamn; saknad modell anges som `seed-import` och version som `n/a`.
Loggar innehåller antal och orsaker, inte namn eller personnummer.
## Status
✔ SQL Server-import och upprepad körning har verifierats.

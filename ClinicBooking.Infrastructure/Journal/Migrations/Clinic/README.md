# Clinic
## Syfte
Migrationer för ClinicDB_v2.
## Innehåll
- `InitialClinicalJournal`: första schemat för kliniska poster.
- `ProtectClinicalAudit`: append-only-skydd för auditloggen.
- `ClinicalReplacementForeignKeys`: främmande nycklar för ersättningsposter.
- `PhaseJournalChangeProposals`: tabeller för granskningsförslag och föreslagna ändringar.
- `ClinicDbContextModelSnapshot.cs`: EF Core-modellens snapshot.
## Hur den används
Ange journalens `ClinicDbContext` vid migrationskommandon.
## Beroenden
Journalens ClinicDbContext och EF Core.
## Designbeslut
Databasen är separat från bokningsdatabasen.
## Status
✔ Schemat har verifierats mot SQL Server.

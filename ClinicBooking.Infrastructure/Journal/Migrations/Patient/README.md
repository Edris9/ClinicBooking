# Patient
## Syfte
Migrationer för PatientDB_v2.
## Innehåll
- `InitialPatientJournal`: första schemat för journalpatienter.
- `ProtectPatientAudit`: append-only-skydd för auditloggen.
- `PatientDbContextModelSnapshot.cs`: EF Core-modellens snapshot.
## Hur den används
Ange journalens `PatientDbContext` vid migrationskommandon.
## Beroenden
PatientDbContext och EF Core.
## Designbeslut
Inga bokningstabeller ingår.
## Status
✔ Schemat har verifierats mot SQL Server.

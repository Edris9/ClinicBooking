# Journal Application

## Syfte
MediatR-kontrakt, queries, commands och pipeline för journalens användningsfall.

## Struktur
- `Common`: resultat, paging, requestmarkörer och portkontrakt.
- `Behaviors`: logging, validering, behörighet, patientaudit och transaktioner.
- `Patients`: patientsökning och patientdetaljer.
- `Timeline`: sammanslagen patienthistorik.
- `Records`: generiska CRUD-handlers för journalposter.

## Regler
Förväntade fel returneras som `Result<T>`. Kliniska ändringar skapar en ny rad och
ersättningskedja. Signerade anteckningar rättas med addendum.


# ClinicBooking.Domain
## Syfte
Innehåller befintliga bokningsentiteter och domänregler för den nya journalen.
## Innehåll
- Entities: befintliga entiteter för bokning, patienter och användare.
- Enums: befintliga statusvärden.
- Interfaces: befintliga repository- och tjänstekontrakt.
- Journal: påbörjade journal- och identitetsregler.
- ClinicBooking.Domain.csproj: domänprojektets beroenden.
## Hur den används
Application refererar Domain; journalreglerna finns i namnrymden `ClinicBooking.Domain.Journal`.
## Beroenden
Refererar SharedKernel; används av Application och Infrastructure.
## Designbeslut
Befintliga heltalsnycklar och patientens koppling till bokningar behålls.
Journalpatienten är en separat GUID-baserad entitet utan koppling till bokningspatienten.
## Status
◻ Domänobjekten finns; databaslagring tillkommer i Fas 3.

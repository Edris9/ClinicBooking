# src
## Syfte
Innehåller nya kompletterande projekt i ClinicBooking-lösningen.

## Innehåll
- ClinicBooking.SharedKernel: gemensamma basklasser och Result/paginering.
- ClinicBooking.Web: Blazor Server-gränssnittet.
- ClinicBooking.Medicine: tomt projektskal för senare medicin- och AI-tjänster.
- Directory.Build.props och Directory.Packages.props: gemensamma bygg- och paketinställningar.

## Hur den används
Öppna projektkatalogerna från `ClinicBooking.sln` och bygg fasvis.

## Beroenden
Inga källprojekt får referera uppåt utanför de föreskrivna Clean Architecture-lagren.

## Designbeslut
Nya journalfunktioner placeras i separata projektdelar enligt modular monolith.
De befintliga projekten ligger kvar i repots rot; dessa inställningar gäller endast nya projekt under src.

## Status
◻ Fler projekt tillkommer i senare faser.

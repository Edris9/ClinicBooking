# ClinicBooking.SharedKernel
## Syfte
Tillhandahåller gemensamma typer som kan återanvändas av alla lager.

## Innehåll
- Entity.cs: Entity och mjukraderings-/granskningsgränssnitt.
- IClock.cs: klockabstraktion och SystemClock.
- Guard.cs: gemensamma argumentkontroller.
- ValueObject.cs: värdeobjektbas.
- PagedQuery.cs: pagineringstyper.
- Result.cs: Result<T>, Result och Error.

## Hur den används
Referera projektet från domän-, application- och infrastrukturlager.

## Beroenden
Inga externa projektberoenden; endast .NET Standardbibliotek.

## Designbeslut
SharedKernel hålls enkelt och saknar medicinska eller UI-specifika typer.

## Status
✔ klart

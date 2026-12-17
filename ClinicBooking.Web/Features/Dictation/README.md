# Dictation

## Syfte

Ger en skrivskyddad överblick över vald patients journal och en stabil
startpunkt för ett framtida samtalsflöde.

## Innehåll

- Patientval via `PatientPicker`
- Patientöversikt via `PatientBanner`
- Lazy-laddade journalöversikter för alla registrerade entiteter
- Tomt gränssnitt för att starta och stoppa samtal samt visa transkription

## Hur den används

Öppna `/dictations`, välj en patient och expandera den journalpost som ska
läsas. Växla `Hela historiken` för att även läsa historiska poster.

## Beroenden

- `SelectedPatientState`
- `IJournalDescriptorRegistry`
- MediatR-frågor för journaldata
- MudBlazor
- `IConversationSession`

## Designbeslut

Sidan använder endast Queries; den har ingen skrivväg, CRUD-knapp eller
redigeringsdialog. Journalkomponenterna byggs från samma `EntityDescriptor<T>`
som vanliga journalvyn, men renderar `DataTable<T>` i skrivskyddat läge.
Varje sektion hämtas först när den öppnas. Samtalshanteringen ligger bakom
`IConversationSession`, vars nuvarande implementation avsiktligt bara visar
meddelandet `Ej kopplat ännu`.

## Status

Patient- och journalöversikten är aktiv. Mikrofon, live-transkription,
SignalR och AI-integration är inte kopplade än.

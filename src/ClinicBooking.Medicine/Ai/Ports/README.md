# Ports

## Syfte
Definiera tydliga gränssnitt mellan Medicine och kommande AI-implementationer.

## Innehåll
`ITranscriber`, `ITextStructurer` och `TranscriptionResult`.

## Hur den används
Användarna beror på portarna medan DI väljer konkret adapter.

## Beroenden
SharedKernel `Result` och journalens domänmodell för textstrukturering.

## Designbeslut
Portarna har inga modell-, native runtime-, paket- eller HTTP-beroenden.

## Status
Modell och Whisper.net-anrop återstår.

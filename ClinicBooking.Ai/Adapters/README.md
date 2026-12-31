# Adapters

## Syfte
Implementera AI-portarna med utbytbara C#-adaptrar.

## Innehåll
- `FakeTranscriber` returnerar ett deterministiskt testresultat.
- `WhisperNetTranscriber` laddar en konfigurerad GGML-modell och transkriberar
  16 kHz mono WAV med Whisper.net.

## Hur den används
`AddAi` väljer adapter via `Ai:Transcriber` (`Fake` eller `Whisper`).
Modellsökvägen och GPU-begäran kommer från `Ai:Whisper:ModelPath` och
`Ai:Whisper:UseGpu`. CUDA 12 provas före CPU-reserven.

## Beroenden
AI-portar, SharedKernel `Result`, NAudio och Whisper.net.

## Designbeslut
Modellen laddas först när den första transkriberingen startar och återanvänds
därefter. Saknad modell rapporteras som `Result.Failure`.

## Status
Whisper.net väljer CUDA 12 före CPU och loggar vilken runtime som laddades.

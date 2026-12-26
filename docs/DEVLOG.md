# Devlog

Short implementation diary for `TranscribeDotNet`.

## 2026-12-25 — Initial plan and scope
- Inspected the working minimal binding at `/home/mahdium/MISC/transcribe.cpp-dotnet` (ClangSharp-generated `Transcribe.cs`, net11 console app, Linux Vulkan native bundle).
- Inspected upstream `/tmp/transcribe.cpp` (C ABI in `include/transcribe.h`, role headers, `docs/bindings.md`, Swift/Python bindings).
- Picked Swift as the closest API-shape reference for C# (typed model/session/result/options/errors). Followed binding contracts from `docs/bindings.md`.
- Chose native packaging: standard .NET RID runtime-package layout (`runtimes/<rid>/native/`) + explicit overrides (`TRANSCRIBE_LIBRARY`, `TRANSCRIBE_ARTIFACT_DIR`), no runtime download.

## 2026-12-25 — Scaffold and generated bindings
- Created solution (`net11.0` only): `src/TranscribeDotNet`, `samples/TranscribeSample`, `tests/TranscribeDotNet.Tests`.
- Generated internal raw P/Invoke bindings with ClangSharpPInvokeGenerator into `Native/NativeMethods.g.cs`.
- Started with `transcribe.h` + `transcribe/langid.h`; later expanded to `diarize.h`, `vad.h`, `turn.h`.
- Added a reproducible script (`scripts/generate-bindings.sh`) and post-processed CS0649 warnings for generated structs.

## 2026-12-25 — Core managed API
- Added `TranscribeRuntime` (version, backend init, devices).
- Added `Model`/`Session`/`TranscribeStream` wrappers with IDisposable handles.
- Added typed records/enums for options/results (`Transcript`, segments/words/tokens, timings, limits, stream text/update).
- Added error mapping (`TranscribeException`, aborted/output-truncated partial-result exceptions).
- Implemented per-model compute lock and ASR stream lease (bindings contract).
- Implemented cancellation bridge using native abort callbacks and GCHandle-protected state (no throws across native boundary).

## 2026-12-25 — Real smoke test and logging
- Real test passed with local Vulkan bundle and whisper model:
  - model: `arch=whisper variant=whisper-large-v3-turbo backend=Vulkan0`
  - produced expected transcript from `/home/mahdium/desktop-audio.wav`.
- Added `TranscribeLog` to route/disable native logs via `transcribe_log_set`.
- Confirmed `TranscribeLog.Disable()` suppresses transcribe/ggml log sink output; direct GPU-driver stderr lines may still appear.

## 2026-12-25 — LangId, VAD, diarize, turn
- Added `LangIdSession` (info, run, allowed-label filtering, timings).
- Added `DiarizeSession`, `VadSession`, `TurnSession` wrappers.
- Real smoke checks:
  - LangId model (`ecapa_tdnn/lang-id-voxlingua107-ecapa`) returned `en` with high confidence; allowed-filter worked.
  - Wrong-role session creation on ASR model returned `UnsupportedRole` as expected.
- No local diarize/vad/turn model files were available for end-to-end inference.

## 2026-12-25 — Contract validation, tests, samples
- Added native contract validation in loader: validates `contract.json` version/header hash when present; also validates loaded `transcribe_version()` as fallback.
- Added unit tests for contract validation and option/error/partial-result behavior.
- Added `samples/LangIdSample` and `samples/StreamingSample`.
- Streaming sample tested against whisper model: model reported streaming `NotImplemented`; sample falls back to normal run.

## Current state
- Works for ASR and LangId with real local models on Linux x64 Vulkan.
- Diarize/VAD/TURN wrappers implemented but not end-to-end tested with real role models.
- Core library remains dependency-free; samples use `NAudio.Core`.

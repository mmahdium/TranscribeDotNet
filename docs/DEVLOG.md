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

## 2026-12-26 Lifecycle review fixes
- Reviewed the binding against `transcribe.h` and `docs/bindings.md`, then had a second pass judge the findings (WIKI 12 onward).
- `Dispose` on every session type and on `TranscribeStream` now takes the model gate and waits for an in-flight call. Before, `session.Dispose()` during `RunAsync` and `session.Run()` after `model.Dispose()` crashed with a segmentation fault (exit 139).
- Compute entry throws `ObjectDisposedException` on a disposed model and re-checks the session after taking the gate.
- Stream lease: released only when the stream is no longer ACTIVE or already ended. `TranscribeStream` goes through `Session.Handle`, and the lease records its owning session.
- VAD, TURN and diarize feed and flush raise `Busy` under an ASR stream lease. `DiarizeSession.BeginStream` takes the gate.
- `LangIdSession.Run` rejects an empty `allowed` list with `InvalidArgument`.
- Tests: native-free lifecycle tests in `LifecycleTests.cs`. Native smoke reruns in a sandbox: both crash scenarios exit 0 now, and `Dispose` waited for the in-flight run. Stream paths were not run against native, because no streaming-capable model was authorized for testing.

## 2026-12-27 Samples: Native AOT and streaming input
- Samples share `samples/Directory.Build.props` (`net11.0`, `PublishAot`). Each publishes to a native binary with zero IL warnings. The published binaries ran against the local Vulkan bundle and the whisper-large-v3-turbo model: `TranscribeSample` transcribed the full 124.6 s WAV (411 words) in about 5 s, `StreamingSample` took its fallback because the model cannot stream, and `LangIdSample` stopped at `UnsupportedRole` on the ASR model. No LANGID model was authorized for testing, so LangId inference was not run.
- The loader's resolver works under Native AOT (`TRANSCRIBE_ARTIFACT_DIR`), so the library needed no change.
- Removed `--artifact-dir` from the samples. It only reached `transcribe_init_backends` and could not make the loader find the library, so a run with that flag alone failed with `DllNotFoundException`.
- `StreamingSample` decodes and feeds the file in one-second chunks instead of loading it into one array first. Its feed loop was not run against native, because no streaming-capable model was authorized for testing.

## 2026-12-27 Review and compressed audio sample
- Strict review with the .NET skills: one shared abort callback in `Interop` replaces five copies, `Model` and `TranscribeLog` use `System.Threading.Lock`, unused usings and redundant project settings are gone. Checked afterwards: 38 unit tests, a native cancel after 1 s raises `TranscribeAbortedException` and the session runs again (managed and Native AOT), `System.Threading.Lock` keeps the reentrancy the old `Monitor` code relied on, and the Vulkan runtime pack still packs.
- Added `OggOpusSample` on `NAudio.SoundFile` (`SoundFileReader`, system libsndfile 1.2.2) for Ogg Vorbis and Opus, and `Mp3Sample` on `NLayer.NAudioSupport` 3.1.1 for MP3 with a fully managed decoder. The Native AOT binaries transcribe local MP3, Ogg Vorbis and Opus conversions of the test WAV to the same text.
- `LangIdSample` verified end to end as a Native AOT binary with the cached `lang-id-voxlingua107-ecapa-F16` (user authorized it on 2026-12-27): `en` scores 0.9998 of 107 labels, `--allowed en,fa,de` gives `allowed_mass` 0.9998, and an empty list is rejected with `InvalidArgument`.
- `NLayer.NAudioSupport` compared with `NAudio.SoundFile`: same decode code and output, publishes as Native AOT, no system dependency, MP3 only, and its reader also needs a seekable stream. MP3 therefore has its own sample without libsndfile, and Ogg and Opus keep `NAudio.SoundFile`.
- No HTTP upload streaming sample. `SoundFileReader(Stream)` takes a non-seekable stream, but libsndfile then fails to open every container format: WAV "No 'data' chunk marker", MP3 "Format not recognised", Ogg and Opus "Seek attempted on unseekable file type". `WaveFileReader` needs seek too. Only raw PCM can be streamed in as it arrives.
- Reviewer observations left open (source-only, not reproduced): `TranscribeLog.SetCallback` may be called after startup although `transcribe_log_set` is a startup-only call in native 0.x; a second `NativeStrings.AddStringArray` on the same instance would leak the first pin (no caller does); `Model.GetDevice()` returns `Index = -1` without documenting it; `Model.Tokenize` reports `NotImplemented` for a malformed vocab file too.

## Current state
- Works for ASR and LangId with real local models on Linux x64 Vulkan.
- Diarize/VAD/TURN wrappers implemented but not end-to-end tested with real role models.
- ASR stream paths (`TranscribeStream`) are covered by native-free tests only. The local whisper model reports no streaming support.
- Core library remains dependency-free. Samples use `NAudio.Core`, `NLayer.NAudioSupport` in `Mp3Sample` and `NAudio.SoundFile` in `OggOpusSample`, and publish as Native AOT binaries.

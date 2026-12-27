# AGENTS.md — TranscribeDotNet

## Read first
- Load the `ponytail` and `unslop` skills before making changes.
- Load the actually useful `dotnet-*` skills for the task (at minimum `dotnet-pinvoke` for interop changes; add `dotnet-aot-compat` when touching public API/packaging for trimming/AOT friendliness; add others only when relevant).
- Keep the project on **.NET 11 (`net11.0`) only**. Do not add older TFMs or downgrade packages unless the user explicitly asks.
- Use latest stable package/tool versions when adding/updating dependencies. The core library must stay dependency-free.

## Project goal
`TranscribeDotNet` is a high-quality .NET 11 C# binding for [`transcribe.cpp`](https://github.com/handy-computer/transcribe.cpp) (C ABI v0.6.0). It is meant to be published as a NuGet package later.

Goals:
- Clean, typed, idiomatic C# API (not a raw C dump).
- Safe native interop (correct signatures, lifetime, error handling).
- No runtime native downloads. Native libs are provided by RID runtime packages or by user-supplied artifact paths.
- Small, readable codebase that humans and agents can maintain.

## Repository layout
- `src/TranscribeDotNet/` — managed library (NuGet package).
  - `Native/NativeMethods.g.cs` — ClangSharp-generated internal P/Invoke declarations (raw ABI).
  - `Native/NativeLibraryLoader.cs` — resolves `transcribe` native library (`TRANSCRIBE_LIBRARY`, `TRANSCRIBE_ARTIFACT_DIR`, then normal .NET probing; preloads sibling `libggml*.so` from artifact dir).
  - `Native/NativeBootstrap.cs` — module initializer registering the DllImport resolver.
  - `Native/NativeStrings.cs` — UTF-8 string/pointer-array marshalling helper.
  - `Interop.cs` — UTF-8/ptr/status helpers and the shared native abort callback.
  - `Model.cs` / `Session.cs` / `TranscribeStream.cs` — ASR core.
  - `LangId.cs`, `Diarize.cs`, `Vad.cs`, `Turn.cs` — role sessions.
  - `Logging.cs` — native log callback/disable (`transcribe_log_set`).
  - `Enums.cs`, `ModelOptions.cs`, `Transcript.cs`, `TranscribeStatus.cs`, `TranscribeException.cs` — public types.
- `samples/TranscribeSample/` — minimal WAV ASR sample.
- `samples/StreamingSample/` — streaming ASR sample.
- `samples/LangIdSample/` — language ID sample.
- `samples/Mp3Sample/` — MP3 sample (`NLayer`, fully managed).
- `samples/OggOpusSample/` — Ogg/Opus sample (`NAudio.SoundFile`, needs the system libsndfile).
- `samples/FfmpegSample/` — any audio or video file, decoded by the host `ffmpeg` (reads 16 kHz mono PCM from its stdout).
- `samples/Directory.Build.props` — shared sample settings, including `PublishAot` (samples publish as Native AOT binaries).
- Samples may use third-party audio libs; the core library may not.
- `tests/TranscribeDotNet.Tests/` — tests.
- `scripts/generate-bindings.sh` — regenerates `NativeMethods.g.cs` from transcribe.cpp headers.
- `README.md`, `TODO.md`, `WIKI.md`, `LICENSE`.
- `docs/` — one article per topic, indexed in `docs/README.md`. Each article explains how its part works and lists what was checked against the native library and what is open.

## Upstream source of truth
- Upstream repo clone: `/tmp/transcribe.cpp/` (transcribe.cpp source, headers, docs, examples, bindings).
- If `/tmp/transcribe.cpp` does not exist, **STOP and ask the user to clone it** (do not guess API behavior):
  ```bash
  git clone --depth 1 https://github.com/handy-computer/transcribe.cpp.git /tmp/transcribe.cpp
  ```
- C ABI headers are authoritative:
  - `/tmp/transcribe.cpp/include/transcribe.h` (core ABI)
  - `/tmp/transcribe.cpp/include/transcribe/*.h` (roles/extensions)
  - `/tmp/transcribe.cpp/docs/bindings.md` (binding contracts)
  - `/tmp/transcribe.cpp/docs/` (role/model behavior)
- Native test bundle used locally (example): `/home/mahdium/MISC/transcribe.cpp-dotnet/transcribe-native-linux-x86_64-cpu-vulkan` (contains `libtranscribe.so`, `libggml*.so`, `contract.json`). Do not commit native binaries/models.

## How the binding works
- `NativeMethods.g.cs` is internal raw P/Invoke (`DllImport`, library name `transcribe`) generated from transcribe.cpp headers.
- Public API wraps native handles with IDisposable classes (`Model`, `Session`, `TranscribeStream`, role sessions).
- All native strings are copied at the boundary (`Marshal.PtrToStringUTF8` / UTF-8 alloc). Never expose borrowed native pointers as managed string lifetime.
- All struct params are initialized through native `*_init()` before use (`struct_size` contract). Do not zero-init and pass.
- Status codes map to `TranscribeException` (and partial-result exceptions for abort/truncated/repetition where applicable).
- Model compute is serialized with a per-model lock; ASR stream lease prevents conflicting run/stream operations (follow `docs/bindings.md` contract).
- Cancellation is bridged via native abort callback + GCHandle; callbacks must never throw across the native boundary.
- Logging is bridged via `TranscribeLog` (`transcribe_log_set`); null disables. Driver/backend stderr printed outside the log sink is not suppressible by this API.

## Code quality rules (enforced)
- Keep code clean, small, and obvious. No slop, no dead code, no speculative abstractions.
- Prefer the smallest correct change that fully solves the task (ponytail). Do not add features/options not asked for.
- Match existing naming/patterns. Public API is idiomatic C# (PascalCase, nullability, `ReadOnlySpan<float>` for PCM, records for immutable results, IDisposable for native handles).
- Keep raw native types/signatures internal. Public API must not leak `sbyte*`, native structs, or ClangSharp types.
- Do not add third-party packages to `src/TranscribeDotNet`. Third-party packages are allowed only in samples/tests when justified.
- Preserve thread-safety/lifetime rules from transcribe.cpp headers and `docs/bindings.md`.
- When adding a native call, check the header contract (ownership, nullability, status codes, bad-struct-size behavior, string lifetime) before coding.
- Handle errors explicitly. No swallowed exceptions except at native callback boundaries (where throwing is forbidden).
- No `unsafe` outside interop/wrapping code unless necessary; keep unsafe blocks tight.
- Keep docs/comments factual and short. Document non-obvious contracts, not obvious code.

## Interop rules
- Regenerate bindings with `./scripts/generate-bindings.sh /tmp/transcribe.cpp/include` when headers/API surface changes.
- Do not hand-edit generated `NativeMethods.g.cs` except through the generation script/post-processing.
- When adding a new role/extension header, include it in the generation script wrapper and `-t` list.
- Verify generated signatures after regeneration (bool/byte, pointer types, string params, struct names).
- Keep DllImport library name as `transcribe` (resolved by loader).
- For new manual interop, follow `dotnet-pinvoke` guidance: explicit marshalling, correct pointer-sized types, no buffer overruns, no mismatched alloc/free.

## Testing rules
- Run at least:
  ```bash
  dotnet build TranscribeDotNet.slnx -c Release
  dotnet test TranscribeDotNet.slnx -c Release
  ```
- Add/update tests for every behavior change that can be tested without native models (enum/status mapping, option validation, marshalling helpers, error mapping, result shaping).
- For changes touching native interop/runtime loading, also run a real smoke test with a local native bundle and model when available.
- Real smoke tests (examples). Publish the sample and run the published binary: a green `dotnet run` does not prove the Native AOT build works. The samples take no `--artifact-dir`; the loader alone finds the native library.
  ```bash
  export TRANSCRIBE_ARTIFACT_DIR=/path/to/transcribe-native-linux-x86_64-cpu-vulkan
  dotnet publish samples/TranscribeSample -c Release -r linux-x64
  ./samples/TranscribeSample/bin/Release/net11.0/linux-x64/publish/TranscribeSample /path/to/model.gguf /path/to/audio.wav
  ```
- LangId/VAD/diarize/turn end-to-end tests require matching role models; if unavailable, verify role creation + `UnsupportedRole` behavior and state that end-to-end model inference was not run.
- Never commit model files, audio test fixtures with unclear license, or native binaries.
- Do not claim tests passed unless they were run.

## Change checklist
- Read relevant upstream header/docs before changing API behavior.
- Keep `README.md`/`TODO.md` in sync when public capabilities change.
- Regenerate bindings if header coverage changed.
- Build + test.
- Add what a real run showed, and any new limit, to the matching article in `docs/`.
- Keep commits coherent (not too many tiny commits, not one giant dump).

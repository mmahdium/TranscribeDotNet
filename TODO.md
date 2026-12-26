# TODO

## API coverage
- [x] **Typed family extensions** (`whisper`/`parakeet`/`moonshine`/`voxtral`/`sortformer` etc.)
  - Generated bindings for extension headers (`extensions.h` umbrella).
  - Managed option objects initialize native ext structs (`*_ext_init`) and pass through run/stream/diarize params.
  - No generic/raw extension escape hatch exposed.
- [x] **Async convenience wrappers**
  - `Task` helpers (`RunAsync`/`RunBatchAsync`) run native calls off-thread and bridge `CancellationToken`.
  - Sync API remains the core.

## Native/runtime packaging
- [ ] **More runtime packages**
  - Add Linux CPU/CUDA/ROCm/Windows/macOS packages as builds become available.
  - Keep package naming consistent (`TranscribeDotNet.Runtime.<Rid>.<Backend>`).
- [x] **NuGet pack/publish workflow**
  - `dotnet pack` verified; README/license metadata set; symbols (`snupkg`) enabled for managed package.
  - Release checklist added to README; GitHub Actions trusted-publishing workflow publishes stable on Release / pre-release on manual dispatch.

## Quality
- [ ] **Integration tests with real fixtures**
  - Small opt-in tests (env-var gated) for ASR/langid using local native bundle + model paths.
  - Assert transcript/language basics, not brittle full-text goldens unless fixture is stable.
- [ ] **More unit tests**
  - Option-to-native mapping coverage (where testable without native lib).
  - Error mapping/partial-result behavior for stream/feed/batch paths.
  - Loader/contract path selection cases.
- [ ] **CI build/test workflow**
  - CI: restore/build/test on Linux.
  - Optional manual job for native smoke tests when artifacts/models are available.

## Done
- [x] ASR model/session/run/batch/streaming
- [x] LangId session + allowed-label filtering
- [x] Diarize session wrapper
- [x] VAD session wrapper
- [x] TURN session wrapper
- [x] Vocabulary prompt input
- [x] Native log callback/disable (`TranscribeLog`)
- [x] Native loader overrides (`TRANSCRIBE_LIBRARY`, `TRANSCRIBE_ARTIFACT_DIR`)
- [x] Contract validation (`contract.json` + loaded version check)
- [x] Device selection in `ModelOptions` (maps to `transcribe_model_load_params.device`)
- [x] Contract validation hardening (required fields/malformed JSON, abihash check in generation script)
- [x] Runtime NuGet package (`linux-x64` Vulkan) — packs native bundle into `runtimes/linux-x64/native/`; probing works without `TRANSCRIBE_ARTIFACT_DIR`
- [x] Unit tests for contracts/options/errors
- [x] ASR/LangId/Streaming samples
- [x] Real Linux x64 Vulkan smoke tests (ASR + LangId) and role unsupported-role smoke checks

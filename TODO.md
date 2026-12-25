# TODO

## API coverage
- [x] Managed wrappers for diarize role (`transcribe_diarize_*`)
- [x] Managed wrappers for VAD role (`transcribe_vad_*`)
- [x] Managed wrappers for TURN role (`transcribe_turn_*`)
- [ ] Typed family extension wrappers (whisper/parakeet/moonshine/voxtral/sortformer/etc.)
- [ ] Expose device selection in `ModelOptions` (select specific `transcribe_device`)
- [ ] Optional async wrappers (`Task`/`CancellationToken`-friendly streaming APIs)

## Native/runtime packaging
- [ ] Runtime NuGet package project for `linux-x64` Vulkan (`runtimes/linux-x64/native/`)
- [ ] Runtime packages for other RIDs/backends (linux CPU, CUDA/ROCm, Windows, macOS)
- [ ] Include/validate `contract.json` (version/header hash) during native load
- [ ] NuGet pack/publish workflow (metadata/icon/release notes)

## Quality
- [ ] Integration tests with real native bundle + small model/audio fixtures
- [ ] Streaming sample/example
- [ ] LangId sample/example
- [ ] More unit tests for option mapping and error/partial-result behavior
- [ ] CI build/test workflow

## Done
- [x] ASR model/session/run/batch/streaming
- [x] LangId session + allowed-label filtering
- [x] Vocabulary prompt input
- [x] Native log callback/disable (`TranscribeLog`)
- [x] Native loader overrides (`TRANSCRIBE_LIBRARY`, `TRANSCRIBE_ARTIFACT_DIR`)
- [x] Linux x64 Vulkan smoke test with real model/audio

# WIKI

Problems encountered during implementation and how they were fixed.

## 1) `/tmp/transcribe.cpp` disappeared
- **Problem:** The upstream clone in `/tmp` was gone after reboot.
- **Fix:** Asked user to reclone; used the recloned repo at `/tmp/transcribe.cpp`.
- **Rule:** If `/tmp/transcribe.cpp` is missing, stop and ask the user to clone it.

## 2) ClangSharp generated almost-empty bindings
- **Problem:** Generation produced only helper types (no transcribe symbols) when run from the wrong working directory / with non-matching traverse names.
- **Cause:** Traverse file matching depended on how headers were resolved.
- **Fix:** Run ClangSharp from the include directory (`pushd "$include_dir"`) and pass `-t` names matching the includes (`transcribe.h`, `transcribe/langid.h`, ...). Regenerated successfully.

## 3) Generation script wrote output to wrong path
- **Problem:** After `pushd` into include dir, the script used a relative output path, so it did not update the repo file.
- **Fix:** Set `out="$(pwd)/src/TranscribeDotNet/Native/NativeMethods.g.cs"` before `pushd`, then pass absolute `$out` to ClangSharp.

## 4) CS0649 warnings from generated structs
- **Problem:** Generated interop structs caused many `CS0649` (fields never assigned) warnings.
- **Fix:** Script patches generated file to add `#pragma warning disable CS0649` near the namespace. Do not hand-edit generated content beyond script post-processing.

## 5) Bool marshaling mismatch (byte vs bool)
- **Problem:** ClangSharp generated some C bool fields/returns as `byte`.
- **Fix:** Explicit conversions at the wrapper boundary (`!= 0` when reading, `(byte)(value ? 1 : 0)` when writing). Kept raw types internal.

## 6) Abort callback safety
- **Problem:** Native abort callback crosses into managed code and may be called from native threads.
- **Fix:** Used `[UnmanagedCallersOnly]` static callbacks, GCHandle for state, and `try/catch` to prevent exceptions crossing native boundary. Callback returns `byte` (0/1).

## 7) Streaming lease/lock bug risk
- **Problem:** ASR stream must hold model stream lease, but feed/finalize still need compute serialization.
- **Fix:** Split model lock usage: `EnterCompute` rejects when stream lease is active (for run/batch/start); `EnterStreamCompute` serializes compute without rejecting the active stream. Lease released on reset/finalize/failure/dispose.

## 8) NAudio sample read signature
- **Problem:** `ISampleProvider.Read(float[], int, int)` did not match NAudio.Core 3.4.0.
- **Fix:** Use `Read(Span<float>)` (`samples.Read(buffer.AsSpan())`).

## 9) Streaming unsupported on tested whisper model
- **Problem:** `BeginStream` returned `NotImplemented` for the tested whisper-large-v3-turbo model.
- **Fix:** Treated as engine/model capability limit. Streaming sample catches `NotImplemented` and falls back to normal `Run()` with a clear message.

## 10) Native log suppression scope
- **Problem:** User wanted ggml/transcribe logs suppressed/routed.
- **Fix:** Added `TranscribeLog.Disable()` / `SetCallback(...)` using `transcribe_log_set`.
- **Note:** This controls transcribe/ggml log sink messages. GPU driver/runtime lines printed directly to stderr may still appear.

## 11) Native contract/version mismatch protection
- **Problem:** Need to avoid loading incompatible native binaries.
- **Fix:** Loader validates `contract.json` (version + header_hash) when present before load and checks `transcribe_version()` after load as fallback. Expected values are pinned in `NativeContract`.

## 12) Native frees raced in-flight compute
- **Problem:** `Dispose` on sessions and streams freed native memory without waiting for the model gate. `session.Dispose()` during `RunAsync`, and `session.Run()` after `model.Dispose()`, crashed the process with a segmentation fault.
- **Fix:** Session and stream `Dispose` take the model gate, so they wait for the in-flight call. A run that already started computes finishes and returns its result. Compute entry throws `ObjectDisposedException` on a disposed model and re-checks the session after taking the gate.

## 13) Stream lease released too early, kept too long
- **Problem:** `Feed` released the lease and the abort callback on rejected input, although native keeps the stream ACTIVE. `TranscribeStream` cached the session pointer, so it used freed memory after `Session.Dispose`, and it reset the session on `Dispose` even after the stream had ended.
- **Fix:** The lease is released only when the stream is no longer ACTIVE or already ended. The stream reads the session handle through the session, which throws after disposal. The model lease records its owning session, so a stale stream cannot release another session's lease.

## 14) Role stream calls under an ASR lease
- **Problem:** VAD, TURN and diarize feed and flush waited behind ASR stream compute instead of raising `Busy`, as `docs/bindings.md` requires. `DiarizeSession.BeginStream` took no lock.
- **Fix:** Those calls use `EnterCompute`, which raises `TranscribeBusyException` under a lease. `BeginStream` takes the gate for the call.

## 15) Empty `allowed` list in LangId
- **Problem:** An empty list became a NULL pointer, which native reads as every label. `docs/bindings.md` requires `InvalidArgument`.
- **Fix:** `LangIdSession.Run` throws before the native call. Pass `null` for every label.

## 16) Samples could not find the native library with `--artifact-dir`
- **Problem:** The samples took `--artifact-dir`, but it only reached `transcribe_init_backends`. The loader resolves the library before that call and only looks at `TRANSCRIBE_LIBRARY`, `TRANSCRIBE_ARTIFACT_DIR` and the default probing paths, so the flag alone ended in `DllNotFoundException`.
- **Fix:** Removed the flag. The samples call `InitBackends()` and the loader alone finds the library.

## 17) Decoding audio from a non-seekable stream
- **Problem:** An HTTP upload body or response stream cannot seek. `NAudio.Wave.WaveFileReader` throws `NotSupportedException` on it, and `NAudio.SoundFile.SoundFileReader` opens it but libsndfile rejects every container format (WAV, MP3, Ogg Vorbis, Opus).
- **Fix:** None in the samples. Files decode from a seekable file stream; only raw PCM can be fed in as it arrives.

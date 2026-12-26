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

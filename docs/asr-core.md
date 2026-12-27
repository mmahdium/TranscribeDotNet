# ASR core

`TranscribeRuntime`, `Model` and `Session` are the path every transcription takes. They live in `TranscribeRuntime.cs`, `Model.cs` and `Session.cs`.

## Startup

`TranscribeRuntime.InitBackends()` registers the compute backends that the runtime package or the bundle provides. `InitBackends(artifactDir)` takes them from a directory instead. Call one of them before the first model load, since `ModelOptions.DeviceIndex` is looked up among the registered devices. `TranscribeRuntime.GetDevices()` lists those devices with name, kind and free memory. `Version` and `VersionCommit` report the native build.

## Loading a model

`Model.Load(path, options)` calls `transcribe_model_load_file` with a `transcribe_model_load_params` built from `ModelOptions`. A null model pointer from native code is reported as a `Backend` error. The returned `Model` owns the pointer until `Dispose`.

The model exposes what native code knows about it. `Arch`, `Variant` and `BackendName` are strings, and `Roles` is a flags value. `GetCapabilities()` returns the languages the model accepts, its sample rate, feature flags such as streaming support, and the longest audio it takes. `Supports(feature)` answers for one feature, `GetMetadata(key)` reads a GGUF metadata value, and `Tokenize(text)` returns token IDs.

`Tokenize` starts with a buffer of at least 256 IDs. A negative return from native code is the required size, so the call repeats with a larger buffer. `int.MinValue` means the model has no tokenizer and throws `NotImplemented`.

## Running transcription

`model.CreateSession(options)` creates a `Session` through `transcribe_session_init`. `session.Run(pcm, options)` then works in this order.

1. It enters the model gate and checks that the session is still alive. See [Lifecycle and threading](lifecycle-and-threading.md).
2. It installs the abort callback for `RunOptions.CancellationToken`. See [Async and cancellation](async-and-cancellation.md).
3. It pins the PCM for the length of the call, builds `transcribe_run_params` from the options, and calls `transcribe_run` with the sample count.
4. It reads the result, or throws for a non-OK status. See [Errors](errors.md).

The PCM is 16 kHz mono float32 in [-1, 1]. Native code reads it during the call and keeps no pointer afterwards.

## The result

`Session.ReadTranscript` builds the `Transcript` from the session's getters after the run, inside the gate. A `Transcript` holds `Text`, `RawText`, `DetectedLanguage`, the `TimestampKind` the model returned, lists of `Segment`, `Word`, `Token` and `SpeakerSegment`, and `Timings`. Every string is copied to managed memory at that point. The getters return no status code, so a failed getter cannot be told from an empty result.

## Batch

`session.RunBatch(utterances, options)` runs several buffers in one native call. Every array is pinned with a `GCHandle`, so native code sees a stable pointer array for the length of the call. The result is one `BatchResult` per utterance, each with its own status, transcript and error. A failure of the whole call throws at once.

## Diagnostics

| Member | Reports |
| --- | --- |
| `WasAborted`, `WasTruncated` | Whether the last run ended through a cancel or through a limit. |
| `GetLimits()` | The effective context size, the longest audio and the KV cache size in bytes. |
| `GetTimings()`, `ResetTimings()` | The load, mel, encode and decode times of the last run. |
| `GetWhisperChunkTraces()` | One trace per whisper chunk with the temperature, the fallbacks and the thresholds that fired. |

`GetTimings` does not check disposal. A run that is finishing reads its timings while a concurrent `Dispose` waits for the gate.

## Checked

The first native run on 2026-12-25 loaded whisper-large-v3-turbo on the Vulkan backend and produced the expected transcript for the test WAV. On 2026-12-27 the published `TranscribeSample` transcribed the full 124.6 s WAV to 411 words in about 5 s on Vulkan. On 2026-12-26 the same WAV took about eight times its own length on the CPU backend.

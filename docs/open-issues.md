# Open issues

What is untested, unresolved or left as is, with the article that has the details.

## Not tested with a native library

- ASR streaming. The feed and finalize path of `TranscribeStream` has only native-free tests. whisper-large-v3-turbo reports no streaming support on native 0.6.0, and no streaming-capable model has been available. [Streaming](streaming.md)
- VAD, turn detection and diarization have never run with a real model. [Role sessions](roles.md)
- No runtime identifier other than `linux-x64` has been built, and only the Vulkan backend was tested. [Native AOT](native-aot.md) and [Packaging](packaging.md)

## Left open after reviews

These come from reading the source. None was reproduced.

- `TranscribeLog.SetCallback` can be called after startup, although native 0.x allows the log sink to change at startup only. [Logging](logging.md)
- A second `NativeStrings.AddStringArray` on the same instance would leak the first pin. No caller does it. [Options and extensions](options-and-extensions.md)
- `Model.GetDevice()` returns a `TranscribeDeviceInfo` with `Index` set to -1, and nothing documents that.
- `Model.Tokenize` reports `NotImplemented` for a malformed vocabulary file as well as for a model without tokenization.

## Limits of the samples

- The sample decoders need a seekable stream, so no sample decodes an HTTP upload as it arrives. [Samples](samples.md)
- `FfmpegSample` has no way to pick an audio track. [ffmpeg sample](ffmpeg-sample.md)

## Not automated

- Integration tests with a real bundle and model, more unit tests, and a CI workflow. [Testing](testing.md)
- Runtime packages for other platforms and backends. [Packaging](packaging.md)

## Crash at process exit on long input

Seen on 2026-12-27 with the published Native AOT samples, the Vulkan bundle and whisper-large-v3-turbo.

| Sample and input | Runs that crashed |
| --- | --- |
| `FfmpegSample`, full 124.6 s WAV | 2 of 8 |
| `TranscribeSample`, full 124.6 s WAV | 1 of 8 |
| `FfmpegSample`, 12 s inputs | 0 of 9 |

The transcript is complete every time. The process then ends with SIGSEGV, exit code 139, or with SIGABRT, exit code 134. `coredumpctl` captured four of these crashes, and all four core dumps show the same picture. The thread that faults is inside the NVIDIA driver 620.85.02, in `libnvidia-glvkspirv` called from `libnvidia-glcore`. The main thread is in the C library's `exit()`, running an exit handler from `libLLVM.so`, after `Main` returned. Every `Dispose` had finished by then.

A thread of the driver was still running while the exit handlers ran. The crash is in the driver and not in this repository, and nothing was changed for it. A script that checks the exit code of a sample can see 139 or 134 although the transcript is complete. Inputs of 12 s did not show the crash.

It has not been tried whether ending the process without exit handlers avoids the crash.

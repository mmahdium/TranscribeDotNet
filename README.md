# TranscribeDotNet

.NET 11 bindings for [transcribe.cpp](https://github.com/handy-computer/transcribe.cpp) (v0.6.0 C ABI).

The managed package exposes a small, typed API over the native `libtranscribe` library. Native binaries are not downloaded at runtime.

## Status

- Target: `net11.0`
- Platform tested first: Linux x64 (Vulkan build)
- v1 API: ASR (run/batch/streaming), language ID, diarization, VAD, turn detection

## Install

```bash
dotnet add package TranscribeDotNet
dotnet add package TranscribeDotNet.Runtime.LinuxX64.Vulkan # Linux x64 (CPU+Vulkan) native runtime
# or
dotnet add package TranscribeDotNet.Runtime.LinuxX64.Cuda   # Linux x64 (CUDA) native runtime
```

- [TranscribeDotNet on NuGet](https://www.nuget.org/packages/TranscribeDotNet)
- [TranscribeDotNet.Runtime.LinuxX64.Vulkan on NuGet](https://www.nuget.org/packages/TranscribeDotNet.Runtime.LinuxX64.Vulkan) (native `libtranscribe` + `ggml` for Linux x64, CPU+Vulkan)
- [TranscribeDotNet.Runtime.LinuxX64.Cuda on NuGet](https://www.nuget.org/packages/TranscribeDotNet.Runtime.LinuxX64.Cuda) (native `libtranscribe` + `ggml` for Linux x64, CUDA; requires compatible NVIDIA/CUDA drivers)

Runtime packages place native libraries under `runtimes/linux-x64/native/` so normal .NET probing works without `TRANSCRIBE_ARTIFACT_DIR`. You can also provide the native library yourself (see below).

## Native library

The loader resolves `libtranscribe` in this order:

1. `TRANSCRIBE_LIBRARY` — full path to `libtranscribe.so` / `transcribe.dll` / `libtranscribe.dylib`
2. `TRANSCRIBE_ARTIFACT_DIR` — directory containing `libtranscribe` and sibling `ggml` libs
3. Normal .NET native probing (including `runtimes/<rid>/native/`)

For local development with a transcribe.cpp release bundle:

```bash
export TRANSCRIBE_ARTIFACT_DIR=/path/to/transcribe-native-0.6.0-linux-x86_64-cpu-vulkan
```

## Runtime NuGet packages (Linux x64)

Pack a runtime package from a transcribe.cpp native bundle (extracted release artifact):

```bash
# Vulkan
dotnet pack src/TranscribeDotNet.Runtime.LinuxX64.Vulkan/TranscribeDotNet.Runtime.LinuxX64.Vulkan.csproj -c Release \
  -p:NativeArtifactDir=/path/to/transcribe-native-linux-x86_64-cpu-vulkan -o ./artifacts

# CUDA
dotnet pack src/TranscribeDotNet.Runtime.LinuxX64.Cuda/TranscribeDotNet.Runtime.LinuxX64.Cuda.csproj -c Release \
  -p:NativeArtifactDir=/path/to/transcribe-native-linux-x86_64-cuda -o ./artifacts
```

`NativeArtifactDir` can also come from `TRANSCRIBE_ARTIFACT_DIR`. The package puts native libs under `runtimes/linux-x64/native/` so normal .NET probing works without `TRANSCRIBE_ARTIFACT_DIR`.

## Logging

Native transcribe.cpp/ggml logs go to stderr by default. You can disable them or route them:

```csharp
using TranscribeDotNet;

TranscribeLog.Disable();
// or:
TranscribeLog.SetCallback((level, message) => Console.Error.WriteLine($"[{level}] {message}"));
```

Set the callback before `TranscribeRuntime.InitBackends()` / model load to capture backend-loading logs. (Messages printed directly to stderr by GPU drivers are outside this callback.)

## Usage

```csharp
using TranscribeDotNet;

TranscribeRuntime.InitBackends(); // or InitBackends(artifactDir)

using var model = Model.Load("/path/to/model.gguf"); // or: new ModelOptions { DeviceIndex = 0 }
using var session = model.CreateSession();

float[] pcm = /* 16 kHz mono float32 samples in [-1, 1] */;
Transcript result = session.Run(pcm, new RunOptions
{
    Language = "en", // null = autodetect when supported
});

Console.WriteLine(result.Text);
```

Streaming:

```csharp
using var stream = session.BeginStream(new RunOptions(), new StreamOptions());
stream.Feed(chunk1);
stream.Feed(chunk2);
stream.FinalizeStream();
Console.WriteLine(stream.GetText().CommittedText);
```

Language ID (for a LANGID model):

```csharp
using var model = Model.Load("/path/to/lang-id-model.gguf");
using var langId = model.CreateLangIdSession();
var result = langId.Run(pcm);

foreach (var c in result.Candidates.Take(5))
    Console.WriteLine($"{c.Code}\t{c.Probability:F4}\t{c.Name}");
```

## Samples

```bash
# ASR
dotnet run --project samples/TranscribeSample -c Release -- \
  /path/to/model.gguf /path/to/audio.wav --artifact-dir /path/to/transcribe-native

# Streaming (falls back if the model has no streaming support)
dotnet run --project samples/StreamingSample -c Release -- \
  /path/to/model.gguf /path/to/audio.wav --artifact-dir /path/to/transcribe-native

# Language ID
dotnet run --project samples/LangIdSample -c Release -- \
  /path/to/langid-model.gguf /path/to/audio.wav --artifact-dir /path/to/transcribe-native --allowed en,fa,de
```

Samples read WAV audio with `NAudio.Core` and resample to 16 kHz mono before calling the library.

## Build

```bash
dotnet build TranscribeDotNet.slnx -c Release
```

## Release checklist

- Bump `<Version>` in both `.csproj` files (managed + runtime package).
- If the transcribe.cpp ABI changed: regenerate bindings, update `NativeContract.ExpectedVersion`/`ExpectedHeaderHash`, and update the native bundle URL in `.github/workflows/release.yml`.
- `dotnet build TranscribeDotNet.slnx -c Release && dotnet test TranscribeDotNet.slnx -c Release`
- Smoke test with a real native bundle + model.
- Publish a GitHub Release tag `vX.Y.Z` (stable NuGet publish). Manual workflow dispatch publishes a `-dev.<sha>` pre-release.

## Regenerate bindings

Bindings are generated from the upstream `transcribe.cpp` headers with ClangSharpPInvokeGenerator:

```bash
./scripts/generate-bindings.sh /path/to/transcribe.cpp/include
```

## License

MIT (same as transcribe.cpp). See [LICENSE](LICENSE).

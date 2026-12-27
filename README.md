# TranscribeDotNet

.NET 11 bindings for [transcribe.cpp](https://github.com/handy-computer/transcribe.cpp) (speech-to-text) over the v0.6.0 C ABI.

The package exposes a typed API over the native `libtranscribe` library. It never downloads native binaries.

## Status

- Targets `net11.0` and is Native AOT compatible.
- Tested on Linux x64 with the Vulkan runtime.
- The API covers ASR (run, batch and streaming), language ID, diarization, VAD and turn detection.

## Install

```bash
dotnet add package TranscribeDotNet
dotnet add package TranscribeDotNet.Runtime.LinuxX64.Vulkan # Linux x64, CPU and Vulkan
# or
dotnet add package TranscribeDotNet.Runtime.LinuxX64.Cuda   # Linux x64, CUDA
```

- [TranscribeDotNet](https://www.nuget.org/packages/TranscribeDotNet): the managed library.
- [TranscribeDotNet.Runtime.LinuxX64.Vulkan](https://www.nuget.org/packages/TranscribeDotNet.Runtime.LinuxX64.Vulkan): native `libtranscribe` and `ggml` for Linux x64, CPU and Vulkan.
- [TranscribeDotNet.Runtime.LinuxX64.Cuda](https://www.nuget.org/packages/TranscribeDotNet.Runtime.LinuxX64.Cuda): native `libtranscribe` and `ggml` for Linux x64, CUDA. Needs a compatible NVIDIA driver.

The runtime packages put the native libraries under `runtimes/linux-x64/native/`. .NET finds them without more configuration.

## Native library

The loader searches for `libtranscribe` in this order:

1. `TRANSCRIBE_LIBRARY` holds the full path to `libtranscribe.so`, `transcribe.dll` or `libtranscribe.dylib`.
2. `TRANSCRIBE_ARTIFACT_DIR` holds a directory that contains `libtranscribe` and its sibling `ggml` libraries.
3. Default .NET probing, which includes `runtimes/<rid>/native/`.

To use a transcribe.cpp release bundle:

```bash
export TRANSCRIBE_ARTIFACT_DIR=/path/to/transcribe-native-0.6.0-linux-x86_64-cpu-vulkan
```

## Usage

```csharp
using TranscribeDotNet;

TranscribeRuntime.InitBackends(); // or InitBackends(artifactDir)

using var model = Model.Load("/path/to/model.gguf"); // or new ModelOptions { DeviceIndex = 0 }
using var session = model.CreateSession();

float[] pcm = /* 16 kHz mono float32 samples in [-1, 1] */;
Console.WriteLine(session.Run(pcm, new RunOptions { Language = "en" }).Text);
```

The library takes 16 kHz mono float32 PCM in [-1, 1]. `samples/TranscribeSample` shows how to decode and resample a WAV file with NAudio. A `null` language asks the model to detect it, when the model supports that.

Streaming:

```csharp
using var stream = session.BeginStream(new RunOptions(), new StreamOptions());
stream.Feed(chunk1); // any non-empty chunk of PCM
stream.Feed(chunk2);
stream.FinalizeStream();
Console.WriteLine(stream.GetText().CommittedText);
```

`BeginStream` throws a `TranscribeException` with `Status == TranscribeStatus.NotImplemented` when the model cannot stream.

Language ID (for a LANGID model):

```csharp
using var model = Model.Load("/path/to/lang-id-model.gguf");
using var langId = model.CreateLangIdSession();
var result = langId.Run(pcm);

foreach (var c in result.Candidates.Take(5))
    Console.WriteLine($"{c.Code}\t{c.Probability:F4}\t{c.Name}");
```

## Samples

Each sample is a console app published as a Native AOT binary:

```bash
dotnet publish samples/TranscribeSample -c Release -r linux-x64
./samples/TranscribeSample/bin/Release/net11.0/linux-x64/publish/TranscribeSample /path/to/model.gguf /path/to/audio.wav --lang en
```

`dotnet run --project samples/TranscribeSample -- <arguments>` also works.

| Sample | Shows |
| --- | --- |
| `TranscribeSample` | Transcribes a WAV file with `Session.Run`. |
| `Mp3Sample` | Transcribes an MP3 file with a fully managed decoder (`NLayer`), so it needs no system library beyond transcribe.cpp's. |
| `OggOpusSample` | Transcribes an Ogg Vorbis or Opus file. Decodes with `NAudio.SoundFile`, which wraps the system libsndfile. |
| `FfmpegSample` | Transcribes any audio or video file that ffmpeg can decode, with no package of its own. It runs the host `ffmpeg` and reads 16 kHz mono PCM from its stdout. |
| `StreamingSample` | Streams a WAV file into a `TranscribeStream` in one-second chunks and prints the committed and tentative text. Falls back to `Run` when the model cannot stream. |
| `LangIdSample` | Identifies the language with a LANGID model and prints the scored candidates. `--allowed en,fa,de` restricts the decision to those labels. |

The samples decode audio with NAudio and resample to 16 kHz mono, except `FfmpegSample`, which needs ffmpeg on PATH. `OggOpusSample` needs the system libsndfile, built with Vorbis and Opus support. The loader finds the native library for all of them, so set `TRANSCRIBE_ARTIFACT_DIR` when you do not use a runtime package.

## Logging

Native transcribe.cpp and ggml logs go to stderr. Disable them or route them to a callback:

```csharp
TranscribeLog.Disable();
// or
TranscribeLog.SetCallback((level, message) => Console.Error.WriteLine($"[{level}] {message}"));
```

Call it before `TranscribeRuntime.InitBackends()` or the first model load to include backend-loading logs. GPU drivers that write to stderr directly are not affected.

## Development

Build, pack, release and binding regeneration notes are in [BUILD.md](BUILD.md). Articles on how each part of the code works, what was checked against the native library and what is open are in [docs/](docs/README.md).

## License

MIT, the same license as transcribe.cpp. See [LICENSE](LICENSE).

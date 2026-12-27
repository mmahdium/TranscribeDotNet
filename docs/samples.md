# Samples

Each sample is a small console app that shows one way to use the library. They share `samples/Directory.Build.props`, which targets `net11.0` and sets `PublishAot`. See [Native AOT](native-aot.md) for publishing and the [README](../README.md#samples) for the commands.

## What each one shows

| Sample | Input | Packages | Needs on the host |
| --- | --- | --- | --- |
| `TranscribeSample` | WAV | `NAudio.Core` | nothing |
| `StreamingSample` | WAV | `NAudio.Core` | nothing |
| `LangIdSample` | WAV | `NAudio.Core` | nothing |
| `Mp3Sample` | MP3 | `NAudio.Core`, `NLayer.NAudioSupport` | nothing, the decoder is fully managed |
| `OggOpusSample` | Ogg Vorbis, Opus | `NAudio.Core`, `NAudio.SoundFile` | libsndfile, built with Vorbis and Opus |
| `FfmpegSample` | any audio or video file that ffmpeg decodes | none | `ffmpeg` on PATH |

The core library has no dependency. Only the samples take packages, and only to decode audio.

## Shared conventions

- Arguments are `<model> <input>` and then options such as `--lang <code>`. The model line goes to stderr and the result to stdout, so stdout can be piped.
- The loader finds the native library on its own. Set `TRANSCRIBE_ARTIFACT_DIR` when no runtime package is used. There is no `--artifact-dir` flag. An earlier flag with that name only reached `transcribe_init_backends` and could not make the loader find the library (WIKI 16).
- Audio ends up as 16 kHz mono float32 in [-1, 1]. The NAudio samples mix stereo to mono with both channels at half volume, resample with `WdlResamplingSampleProvider`, and reject other channel counts. `ISampleProvider.Read` takes a `Span<float>` in NAudio.Core 3.4.0 (WIKI 8).

## Why MP3 has its own sample

On 2026-12-27 `NLayer.NAudioSupport` and `NAudio.SoundFile` were compared for MP3. Both decode the same way and publish as Native AOT. `NLayer` is fully managed and needs no system library, but it decodes MP3 only. `SoundFileReader` covers more formats through libsndfile. So MP3 has a sample without libsndfile, and Ogg and Opus keep `NAudio.SoundFile`.

Both readers need a seekable stream. For that reason no sample decodes an HTTP upload as it arrives. libsndfile fails to open every container format on a stream that cannot seek. It reports "No 'data' chunk marker" for WAV, "Format not recognised" for MP3, and "Seek attempted on unseekable file type" for Ogg and Opus. `WaveFileReader` needs to seek as well. Only raw PCM can be fed in as it arrives (WIKI 17).

`StreamingSample` decodes its file and feeds it in one-second chunks instead of loading it into one array first. Its feed loop has not run against native code, because the test model cannot stream. See [Streaming](streaming.md).

## Checked

On 2026-12-27, published as Native AOT binaries and run against the Vulkan bundle and whisper-large-v3-turbo:

- `TranscribeSample` transcribed the full 124.6 s WAV to 411 words in about 5 s.
- `StreamingSample` took its fallback to `Run`, because the model cannot stream.
- `Mp3Sample` and `OggOpusSample` gave the same text for MP3, Ogg Vorbis and Opus conversions of the test WAV.
- `LangIdSample` ran with the LangId model and scored `en` at 0.9998.

`FfmpegSample` has its own results in [ffmpeg sample](ffmpeg-sample.md).

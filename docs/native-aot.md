# Native AOT

The library is Native AOT compatible, and every sample publishes as a native binary. A green `dotnet run` does not prove that, because it runs on the CoreCLR. A Native AOT build is the only check for code that the trimmer or the native compiler cannot handle.

## The library

`src/TranscribeDotNet/TranscribeDotNet.csproj` sets `IsAotCompatible` and targets `net11.0` only. The library has no package dependency. Two parts of it matter under AOT, and both use the form AOT accepts.

- The imports are classic `[DllImport]` declarations. The resolver that a module initializer sets with `NativeLibrary.SetDllImportResolver` works the same way in a native binary. See [Native library loading](native-library-loading.md).
- The two callbacks that native code calls, `Interop.AbortCallback` and `TranscribeLog.OnLog`, are static `[UnmanagedCallersOnly]` methods. They need no delegate marshalling at run time.

## The samples

`samples/Directory.Build.props` sets `PublishAot` for every sample, so a publish with a runtime identifier produces a native binary.

```bash
dotnet publish samples/TranscribeSample -c Release -r linux-x64
./samples/TranscribeSample/bin/Release/net11.0/linux-x64/publish/TranscribeSample /path/to/model.gguf /path/to/audio.wav
```

The samples that decode compressed audio use third-party packages. `NAudio.Core`, `NLayer.NAudioSupport` and `NAudio.SoundFile` all published without an IL warning.

## Checked

Every sample built with zero IL warnings on 2026-12-27. The published binaries ran against the Vulkan bundle and whisper-large-v3-turbo.

- `TranscribeSample` transcribed the full 124.6 s WAV to 411 words in about 5 s.
- A cancel after 1 s raised `TranscribeAbortedException` in the published binary as well as in the managed build.
- `LangIdSample` scored `en` at 0.9998 with the LangId model.
- `Mp3Sample` and `OggOpusSample` transcribed MP3, Ogg Vorbis and Opus conversions of the test WAV to the same text.
- `FfmpegSample` gave identical text for an MP3 and an MP4 of the same cut.

## Open

The samples have only been published for `linux-x64`. [Open issues](open-issues.md) also lists the crash at process exit that long runs showed.

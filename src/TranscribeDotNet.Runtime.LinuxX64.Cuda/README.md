# TranscribeDotNet.Runtime.LinuxX64.Cuda

Linux x64 (CUDA) native runtime package for [TranscribeDotNet](https://www.nuget.org/packages/TranscribeDotNet).

This package contains the `transcribe.cpp` native libraries (`libtranscribe`, `ggml`) under `runtimes/linux-x64/native/` so .NET native probing works without `TRANSCRIBE_ARTIFACT_DIR`.

Built from [transcribe.cpp](https://github.com/handy-computer/transcribe.cpp) v0.6.0 (`transcribe-native-0.6.0-linux-x86_64-cuda`). Requires compatible NVIDIA/CUDA drivers.

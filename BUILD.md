# Build & packaging

## Build

```bash
dotnet build TranscribeDotNet.slnx -c Release
dotnet test TranscribeDotNet.slnx -c Release
```

## Runtime NuGet packages (Linux x64)

Pack a runtime package from an extracted [transcribe.cpp native bundle](https://github.com/handy-computer/transcribe.cpp/releases):

```bash
# Vulkan
dotnet pack src/TranscribeDotNet.Runtime.LinuxX64.Vulkan/TranscribeDotNet.Runtime.LinuxX64.Vulkan.csproj -c Release \
  -p:NativeArtifactDir=/path/to/transcribe-native-linux-x86_64-cpu-vulkan -o ./artifacts

# CUDA
dotnet pack src/TranscribeDotNet.Runtime.LinuxX64.Cuda/TranscribeDotNet.Runtime.LinuxX64.Cuda.csproj -c Release \
  -p:NativeArtifactDir=/path/to/transcribe-native-linux-x86_64-cuda -o ./artifacts
```

`NativeArtifactDir` can also come from `TRANSCRIBE_ARTIFACT_DIR`. The package puts native libs under `runtimes/linux-x64/native/` so normal .NET probing works without `TRANSCRIBE_ARTIFACT_DIR`.

## Regenerate bindings

Bindings are generated from the upstream `transcribe.cpp` headers with ClangSharpPInvokeGenerator:

```bash
./scripts/generate-bindings.sh /path/to/transcribe.cpp/include
```

## Release checklist

- Bump `<Version>` in all three `.csproj` files (managed + both runtime packages).
- If the transcribe.cpp ABI changed: regenerate bindings, update `NativeContract.ExpectedVersion`/`ExpectedHeaderHash`, and update the native bundle URLs in `.github/workflows/release.yml`.
- `dotnet build TranscribeDotNet.slnx -c Release && dotnet test TranscribeDotNet.slnx -c Release`
- Smoke test with a real native bundle + model.
- Publish a GitHub Release tag `vX.Y.Z` (stable NuGet publish). Manual workflow dispatch publishes a `-dev.<sha>` pre-release.

# Packaging

Three NuGet packages come out of this repository. The managed package holds the binding. The two runtime packages hold the native libraries for Linux x64 and nothing else. The commands are in [BUILD.md](../BUILD.md).

| Package | Project | Contents |
| --- | --- | --- |
| `TranscribeDotNet` | `src/TranscribeDotNet` | The managed library, its XML documentation and a symbol package. |
| `TranscribeDotNet.Runtime.LinuxX64.Vulkan` | `src/TranscribeDotNet.Runtime.LinuxX64.Vulkan` | `libtranscribe.so`, `libggml*.so`, `contract.json` and licenses under `runtimes/linux-x64/native/`. |
| `TranscribeDotNet.Runtime.LinuxX64.Cuda` | `src/TranscribeDotNet.Runtime.LinuxX64.Cuda` | The same files, built for CUDA. |

Each project carries its own `<Version>`. All three are at 0.6.0, the version of the transcribe.cpp ABI.

## The managed package

`TranscribeDotNet.csproj` sets `IsAotCompatible`, generates the documentation file, packs `README.md` as the package readme and produces an `snupkg` for symbols. It has no `PackageReference`, so the package pulls in nothing else. Users add a runtime package or point the loader at a bundle. See [Native library loading](native-library-loading.md).

## The runtime packages

A runtime package project compiles nothing. It packs files from a native bundle directory given by `NativeArtifactDir`, or by `TRANSCRIBE_ARTIFACT_DIR` when that property is not set. The `ValidateNativeArtifactDir` target runs before the nuspec is generated, and it fails the pack when the directory, `libtranscribe.so` or `contract.json` is missing.

The files go under `runtimes/linux-x64/native/`, the layout that .NET probing expects, so an application finds the library without `TRANSCRIBE_ARTIFACT_DIR`. Native binaries are never committed. In git, a runtime package project has only a csproj and a README.

## Release workflow

`.github/workflows/release.yml` runs on a published GitHub Release and on manual dispatch.

1. It reads the version. A release takes it from the tag without the leading `v`. A manual run builds `<version>-dev.<short sha>` from the managed csproj.
2. It downloads the two transcribe.cpp 0.6.0 bundles named in the workflow and finds the directory that holds `libtranscribe.so` in each.
3. It packs the three projects with that version.
4. It logs in to NuGet through trusted publishing with OIDC, using the `NUGET_USER` secret for the profile name. It then pushes every `nupkg` and `snupkg` with `--skip-duplicate`.

The bundle URLs are pinned to one native version. A new transcribe.cpp ABI needs new URLs there, regenerated bindings and new expected values in `NativeContract`.

## Checked and open

The Vulkan runtime package packed on 2026-12-27. `TODO.md` records that `dotnet pack` of the managed package was verified and that probing works without `TRANSCRIBE_ARTIFACT_DIR`. Only `linux-x64` packages exist. Packages for CPU-only, ROCm, Windows and macOS wait for native builds.

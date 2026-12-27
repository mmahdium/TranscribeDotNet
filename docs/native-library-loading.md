# Native library loading

The library never downloads anything. It finds `libtranscribe` at run time through a `DllImportResolver`, and it refuses a native library built for another ABI. The code is in `Native/NativeLibraryLoader.cs` and `Native/NativeContract.cs`.

## Where the resolver is registered

All imports carry the library name `transcribe`. A module initializer in `Native/NativeBootstrap.cs` registers the resolver once, before the first native call. See [Bindings generation](bindings-generation.md) for where the imports come from.

## Search order

The resolver answers only the name `transcribe` and tries these in turn.

1. `TRANSCRIBE_LIBRARY` holds the full path of one library file, for example `libtranscribe.so`. The loader checks the contract file in that directory, preloads the `ggml` libraries next to it, and loads the file.
2. `TRANSCRIBE_ARTIFACT_DIR` holds a directory with `libtranscribe` and its `ggml` libraries, such as an extracted transcribe.cpp release bundle. The loader takes the same steps there, with the library name of the current platform.
3. Default .NET probing, which covers `runtimes/<rid>/native/` from a runtime package. After the load, the loader preloads `ggml` libraries from the application directory and its `runtimes` subfolders.
4. A library file placed directly in the application directory.

When `TRANSCRIBE_LIBRARY` or `TRANSCRIBE_ARTIFACT_DIR` is set and does not work, the loader throws `DllNotFoundException` with a message that names the variable. When none of the four steps finds a library, the resolver returns zero, and the first native call throws `DllNotFoundException`.

## Why ggml is preloaded

`libtranscribe` depends on `libggml*.so`. In a bundle directory those files are outside the dynamic linker's search path. Loading them first by full path lets the linker resolve the dependency when `libtranscribe` loads. On Linux a bundle holds `libtranscribe.so`, `libggml*.so` and `contract.json`.

`TranscribeRuntime.InitBackends()` or `InitBackends(artifactDir)` then registers the compute backends. The samples call the first form. An earlier `--artifact-dir` flag in the samples only reached the second form, so it could not make the loader find the library (WIKI 16).

## Contract and version checks

`NativeContract` pins the ABI the binding was generated for. `ExpectedVersion` is `"0.6.0"` and `ExpectedHeaderHash` is `"bbf5386cbd965136"`.

Before a load from `TRANSCRIBE_LIBRARY` or `TRANSCRIBE_ARTIFACT_DIR`, the loader reads the `contract.json` in that directory when there is one. A missing file is accepted for a custom build. A present file must meet three rules.

- It must be valid JSON.
- It must hold a string `version` equal to the expected one, with any `+...`, `-...` and `.postN` suffix stripped.
- It must hold a string `header_hash` equal to the expected one, ignoring case.

A header hash mismatch reports that the binding was generated for a different transcribe.cpp ABI.

After a successful load, the loader calls the exported `transcribe_version()` when the library has it and compares the normalized version again. This catches a bundle that ships no contract file.

Every mismatch throws `DllNotFoundException`, so it comes out at the first native call.

## Checked

`ContractTests` cover the contract file rules with temporary files. See [Testing](testing.md). On 2026-12-27 the published Native AOT samples resolved the library through `TRANSCRIBE_ARTIFACT_DIR`. The Vulkan runtime package packs the libraries under `runtimes/linux-x64/native/`. See [Packaging](packaging.md).

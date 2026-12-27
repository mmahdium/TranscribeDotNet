# Design decisions

The rules the code follows and where each one came from. Each rule links to the article with the details.

## Shape of the API

- The public API is typed C# and not a copy of the C ABI. The Swift binding of transcribe.cpp was the closest reference for the shape, with its typed model, session, result, options and errors. The behavior follows the contracts in the upstream `docs/bindings.md`.
- Native handles are wrapped in `IDisposable` classes. There is `Model`, `Session`, `TranscribeStream`, and one class per role. Results are records, and PCM goes in as a `ReadOnlySpan<float>`. See [ASR core](asr-core.md).
- Raw native types stay internal. Nothing public takes or returns `sbyte*` or a generated struct. See [Bindings generation](bindings-generation.md).
- The synchronous API is the core, and the async methods are thin wrappers over it. See [Async and cancellation](async-and-cancellation.md).
- Every non-OK status becomes an exception that carries the status. A partial transcript is attached where native code produced one. See [Errors](errors.md).

## Rules at the native boundary

- Every native struct is created by its `*_init` function and filled from there. See [Options and extensions](options-and-extensions.md).
- Strings are copied in both directions. No managed string is handed to native code, and no native pointer outlives the call that returned it.
- Callbacks that native code calls are static `[UnmanagedCallersOnly]` methods, and they never let an exception through. See [Async and cancellation](async-and-cancellation.md) and [Logging](logging.md).
- One computation runs at a time per model. The model gate and the stream lease enforce it. See [Lifecycle and threading](lifecycle-and-threading.md).

## Native binaries

- The library never downloads a native library at run time, and the repository never commits one.
- The native libraries arrive through a runtime package in the `runtimes/<rid>/native/` layout, or through a path the user gives with `TRANSCRIBE_LIBRARY` or `TRANSCRIBE_ARTIFACT_DIR`. See [Native library loading](native-library-loading.md) and [Packaging](packaging.md).
- The loader refuses a library built for another ABI. It checks `contract.json` and `transcribe_version()`.

## Dependencies and targets

- The project targets `net11.0` only and sets `IsAotCompatible`. See [Native AOT](native-aot.md).
- The core library has no package dependency. Samples may use third-party audio decoders. See [Samples](samples.md).

## Layout

| Path | Holds |
| --- | --- |
| `src/TranscribeDotNet` | The managed library. |
| `src/TranscribeDotNet.Runtime.LinuxX64.Vulkan`, `src/TranscribeDotNet.Runtime.LinuxX64.Cuda` | Runtime packages with the native libraries. |
| `samples/` | One console app per usage. |
| `tests/TranscribeDotNet.Tests` | Tests that need no native library. |
| `scripts/generate-bindings.sh` | The bindings generator. |
| `docs/` | These articles. |

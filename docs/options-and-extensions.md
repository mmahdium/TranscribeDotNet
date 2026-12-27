# Options and extensions

The public API passes plain option objects. Each call turns them into native parameter structs in one place, under one rule. A native `*_init` function creates the struct, and the managed values are written on top. A property left at its default leaves the native default in place, and a field added in a later ABI starts out valid.

Never zero a struct and pass it. Its `struct_size` would be wrong, and native code answers with `BadStructSize`.

## Where each one is applied

| Options | Applied in | Native struct |
| --- | --- | --- |
| `ModelOptions` | `Model.Load` | `transcribe_model_load_params` |
| `SessionOptions` | `Model.CreateSession` | `transcribe_session_params` |
| `RunOptions` | `Session.BuildRunParams`, also used by `BeginStream` | `transcribe_run_params` |
| `StreamOptions` | `Session.BeginStreamNative` | `transcribe_stream_params` |
| `DiarizeRunOptions` | `DiarizeSession.Run` and `BeginStream` | `transcribe_diarize_params` |
| `VadOptions`, `TurnOptions` | `VadSession.Run`, `TurnSession.Run` | the matching run params |

`ModelOptions.DeviceIndex` selects a device from `TranscribeRuntime.GetDevices()`, so `InitBackends()` has to run first. A negative value throws `ArgumentOutOfRangeException`, and an index with no device throws `ArgumentException`.

## Strings

Strings cross as UTF-8 copies that live for the length of the call. `Native/NativeStrings.cs` collects them for one call and frees them in `Dispose`. `AddString` copies one string and keeps `null` as null. `AddStringArray` builds an array of UTF-8 pointers and pins that array with one `GCHandle`. `RunOptions.Vocabulary` and the LangId `allowed` list use it. `Interop.cs` holds the copy helpers in both directions.

## Extensions

Some model families have knobs of their own. They live in `Extensions.cs` as sealed classes derived from `RunExtension`, `StreamExtension` or `DiarizeExtension`. The base constructors are `private protected`, so no class outside the assembly can add an extension type. There is no way to pass a raw native extension struct.

| Extension | Attached to |
| --- | --- |
| `WhisperRunExtension` | `transcribe_run_params.family` |
| `ParakeetStreamExtension`, `ParakeetBufferedStreamExtension`, `MoonshineStreamingExtension`, `VoxtralRealtimeStreamExtension` | `transcribe_stream_params.family` |
| `SortformerDiarizeExtension`, `Nemotron3DiarizeExtension` | `transcribe_diarize_params.family` |

Each `Apply...Extension` method creates the native struct with its `*_init` function, copies the properties that are set, and points `family` at it. Nullable properties are skipped when they are `null`, so the `*_init` defaults survive. `WhisperRunExtension.PromptTokens` is pinned for the call and released in `finally`.

## Checked

`OptionsAndErrorTests` pin the defaults of the option and extension classes, so a changed default shows up in review. `VadOptions_Defaults_MatchNativeContract` and `TurnOptions_Default_UsesModelThreshold` guard values that the native contract fixes.

## Open

A second `AddStringArray` on the same `NativeStrings` instance would leak the first pin. No caller does it.

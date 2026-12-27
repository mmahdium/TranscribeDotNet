# Testing

The tests live in `tests/TranscribeDotNet.Tests`, use xunit, and need no native library. `dotnet test TranscribeDotNet.slnx -c Release` runs them.

## What runs without native code

| File | Covers |
| --- | --- |
| `ApiSmokeTests` | The numeric values of `TranscribeStatus` and the flags of `TranscribeRoles`. |
| `ContractTests` | `NativeContract`. Version normalization, a matching contract file, and the rejection of a version mismatch, a header hash mismatch, a missing field and malformed JSON. A directory without a contract file is accepted. |
| `LifecycleTests` | The model gate, the stream lease and the `Dispose` rules. See [Lifecycle and threading](lifecycle-and-threading.md). |
| `OptionsAndErrorTests` | The defaults of every option and extension class, the rejection of a negative `DeviceIndex`, the partial result on both exception types, the `BatchResult` success rule, and `Interop.ToStatus`. |

`ContractTests` write a temporary `contract.json` for each case and delete it afterwards.

`LifecycleTests` build `Model` and session objects with null handles, so no native memory sits behind them. The comment at the top of the class states the rule that follows. Every tested path has to finish before the first native call, or it fails with `DllNotFoundException`. A test that needs a computation in flight takes the model gate on another thread through `EnterStreamCompute` and holds it until the test releases it. That stands in for a native call that is still running.

The test project reaches internal members through `InternalsVisibleTo` in the library project.

## Real smoke tests

Nothing in the test project loads a model. A change that touches native interop or library loading needs a run with a real native bundle and a model. `AGENTS.md` has the rules. In short:

```bash
export TRANSCRIBE_ARTIFACT_DIR=/path/to/transcribe-native-linux-x86_64-cpu-vulkan
dotnet publish samples/TranscribeSample -c Release -r linux-x64
./samples/TranscribeSample/bin/Release/net11.0/linux-x64/publish/TranscribeSample /path/to/model.gguf /path/to/audio.wav
```

Publish instead of using `dotnet run`, so that the Native AOT build is checked too. The results of such runs are recorded under "Checked" in each article.

## Checked and open

38 tests passed on 2026-12-27 with no native library present.

Not automated yet, as `TODO.md` lists:

- Integration tests with a real bundle and model, behind an environment variable.
- More unit tests for option mapping, for error mapping on the stream and batch paths, and for loader path selection.
- A CI workflow that builds and tests on Linux.

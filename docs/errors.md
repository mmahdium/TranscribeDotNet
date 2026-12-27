# Errors

Native code reports a failure with a status code. The binding turns every non-OK status into an exception in one place, `Interop.Check` in `Interop.cs`. The exception types are in `TranscribeException.cs`.

## Status codes

`TranscribeStatus` lists the 22 codes of the C ABI with their native numeric values. `ApiSmokeTests.StatusEnum_MatchesNativeValues` pins a few of them. `TranscribeRuntime.StatusString(status)` returns the text native code gives for a code.

## What `Interop.Check` throws

| Status | Exception |
| --- | --- |
| `Ok` | None. |
| `Aborted` | `TranscribeAbortedException` |
| `OutputTruncated`, `OutputRepetition` | `TranscribeOutputException`, with `Status` set to the code |
| Any other | `TranscribeException`, with `Status` set to the code |

All three derive from `TranscribeException`, which carries `Status`. Catching `TranscribeException` and switching on `Status` covers every native failure.

The message reads `<context> failed: <native text> (<status>).`. The context names the call, for example `run`, `load model '/path/to/model.gguf'` or `utterance 3`. When native code has no text for the code, the message is `<context> failed (<status>).`.

## Partial results

`OutputTruncated` and `OutputRepetition` mean that the decoder stopped before the end of the audio. `Aborted` means that a cancel stopped it. In all three cases `Session.Run` reads the transcript produced so far before it throws and attaches it as `Partial`. `Partial` is `null` when reading the transcript failed as well.

## Batch runs

`Session.RunBatch` reports each utterance on its own. It returns one `BatchResult` per utterance with the `Status`, the `Transcript` when one was produced, and the `Error` when the status was not `Ok`. `IsSuccess` is true only for `Ok`. A failure of the whole call, a status other than `Ok` or `Aborted` from the batch call itself, throws at once.

## Errors the binding raises itself

| Exception | Raised when |
| --- | --- |
| `TranscribeBusyException` | Another stream holds the model's stream lease. `Status` is `InvalidArgument`. See [Lifecycle and threading](lifecycle-and-threading.md). |
| `TranscribeException` with `InvalidArgument` | LangId gets an empty `allowed` list. It is thrown before any native call. See [Role sessions](roles.md). |
| `ObjectDisposedException` | A disposed model, session or stream is used. |
| `DllNotFoundException` | The native library is missing, or it is built for another ABI. See [Native library loading](native-library-loading.md). |
| `ArgumentException` and its subclasses | A managed argument is wrong before any native call, for example an empty list of utterances, a null utterance or a negative `DeviceIndex`. |
| `NotSupportedException` | An extension type that the mapping does not know. It cannot happen through the public API. |

## Checked

`OptionsAndErrorTests` cover the partial result on both exception types and the `BatchResult` success rule. Three cases were seen with the native library. `UnsupportedRole` came from a session for a role the model does not serve, `NotImplemented` from streaming on a model without it, and `Aborted` from a cancel.

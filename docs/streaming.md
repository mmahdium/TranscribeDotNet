# Streaming

`TranscribeStream` feeds PCM into a session in chunks and returns the text that is final next to the text that is still tentative. It wraps `transcribe_stream_begin`, `feed`, `finalize` and `reset`. The code is in `TranscribeStream.cs` and in the stream parts of `Session.cs`.

## Starting a stream

`session.BeginStream(runOptions, streamOptions)` works in this order.

1. It takes the model's stream lease. A second stream on the same model throws `TranscribeBusyException`.
2. It calls `transcribe_stream_begin` with run params built from `RunOptions` and stream params built from `StreamOptions`. The abort callback from `runOptions.CancellationToken` is installed here and stays until the stream ends.
3. It returns the `TranscribeStream`. If the native call fails, the lease is released before the exception leaves.

Not every model can stream. `model.GetCapabilities().SupportsStreaming` tells in advance. Otherwise `BeginStream` throws a `TranscribeException` with `Status` set to `NotImplemented`.

## Feeding

`stream.Feed(ReadOnlySpan<float>)` takes any non-empty chunk of 16 kHz mono PCM and returns a `StreamUpdate`. The meanings below come from the comment on `transcribe_stream_update` in `transcribe.h`.

| Member | Meaning |
| --- | --- |
| `ResultChanged` | The text views, the committed raw rows or the stream state changed on this call. |
| `IsFinal` | True only on the update that `FinalizeStream` returns. |
| `Revision` | A counter that advances whenever anything observable about the result changes. Compare it with the previous value. |
| `InputReceivedMs` | Total audio received since the stream began. |
| `AudioCommittedMs` | Audio progress as the model family reports it. It is a drain hint and not a position in the committed text. `OnFinalize` reports 0 during feeds. |
| `BufferedMs` | Audio still held in the streaming state, for example for lookahead. Also a drain hint. |
| `CommittedChanged` | The committed text changed on this call. It only grows during the life of the stream. |
| `TentativeChanged` | The tentative text changed on this call. |

`stream.GetText()` returns the full, the committed and the tentative text. `stream.GetTranscript()` returns the same `Transcript` type as `Session.Run`. `State`, `Revision`, `CommittedSegments`, `CommittedWords`, `CommittedTokens` and `LastStatus` read the native stream state.

Native code rejects an empty chunk or a sample that is not finite. The stream then stays `Active` and keeps the lease. `Feed` throws, and it releases the lease only when the stream state is `Failed`.

## Ending a stream

| Call | Effect on the model |
| --- | --- |
| `FinalizeStream()` | Ends the stream and releases the lease. |
| `Reset()` | Resets the native stream and releases the lease. It does nothing once the stream has ended. |
| `Dispose()` | Waits for a feed in flight, resets the native stream if the lease is still held, and releases the lease. It never throws. |

The release runs once per stream. `ReleaseLeaseOnce` guards it with a flag and calls `Session.EndStream`, which also removes the abort callback. `TranscribeStreamState` has the values `Idle`, `Active`, `Finished` and `Failed`.

## Stream extensions

`StreamOptions` holds `CommitPolicy` and `StablePrefixAgreement`, which go into `transcribe_stream_params`. `StreamOptions.Extension` takes one of four classes for model families with knobs of their own. See [Options and extensions](options-and-extensions.md).

## The sample

`StreamingSample` decodes a WAV file one second at a time and feeds each second. It prints the committed and the tentative text whenever one of them changes. When `BeginStream` throws `NotImplemented`, it prints the reason and runs the whole file with `Session.Run` instead.

## Checked and open

The feed loop has never run against the native library. whisper-large-v3-turbo reports no streaming support on native 0.6.0, so `BeginStream` returns `NotImplemented` for it, and no streaming-capable model has been available for testing.

`LifecycleTests` cover the lease handling without native code. `StreamLease_IsHeldByItsSessionUntilThatSessionEndsIt` and `StaleStreamDispose_DoesNotReleaseAnotherSessionsLease` are two of them.

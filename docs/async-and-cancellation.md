# Async and cancellation

The synchronous API is the core. The async methods run it on a thread pool thread, and a cancel during a native call goes through a callback that native code polls.

## The async methods

| Method | Runs |
| --- | --- |
| `Session.RunAsync(float[], RunOptions?)` | `Session.Run` |
| `Session.RunBatchAsync(IReadOnlyList<float[]>, RunOptions?)` | `Session.RunBatch` |
| `DiarizeSession.RunAsync(float[], DiarizeRunOptions?)` | `DiarizeSession.Run` |

Each one is a single line, `Task.Run(() => Sync(...), options.CancellationToken)`. Three things follow from that.

- The token passed to `Task.Run` only stops the work before it starts. The task then ends cancelled, and awaiting it throws `TaskCanceledException`. Once the delegate runs, a cancel comes through the abort callback below, which the synchronous call installs from the same token.
- The PCM goes in as `float[]` and not as `ReadOnlySpan<float>`, because a span cannot be captured by the delegate. The synchronous call pins the array for the duration of the native call.
- Two async calls on one model wait for each other at the model gate. They do not run in parallel, and they do not throw `Busy`. See [Lifecycle and threading](lifecycle-and-threading.md).

A native failure comes out on the task. Awaiting it throws the same exception as the synchronous call, for example `TranscribeAbortedException`.

## The abort callback

Each session type has a private `InstallAbort` and `ClearAbort` pair.

1. `InstallAbort(token)` first clears any callback left from an earlier call. It returns at once when the token cannot be cancelled. Otherwise it boxes the token, allocates a `GCHandle` to the box so that the garbage collector keeps it, and registers `Interop.AbortCallback` with the handle as user data. Each session type calls its own native setter, for example `transcribe_set_abort_callback` for ASR and `transcribe_langid_set_abort_callback` for LangId. All of them share the one callback.
2. `Interop.AbortCallback` is a static method marked `[UnmanagedCallersOnly]` with the C calling convention. Native code calls it on the thread that runs the computation. It returns 1 when the token is cancelled and 0 otherwise. The body sits in a `try` that returns 0, because a managed exception must never cross into native code (WIKI 6).
3. When native code reads a 1, it stops and returns `Aborted`. `Interop.Check` then throws `TranscribeAbortedException` with the partial transcript. See [Errors](errors.md).
4. `ClearAbort` runs in `finally`. It removes the callback with two nulls and frees the handle, so nothing managed stays alive for native code to call.

An ASR stream keeps its callback from `BeginStream` for as long as the stream is active, because a stream has no single call to wrap. `Session.EndStream` and `Session.Dispose` remove it.

## When a cancel takes effect

Native code polls the callback at its own points. With whisper-large-v3-turbo on the Vulkan bundle, a cancel issued during the encoder was noticed only after the encoder pass, on 2026-12-26. Code that needs a prompt stop should not count on an immediate return.

## Checked

On 2026-12-27 a cancel after 1 s raised `TranscribeAbortedException`, and the same session ran again afterwards. That held in the managed build and in the published Native AOT binary. The same review merged five copies of the callback into the one in `Interop`.

Without a native library, `LifecycleTests` cover the part that threading alone decides. `SessionDispose_WaitsForInFlightCompute` shows `Dispose` waiting for the gate. `RunWaitingForTheGate_ThrowsWhenItsSessionIsDisposedMeanwhile` shows a queued `RunAsync` that throws `ObjectDisposedException` when its session is disposed first.

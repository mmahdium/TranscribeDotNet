# Lifecycle and threading

transcribe.cpp runs one computation at a time per model, a model must outlive its sessions, and an ASR stream has the model to itself. The binding enforces these rules in `Model.cs`, `Session.cs` and `TranscribeStream.cs`.

## The model gate

Every `Model` owns one `System.Threading.Lock`, called the gate in this article. Each call that computes takes the gate for the duration of the native call and releases it in `finally`. Calls on the same model queue and never run in parallel.

There are three ways in.

| Method | Used by | Throws |
| --- | --- | --- |
| `EnterCompute` | `Run`, `RunBatch`, and in every role `Run`, `Feed`, `Flush` and diarize `BeginStream` | `TranscribeBusyException` while a stream lease is held, `ObjectDisposedException` on a disposed model |
| `EnterStreamCompute` | `TranscribeStream.Feed`, `FinalizeStream` and `Reset` | `ObjectDisposedException` on a disposed model |
| `AcquireStreamLease` | `Session.BeginStream` | `TranscribeBusyException` while another stream holds the lease, `ObjectDisposedException` on a disposed model |

Each throwing path releases the gate before it throws. After a call has waited for the gate, it checks its own session for disposal again, because the session may have been disposed during the wait.

## The stream lease

`Model._streamLease` holds the `Session` that started the current ASR stream. It is the reason a `Run` cannot interleave with a live stream. `Session.BeginStream` takes the lease before the native call and gives it back when that call fails. The lease is released through `Session.EndStream`, and only by the session that owns it, so a stale `TranscribeStream` cannot end the lease of a newer stream. [Streaming](streaming.md) lists when a stream releases it.

`ReleaseStreamLease` takes the gate again while `Feed`, `FinalizeStream` or `Reset` still hold it. `System.Threading.Lock` allows that on the same thread. The review on 2026-12-27 replaced the earlier `Monitor` locks and checked that this nesting still works.

## What `Dispose` does

| Call | Behavior |
| --- | --- |
| `Model.Dispose` | Marks the model disposed, waits for the gate, frees the native model. |
| `Session.Dispose` and every role session | Marks the session disposed, waits for the gate, removes the abort callback, gives back the stream lease, frees the native session. |
| `TranscribeStream.Dispose` | Marks the stream disposed, waits for the gate, resets the native stream if the lease is still held, gives back the lease. It never throws. |

The disposed flag is set before the wait. A call that is already computing finishes and returns its result. A call that is waiting for the gate gets `ObjectDisposedException` once it is let in. A second `Dispose` does nothing.

Properties on a model, a session or a stream throw `ObjectDisposedException` after disposal. `TranscribeStream` keeps no native pointer of its own. It reads the session handle through `Session.Handle`, so it throws after `Session.Dispose` instead of using freed memory.

Disposing a model while its sessions are in use is a caller error. The native contract requires that no session is in use at that point.

## History

A review on 2026-12-26 compared the binding with `transcribe.h` and `docs/bindings.md`. It found that `Dispose` freed native memory without waiting (WIKI 12). `session.Dispose()` during `RunAsync` and `session.Run()` after `model.Dispose()` both crashed with a segmentation fault. The same review fixed the lease lifetime (WIKI 13) and made role stream calls raise `Busy` under a lease (WIKI 14).

## Checked

`LifecycleTests` cover the rules above with handles that have no native memory behind them. See [Testing](testing.md). The two crash scenarios were rerun against the native library on 2026-12-26. Both exit 0 now, and `Dispose` waited for the run in flight.

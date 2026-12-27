# Logging

transcribe.cpp and ggml print their logs to stderr by default. `TranscribeLog` in `Logging.cs` routes them to a managed callback or turns them off.

## Usage

```csharp
TranscribeLog.Disable();
// or
TranscribeLog.SetCallback((level, message) => Console.Error.WriteLine($"[{level}] {message}"));
```

Call it once at startup, before `InitBackends()` and the first model load, to include the backend loading messages too. Native 0.x has no support for changing the log sink later.

## How it works

`SetCallback` stores the delegate in a static field, so the garbage collector keeps it for as long as native code may call it. It then calls `transcribe_log_set` with the address of `OnLog`, or with two nulls to disable logging. Both methods read the delegate under a `Lock`.

`OnLog` is a static method marked `[UnmanagedCallersOnly]` with the C calling convention. It copies the message as UTF-8, converts the level to `TranscribeLogLevel`, and calls the stored delegate. That call sits in a `try` with an empty `catch`, because a managed exception must never cross into native code.

## What it does not cover

The sink receives what transcribe.cpp and ggml send to it. A GPU driver that writes to stderr on its own still prints. On 2026-12-25 `Disable()` silenced the transcribe and ggml log output, and driver lines could still appear (WIKI 10).

## Open

Nothing in `SetCallback` stops a later call, although the native contract allows the change at startup only. Such a call has not been tried against native code.

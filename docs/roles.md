# Role sessions

A transcribe.cpp model serves one or more roles. `Model.Roles` returns them as flags, `Asr`, `Diarize`, `LangId`, `Vad` and `Turn`. Asking a model for a session it does not serve comes back from native code as `UnsupportedRole`. That was checked with a LangId session on the ASR model.

Each role has its own session class, created through a factory method on `Model`. Every factory takes a thread count for work that runs on the CPU, and 0 lets the library pick a default.

| Role | Class and factory | File |
| --- | --- | --- |
| Language ID | `LangIdSession`, `model.CreateLangIdSession()` | `LangId.cs` |
| Voice activity detection | `VadSession`, `model.CreateVadSession()` | `Vad.cs` |
| End of turn | `TurnSession`, `model.CreateTurnSession()` | `Turn.cs` |
| Speaker diarization | `DiarizeSession`, `model.CreateDiarizeSession()` | `Diarize.cs` |

## Shared shape

Every role session has `GetInfo()` and `GetTimings()`, a `Run` for a whole buffer, and a `Dispose` that follows the rules in [Lifecycle and threading](lifecycle-and-threading.md). Each takes a `CancellationToken` and installs the abort callback for the length of the call. See [Async and cancellation](async-and-cancellation.md).

All role compute enters through `EnterCompute`. While an ASR stream holds the lease, every role `Run`, `Feed` and `Flush`, and the diarize `BeginStream`, throws `TranscribeBusyException` instead of waiting behind the stream. The upstream `docs/bindings.md` asks for that, and a review on 2026-12-26 made it so (WIKI 14). `ResetStream` only checks disposal. It calls native code without taking the gate.

## LangId

`LangIdSession.Run(pcm, allowed, cancellationToken)` returns a `LangIdResult` with the candidates, their probabilities and logits, and the `AllowedMass`. `GetInfo()` returns the sample rate, the number of labels, and the shortest and the longest audio the model takes.

`allowed` restricts the decision to a list of language codes. Pass `null` for every label. An explicit empty list throws `TranscribeException` with `InvalidArgument` before any native call, because native code would read it as every label (WIKI 15). `Model.LangIdLabelCode`, `LangIdLabelName` and `LangIdLabelIndex` look labels up by index or by code.

## VAD

`VadSession` has `Run(pcm, options, cancellationToken)` and the streaming calls `Feed`, `Flush` and `ResetStream`. A `VadResult` holds a probability per frame and the speech segments found in them. `VadOptions` defaults to threshold 0.5, `NegThreshold` -1, minimum speech 250 ms, minimum silence 100 ms, speech padding 30 ms and `MaxSpeechMs` 0.

## Turn

`TurnSession` detects the end of a speaker's turn. It has the same `Run`, `Feed`, `Flush` and `ResetStream` calls as VAD. A `TurnResult` holds the end probability, an `Ended` flag, and probabilities per frame for the turn and for speech. `TurnOptions.Threshold` is the probability above which the turn counts as ended. The default -1 uses the threshold of the model.

## Diarize

`DiarizeSession` reports who spoke when. `Run(pcm, cancellationToken)` or `Run(pcm, DiarizeRunOptions)` returns the processed duration and the speaker segments. It is the only role with `RunAsync`, and the only one whose stream starts with an explicit `BeginStream(options)` before `Feed` and `Flush`. `GetInfo()` reports the sample rate, the maximum number of speakers and whether the model supports streaming. `SortformerDiarizeExtension` and `Nemotron3DiarizeExtension` set the operating point of those two model families.

## Checked

- LangId ran end to end. On 2026-12-27 `LangIdSample`, published as a Native AOT binary, scored `en` at 0.9998 of 107 labels with `lang-id-voxlingua107-ecapa-F16`. `--allowed en,fa,de` gave `allowed_mass` 0.9998, and an empty list was rejected with `InvalidArgument`. On 2026-12-25 the model had identified the test WAV as `en` with high confidence, and the allowed filter worked.
- VAD, turn and diarization have never run with a real model. No model for these roles was available, so their wrappers rest on source review and on the native-free `LifecycleTests`.

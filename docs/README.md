# Articles

One short article per topic. Each explains how that part of the code works, why it is built that way, and what was checked against the native library. Start with [Design decisions](design.md) for the rules the whole codebase follows.

- The top-level `README.md` covers usage. `BUILD.md` holds the build, pack and release commands.
- `WIKI.md` lists the problems met during implementation and how they were fixed. The articles refer to its entries by number.
- `TODO.md` lists planned work.

| Article | Answers |
| --- | --- |
| [Design decisions](design.md) | Which rules the code follows and where each one comes from. |
| [ASR core](asr-core.md) | What happens from `InitBackends` through `Model.Load` and `Session.Run` to the `Transcript`. |
| [Bindings generation](bindings-generation.md) | Where `NativeMethods.g.cs` comes from and what the script patches in it. |
| [Native library loading](native-library-loading.md) | Where the loader looks for `libtranscribe`, and how it rejects the wrong native version. |
| [Lifecycle and threading](lifecycle-and-threading.md) | What the model gate and the stream lease allow, and what `Dispose` waits for. |
| [Async and cancellation](async-and-cancellation.md) | What `RunAsync` does, and how a `CancellationToken` reaches native code. |
| [Streaming](streaming.md) | How `TranscribeStream` takes audio, and when it gives the model back. |
| [Role sessions](roles.md) | How the LangId, VAD, turn and diarize sessions work. |
| [Options and extensions](options-and-extensions.md) | How option objects become native parameter structs. |
| [Errors](errors.md) | Which status code turns into which exception, and when a partial transcript comes with it. |
| [Logging](logging.md) | How native log output is routed or disabled. |
| [Native AOT](native-aot.md) | What it takes to publish the samples as native binaries, and what was checked. |
| [Samples](samples.md) | What each sample shows and which decoder it uses. |
| [ffmpeg sample](ffmpeg-sample.md) | How `FfmpegSample` decodes any audio or video file. |
| [Testing](testing.md) | What the tests cover without a native library, and how to run a real smoke test. |
| [Packaging](packaging.md) | The managed package, the runtime packages and the release workflow. |
| [Open issues](open-issues.md) | What is untested, unresolved or left as is. |

## Adding to an article

Put a new fact in the article it belongs to. Results of a real run go under "Checked", limits go under "Open", and both get the date. Add only what a reader cannot get from reading the code.

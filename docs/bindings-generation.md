# Bindings generation

`Native/NativeMethods.g.cs` is the only place where the raw transcribe.cpp ABI appears. ClangSharpPInvokeGenerator writes it from the upstream headers, and nothing in it is edited by hand. The command is in [BUILD.md](../BUILD.md).

## What the script does

`scripts/generate-bindings.sh <include dir>` runs in four steps.

1. It compares `transcribe.abihash` from the include directory with `NativeContract.ExpectedHeaderHash`. A difference stops the script before anything is overwritten, because those headers belong to another ABI. Update `ExpectedHeaderHash` and `ExpectedVersion` in `Native/NativeContract.cs` first, then generate again.
2. It writes a wrapper header that includes `transcribe/extensions.h`, and runs ClangSharp from the include directory with one `-t` per header. Run from another directory, ClangSharp matched the headers differently and produced only helper types (WIKI 2). The output path is resolved before that change of directory (WIKI 3).
3. A ClangSharp exit code other than zero fails the script only when no output was written. Otherwise the script reports it as warnings and keeps the output.
4. A Python step patches the file. It adds `#pragma warning disable CS0649` before the namespace, because the fields of generated structs are only read (WIKI 4). It replaces the `__builtin_inff()` expressions that ClangSharp emits for the `INFINITY` macros with `float.PositiveInfinity` and `float.NegativeInfinity`.

The generator version is in the `GeneratedCode` attribute at the top of the file.

## Generator settings

- Namespace `TranscribeDotNet.Native`, class `NativeMethods`, and every member `internal`.
- `--library-path transcribe` gives every import the library name `transcribe`. The resolver in [Native library loading](native-library-loading.md) turns that name into a path at run time.
- `-c codegen=preview types=unix` and `--generate file-scoped-namespaces helper-types macro-bindings`.
- `-x c` parses the headers as C.

## Headers in the list

`transcribe.h`, `transcribe/extensions.h`, `transcribe/diarize.h`, `transcribe/langid.h`, `transcribe/moonshine_streaming.h`, `transcribe/nemotron3_diar.h`, `transcribe/parakeet.h`, `transcribe/sortformer.h`, `transcribe/turn.h`, `transcribe/vad.h`, `transcribe/voxtral_realtime.h` and `transcribe/whisper.h`.

The first generation on 2026-12-25 covered `transcribe.h` and `transcribe/langid.h`. The other role headers and the extension headers came later. A new role or extension header needs an entry in this list and its wrapper in `src/TranscribeDotNet`.

## Rules after regenerating

- Check the signatures the wrappers depend on. C `bool` fields and returns arrive as `byte`, and the wrappers convert with `!= 0` and `(byte)(value ? 1 : 0)` (WIKI 5). Check pointer types, string parameters and struct names as well.
- Every struct goes through its native `*_init` function before a call. Zeroed memory fails the `struct_size` check with `BadStructSize`.
- Raw native types stay internal. The public API has no `sbyte*` and no generated struct.

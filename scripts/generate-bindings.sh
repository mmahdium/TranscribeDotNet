#!/usr/bin/env bash
set -euo pipefail

# Regenerates src/TranscribeDotNet/Native/NativeMethods.g.cs from transcribe.cpp headers.
# Usage: ./scripts/generate-bindings.sh /path/to/transcribe.cpp/include

include_dir="${1:?Usage: $0 /path/to/transcribe.cpp/include}"
out="$(pwd)/src/TranscribeDotNet/Native/NativeMethods.g.cs"
tmp_header="$(mktemp /tmp/transcribe-dotnet-bindgen-XXXXXX.h)"
trap 'rm -f "$tmp_header"' EXIT

abihash_file="$include_dir/transcribe.abihash"
contract_cs="src/TranscribeDotNet/Native/NativeContract.cs"
if [[ -f "$abihash_file" && -f "$contract_cs" ]]; then
  abihash="$(tr -d '[:space:]' < "$abihash_file")"
  expected_hash="$(sed -n 's/.*ExpectedHeaderHash = "\([^"]*\)".*/\1/p' "$contract_cs")"
  if [[ -n "$expected_hash" && "$abihash" != "$expected_hash" ]]; then
    echo "ERROR: transcribe.abihash ($abihash) != NativeContract.ExpectedHeaderHash ($expected_hash)." >&2
    echo "Update NativeContract.ExpectedHeaderHash/ExpectedVersion for this ABI, then regenerate." >&2
    exit 1
  fi
  echo "ABI hash OK: $abihash"
fi

cat > "$tmp_header" <<'H'
#include "transcribe/extensions.h"
H

pushd "$include_dir" >/dev/null
set +e
ClangSharpPInvokeGenerator \
  -f "$tmp_header" \
  -I "$include_dir" \
  -t transcribe.h \
  -t transcribe/extensions.h \
  -t transcribe/diarize.h \
  -t transcribe/langid.h \
  -t transcribe/moonshine_streaming.h \
  -t transcribe/nemotron3_diar.h \
  -t transcribe/parakeet.h \
  -t transcribe/sortformer.h \
  -t transcribe/turn.h \
  -t transcribe/vad.h \
  -t transcribe/voxtral_realtime.h \
  -t transcribe/whisper.h \
  -n TranscribeDotNet.Native \
  -m NativeMethods \
  -o "$out" \
  --library-path transcribe \
  --resource-directory "$(clang -print-resource-dir)" \
  -c codegen=preview types=unix \
  --generate file-scoped-namespaces helper-types macro-bindings \
  --with-access-specifier *=internal \
  -x c
rc=$?
set -e
popd >/dev/null
if [ $rc -ne 0 ] && [ ! -s "$out" ]; then
  echo "ClangSharpPInvokeGenerator failed (exit $rc) and no output was generated." >&2
  exit $rc
fi
if [ $rc -ne 0 ]; then
  echo "ClangSharpPInvokeGenerator exited $rc (warnings); output was generated." >&2
fi

python3 - "$out" <<'PY'
import sys
p = sys.argv[1]
s = open(p).read()
old = 'namespace TranscribeDotNet.Native;'
if old in s and '#pragma warning disable CS0649' not in s:
    s = s.replace(old, '#pragma warning disable CS0649\n' + old, 1)
    print('patched CS0649 pragma')
# ClangSharp emits __builtin_inff() for INFINITY macros.
s2 = s.replace('((float)(__builtin_inff()))', 'float.PositiveInfinity').replace('((float)(-(__builtin_inff())))', 'float.NegativeInfinity')
if s2 != s:
    print('patched INFINITY builtins')
    s = s2
open(p, 'w').write(s)
PY

echo "Generated $out"

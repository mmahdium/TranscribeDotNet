#!/usr/bin/env bash
set -euo pipefail

# Regenerates src/TranscribeDotNet/Native/NativeMethods.g.cs from transcribe.cpp headers.
# Usage: ./scripts/generate-bindings.sh /path/to/transcribe.cpp/include

include_dir="${1:?Usage: $0 /path/to/transcribe.cpp/include}"
out="src/TranscribeDotNet/Native/NativeMethods.g.cs"
tmp_header="$(mktemp /tmp/transcribe-dotnet-bindgen-XXXXXX.h)"
trap 'rm -f "$tmp_header"' EXIT

cat > "$tmp_header" <<'H'
#include "transcribe.h"
#include "transcribe/langid.h"
H

ClangSharpPInvokeGenerator \
  -f "$tmp_header" \
  -I "$include_dir" \
  -t transcribe.h \
  -t transcribe/langid.h \
  -n TranscribeDotNet.Native \
  -m NativeMethods \
  -o "$out" \
  --library-path transcribe \
  --resource-directory "$(clang -print-resource-dir)" \
  -c codegen=preview types=unix \
  --generate file-scoped-namespaces helper-types macro-bindings \
  --with-access-specifier *=internal \
  -x c

python3 - <<'PY'
p = 'src/TranscribeDotNet/Native/NativeMethods.g.cs'
s = open(p).read()
old = 'namespace TranscribeDotNet.Native;'
if old in s and '#pragma warning disable CS0649' not in s:
    open(p, 'w').write(s.replace(old, '#pragma warning disable CS0649\n' + old, 1))
    print('patched CS0649 pragma')
PY

echo "Generated $out"

#!/usr/bin/env bash
# Builds liblc3 (Google's LC3 codec, Apache-2.0), the decoder for chunks with codec 40 (the Friend pendant):
# src/Nytka.Audio/Native/liblc3.so (liblc3.dylib on macOS), which the build copies next to the binaries. The Docker
# build runs this, so the image carries the library; outside Docker, run it once. Without the file the server
# refuses codec 40 and /api/v1/info does not list it. Licence and attribution: NOTICE.
#
#   scripts/fetch-liblc3.sh [target-dir]
#
# The source is the tag below, checked by its commit id. A library already in target-dir is left alone.
# Needs git, a C compiler (cc) and libm.
set -euo pipefail

TAG=v1.1.3
COMMIT=96a3af0beb5487aca3b98a4b992a539a1f6d80d1
URL="https://github.com/google/liblc3.git"

case "$(uname -s)" in
  Darwin) NAME=liblc3.dylib ;;
  *) NAME=liblc3.so ;;
esac

target="${1:-$(cd "$(dirname "$0")/.." && pwd)/src/Nytka.Audio/Native}"

if [ -f "$target/$NAME" ]; then
  echo "Already there: $target/$NAME."
  exit 0
fi

work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

git clone --quiet --depth 1 --branch "$TAG" "$URL" "$work/src"
actual=$(git -C "$work/src" rev-parse HEAD)
if [ "$actual" != "$COMMIT" ]; then
  echo "Commit mismatch for $URL $TAG: expected $COMMIT, got $actual." >&2
  exit 1
fi

# The sources of src/makefile.mk. Hidden by default; the few lc3_* entry points are exported by LC3_EXPORT.
cd "$work/src"
${CC:-cc} -O2 -std=c11 -shared -fPIC -fvisibility=hidden -Iinclude \
  src/attdet.c src/bits.c src/bwdet.c src/energy.c src/lc3.c src/ltpf.c src/mdct.c src/plc.c \
  src/sns.c src/spec.c src/tables.c src/tns.c -lm -o "$work/$NAME"

mkdir -p "$target"
install -m 0755 "$work/$NAME" "$target/$NAME"
echo "liblc3 $TAG is in $target/$NAME."

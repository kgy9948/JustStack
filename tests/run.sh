#!/bin/sh
# 규칙 시험: sh tests/run.sh   (균형 재기: sh tests/run.sh sim endless|four|versus · 퍼즐 만들기: sh tests/run.sh puzzles)
cd "$(dirname "$0")/.."
OUT="${SN_OUT:-$TEMP/sn_t}"
[ -n "$SN_NOBUILD" ] || { dotnet build tests -c Release -nologo -v q -o "$OUT" | grep -E "error" && exit 1; }
"$OUT/JustStack.Tests.exe" "$@"

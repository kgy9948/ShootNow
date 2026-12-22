#!/bin/bash
# 빌드 + 시험   bash t.sh [자동 플레이 판 수]   (난이도 셋을 나란히, 낮은 우선순위로)
cd "$(dirname "$0")"; mkdir -p out; dotnet build tests/Tests.csproj -c Release -nologo -v q -o out/tests > out/build.txt 2>&1 || { grep error out/build.txt | sort -u | cut -c1-260 | head -20; exit 1; }
E=$(ls out/tests/*.Tests.exe)
timeout 100 $E > out/t.txt & [ -n "$1" ] && for d in 0 1 2; do timeout 100 $E soak $1 $d > out/soak$d.txt & done; wait
grep -v "  ok " out/t.txt; [ -n "$1" ] && cat out/soak?.txt; exit 0

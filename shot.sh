#!/bin/bash
# (개발용) 빌드하고 창 없이 화면을 PNG 로 저장 (세 묶음 나란히)   bash shot.sh <폴더> <화면,화면…> [추가 인수]
cd "$(dirname "$0")"; N=$(basename *.csproj .csproj); dotnet build $N.csproj -c Release -nologo -v q -o out/app 2>&1 | grep -E " error " | sort -u | cut -c1-240 | head -20; [ ${PIPESTATUS[0]} = 0 ] || exit 1
touch out/app/portable.txt; L="$TEMP/${N,,}-dev-error.txt"; rm -f "$L"; d=$1; IFS=, read -ra A <<< "$2"; shift 2; mkdir -p "$d"
for g in 0 1 2; do o=""; for i in "${!A[@]}"; do [ $((i%3)) = $g ] && o="$o,${A[$i]}"; done; [ -n "$o" ] && timeout 90 ./out/app/$N.exe --shot "$d" --only "${o:1}" "$@" & done; wait; [ -f "$L" ] && cut -c1-1500 "$L"; ls "$d" | wc -l

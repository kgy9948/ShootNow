#!/bin/bash
# (개발용) 셰이더 번역 → 빌드 → 보이지 않는 데스크톱에서 자동 조작.  결과: out/drive.txt
cd "$(dirname "$0")"; N=$(basename *.csproj .csproj); export PYTHONIOENCODING=utf-8; b() { dotnet build $N.csproj -c Release -nologo -v q -o out/app 2>&1 | grep -E " error " | sort -u | cut -c1-240; }
b; ./out/app/$N.exe --shaders "$(cygpath -w "$PWD/src")/shaders.bin"; b; touch out/app/portable.txt; rm -rf out/drv; cp -r out/app out/drv; rm -rf out/drv/data; timeout 160 python tests/hidden.py out/drv/$N.exe out/drv/res 150 > out/drive.txt; grep -E "FAIL|500|CPU|끝|시간 초과" out/drive.txt; grep -c "^ok" out/drive.txt

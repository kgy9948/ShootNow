# TinpNow

**이 안에 있는 플레이어: 1명.** — 마인크래프트 데이터팩 「There Is No Player」(TINP) 이전의 이야기를 담은 1인칭 슈팅
**Players inside: 1.** — A first-person shooter for Windows, set before the Minecraft data pack *There Is No Player* (TINP).

**[🌐 웹사이트 · Website](https://kgy9948.github.io/TinpNow/)** · [다운로드 · Download](../../releases/latest)

![TinpNow](docs/img/citadel-dark.png)

시설 Re:START 의 봇은 사람을 보고 배웁니다. 마지막으로 남은 플레이어가 되어 다섯 가지 시험을 지나고, 당신의 버릇을 옮겨 적은 봇 **메아리**를 만나세요.
The bots at facility Re:START learn by watching people. Be the last player left, pass five trials and meet **ECHO**, the bot that copied your habits.

## 조작 · Controls
| 하는 일 · Action | 키보드 · 마우스 | 게임패드 (Xbox) |
|---|---|---|
| 걷기 · 보기 / Move · look | `W A S D` · 마우스 | 왼쪽 · 오른쪽 스틱 |
| 쏘기 · 조준 / Fire · aim | 왼쪽 · 오른쪽 클릭 | RT · LT |
| 뛰기 · 대시 / Jump · dash | `Space` · `Shift` | A · LB |
| 재장전 · 칼 · 수류탄 / Reload · knife · grenade | `R` · `V` · `G` | X · RS · RB |
| 총 바꾸기 / Switch guns | `1`–`5` · 휠 · `E` | Y |
| 멈춤 · 전체 화면 / Pause · full screen | `Esc` · `F11` | Start |

키는 설정 › 게임 · 조작에서 모두 바꿀 수 있습니다. · Every key can be changed in Settings › Game & keys.

## 들어 있는 것 · What's inside
- **다섯 이야기 · Five records**: 훈련장 · 성채 초안 · 자기장 · A · B · C · 마지막 한 명 — 기록과 등급(S–C), 난이도 셋
- **스스로 바뀌는 전투장 · Shifting arenas**: 바닥 칸이 솟고 꺼져 벽 · 계단 · 엄폐물이 새로 생기고, 자기장에서는 바깥부터 사라집니다
- **메아리 · ECHO**: 가장 많이 쓴 총, 대시와 뛰기 횟수, 수류탄 습관을 그대로 따라 합니다
- **끝없는 시험 · Endless Trial**: 파도마다 증강 열다섯 가지 가운데 셋이 나오고 하나를 고름, 순위 열 자리
- 심플 다크 · 심플 라이트 · 자동, 한국어 · English, 번쩍임 · 흔들림 줄이기, 앱 안 업데이트

## 만든 방법 · How it works
- **규칙**: 1초 120번 같은 간격으로 진행 — 화면 주사율과 무관하고, 같은 입력이면 같은 결과
- **화면**: Direct3D 11 (HDR · 그림자 · 점광원 · 번짐). 모든 모양은 코드로 만들며 그림 파일이 없습니다. 그래픽 장치가 없으면 소프트웨어(WARP)로
- **소리**: 효과음과 네 곡을 켤 때 합성 (WASAPI)
- 추가 DLL 없음 — .NET Framework 4.8 (Windows 에 들어 있음)

## 빌드와 시험 · Build and test
```
dotnet build TinpNow.csproj -c Release
bash t.sh            # 규칙 시험 · rule tests
bash t.sh 9          # + 자동 플레이어로 모든 이야기를 난이도별 9판 · bot soak
bash go.sh           # 보이지 않는 데스크톱에서 실제 창을 자동 조작 · drive the real window on a hidden desktop
bash shot.sh out/a main,s5-echo --theme light --lang en   # 창 없이 화면 저장 · offscreen screenshots
```

MIT License · NAMU.LABS · kgy9948@naver.com

# ShootNow

**남은 플레이어: 1명.** — 마인크래프트 데이터팩 「There Is No Player」(TINP) 이전의 이야기를 담은 1인칭 슈팅
**Players inside: 1.** — A first-person shooter for Windows, set before the Minecraft data pack *There Is No Player* (TINP).

**[🌐 웹사이트 · Website](https://kgy9948.github.io/ShootNow/)** · [다운로드 · Download](../../releases/latest)

![ShootNow](docs/img/main-dark.png)

시설 Re:START의 봇은 사람을 보며 배웁니다. 마지막 플레이어가 되어 다섯 챕터를 돌파하고, 당신의 전투 습관을 복제한 봇 **메아리**와 맞서세요.
The bots at facility Re:START learn by watching people. Be the last player left, clear five chapters and meet **ECHO**, the bot that copied your habits.

## 조작 · Controls
| 하는 일 · Action | 키보드 · 마우스 | 게임패드 (Xbox) |
|---|---|---|
| 이동 · 시점 / Move · look | `W A S D` · 마우스 | 왼쪽 · 오른쪽 스틱 |
| 발사 · 조준 / Fire · aim | 왼쪽 · 오른쪽 클릭 | RT · LT |
| 점프 · 대시 / Jump · dash | `Space` · `Shift` | A · LB |
| 재장전 · 근접 공격 · 수류탄 / Reload · melee · grenade | `R` · `V` · `G` | X · RS · RB |
| 스킬 1 · 2 / Skill 1 · 2 | `Q` · `F` | 십자키 위 · 아래 |
| 대결 중 증강 고르기 / Pick an augment (versus) | `Z` · `X` · `C` | 십자키 왼쪽 · 오른쪽 · Back |
| 무기 교체 / Switch weapons | `1`–`5` · 휠 · `E` | Y |
| 일시 정지 · 전체 화면 / Pause · full screen | `Esc` · `F11` | Start |

키는 설정 › 게임 · 조작에서 모두 바꿀 수 있습니다. · Every key can be changed in Settings › Game & keys.

## 들어 있는 것 · What's inside
- **싱글 스토리 · Single: Story**: 다섯 챕터(훈련장 · 성채 시제품 · 자기장 · A · B · C · 마지막 한 명), 챕터별 최고 기록과 등급(S–C)
- **싱글 무한 · Single: Endless**: 웨이브마다 증강 열다섯 가지 가운데 셋이 나오고 하나를 선택, 난이도별 상위 10위
- **디펜스 · Defense**: 50웨이브 버티기. 처치 자금으로 무기 · 스킬 · 증강을 사고, 5웨이브마다 보스 / Survive 50 waves with a shop and a boss every fifth wave
- **데스매치 · 팀 매치 / Deathmatch · Team Match**: 봇과 함께 8명 난투, 팀 데스매치, 섬멸전. 규칙 8가지(일반 · 스킬 · 증강 · 슈퍼믹스 · 권총잡이 · 저격수 대결 · 칼전 · 원 샷, 원 킬)
- **훈련장 · Training Range**: 모든 무기와 스킬을 자유롭게 시험, 초당 피해와 명중률 표시
- **스킬 92종 · 증강 144종 / 92 skills · 144 augments**: 본편 There Is No Player에서 가져온 것 (1칸 = 1m, 체력 × 5)
- **멀티 플레이 · Multiplayer**: 2~4명이 협동 웨이브 · 디펜스 · 데스매치 · 팀 매치. 한 명이 방을 만들면 같은 네트워크에서는 자동으로 보이고, 주소로도 참가할 수 있음 (서버 · 계정 없음, TCP 47823) / Co-op waves for 2–4 players; rooms are listed on the same network or joined by address (no server or account)
- **스스로 바뀌는 전장 · Shifting arenas**: 바닥이 솟고 꺼지며 벽 · 계단 · 엄폐물이 새로 생기고, 자기장에서는 바깥쪽부터 사라집니다
- **메아리 · ECHO**: 주 무기, 대시와 점프 빈도, 수류탄 사용 습관을 그대로 따라 합니다
- 심플 다크 · 심플 라이트 · 자동, 한국어 · English, 번쩍임 · 흔들림 줄이기, 앱 안 업데이트

## 만든 방법 · How it works
- **규칙**: 1초 120번 같은 간격으로 진행 — 화면 주사율과 무관하고, 같은 입력이면 같은 결과
- **화면**: Direct3D 11 (HDR · 그림자 · 점광원 · 번짐). 모든 모양은 코드로 만들며 그림 파일이 없습니다. 그래픽 장치가 없으면 소프트웨어(WARP)로
- **소리**: 효과음과 네 곡을 켤 때 합성 (WASAPI)
- 추가 DLL 없음 — .NET Framework 4.8 (Windows 에 들어 있음)

## 빌드와 시험 · Build and test
```
dotnet build ShootNow.csproj -c Release
bash t.sh            # 규칙 시험 · rule tests
bash t.sh 9          # + 자동 플레이어로 모든 챕터를 난이도별 9판 · bot soak
bash go.sh           # 보이지 않는 데스크톱에서 실제 창을 자동 조작 · drive the real window on a hidden desktop
bash shot.sh out/a main,s5-echo --theme light --lang en   # 창 없이 화면 저장 · offscreen screenshots
```

MIT License · NAMU.LABS · kgy9948@naver.com

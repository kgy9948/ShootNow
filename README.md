# JustShoot

(옛 이름: ShootNow · Formerly ShootNow)

**하늘 도시 테세라를 되찾아라.** — 총 40종과 근접 무기 20종으로 싸우는 1인칭 슈팅
**Take back the sky city of Tessera.** — A first-person shooter for Windows with 40 guns and 20 melee weapons.

**[🌐 웹사이트 · Website](https://kgy9948.github.io/JustShoot/)** · [다운로드 · Download](../../releases/latest)

![JustShoot](docs/img/main-dark.png)

도시를 지키던 수호기가 사람을 내쫓았습니다. 탈환대가 되어 관제사 하린과 함께 다섯 챕터를 돌파하고, 당신의 전투 습관을 복제한 **미라주**와 맞서세요.
The wardens that protected the city have driven everyone out. Join the retake team, clear five chapters and face **MIRAGE**, the machine that copies your habits.

## 조작 · Controls
| 하는 일 · Action | 키보드 · 마우스 | 게임패드 (Xbox) |
|---|---|---|
| 이동 · 시점 / Move · look | `W A S D` · 마우스 | 왼쪽 · 오른쪽 스틱 |
| 발사 · 조준 / Fire · aim | 왼쪽 · 오른쪽 클릭 | RT · LT |
| 점프 · 대시 / Jump · dash | `Space` · `Shift` | A · LB |
| 재장전 · 근접 공격 · 수류탄 / Reload · melee · grenade | `R` · `V` · `G` | X · RS · RB |
| 스킬 1 · 2 / Skill 1 · 2 | `Q` · `F` | 십자키 위 · 아래 |
| 대결 중 증강 고르기 / Pick an augment (versus) | `Z` · `X` · `C` | 십자키 왼쪽 · 오른쪽 · Back |
| 무기 교체 / Switch weapons | `1`–`8` · 휠 · `E` | Y |
| 근접 무기 들기 / Hold melee weapon | `8` · `T` (왼쪽 클릭 약공격 · 오른쪽 클릭 강공격) | — |
| 일시 정지 · 전체 화면 / Pause · full screen | `Esc` · `F11` | Start |

키는 설정 › 게임 · 조작에서 모두 바꿀 수 있습니다. · Every key can be changed in Settings › Game & keys.

## 들어 있는 것 · What's inside
- **싱글 스토리 · Single: Story**: 다섯 챕터(하늘 승강장 · 구름 시장 · 떨어지는 거리 · 세 신호탑 · 테세라의 심장), 챕터별 최고 기록과 등급(S–C)
- **싱글 무한 · Single: Endless**: 웨이브마다 증강 셋이 나오고 하나를 선택, 난이도별 상위 10위
- **디펜스 · Defense**: 50웨이브 버티기. 처치 자금으로 무기 · 스킬 · 증강을 사고, 5웨이브마다 보스 / Survive 50 waves with a shop and a boss every fifth wave
- **데스매치 · 팀 매치 / Deathmatch · Team Match**: 봇과 함께 8명 난투, 팀 데스매치, 섬멸전. 규칙 8가지(일반 · 스킬 · 증강 · 슈퍼믹스 · 권총잡이 · 저격수 대결 · 칼전 · 원 샷, 원 킬)
- **훈련장 · Training Range**: 모든 무기와 스킬을 자유롭게 시험, 초당 피해와 명중률 표시
- **무기고 · Armory**: 총 40종(권총 · 기관단총 · 산탄총 · 돌격소총 · 경기관총 · 저격 · 특수), 맨주먹부터 전기톱까지 근접 무기 20종, 부착물 6칸(개머리판 · 총구 · 조준경 · 손잡이 · 탄창 · 퍼크)과 퍼크 19종 / 40 guns, 20 melee weapons, six attachment slots and 19 perks
- **스킬 92종 · 증강 180종 / 92 skills · 180 augments**
- **멀티 플레이 · Multiplayer**: 2~4명이 협동 웨이브 · 디펜스 · 데스매치 · 팀 매치. 한 명이 방을 만들면 같은 네트워크에서는 자동으로 보이고, 주소로도 참가할 수 있음 (서버 · 계정 없음, TCP 47823) / Co-op waves for 2–4 players; rooms are listed on the same network or joined by address (no server or account)
- **스스로 바뀌는 전장 · Shifting arenas**: 바닥이 솟고 꺼지며 벽 · 계단 · 엄폐물이 새로 생기고, 자기장에서는 바깥쪽부터 사라집니다
- **미라주 · MIRAGE**: 주 무기, 대시와 점프 빈도, 수류탄 사용 습관을 그대로 따라 합니다
- 심플 다크 · 심플 라이트 · 자동, 한국어 · English, 번쩍임 · 흔들림 줄이기, 앱 안 업데이트

## 만든 방법 · How it works
- **규칙**: 1초 120번 같은 간격으로 진행 — 화면 주사율과 무관하고, 같은 입력이면 같은 결과
- **화면**: Direct3D 11 (HDR · 그림자 · 점광원 · 번짐). 모든 모양은 코드로 만들며 그림 파일이 없습니다. 그래픽 장치가 없으면 소프트웨어(WARP)로
- **소리**: 효과음과 네 곡을 켤 때 합성 (WASAPI)
- 추가 DLL 없음 — .NET Framework 4.8 (Windows 에 들어 있음)

## 빌드와 시험 · Build and test
```
dotnet build JustShoot.csproj -c Release
bash t.sh            # 규칙 시험 · rule tests
bash t.sh 9          # + 자동 플레이어로 모든 챕터를 난이도별 9판 · bot soak
bash go.sh           # 보이지 않는 데스크톱에서 실제 창을 자동 조작 · drive the real window on a hidden desktop
bash shot.sh out/a main,s5-echo --theme light --lang en   # 창 없이 화면 저장 · offscreen screenshots
```

MIT License · NAMU.LABS · kgy9948@naver.com

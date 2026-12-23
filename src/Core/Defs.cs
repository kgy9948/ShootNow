// 무기 · 봇 · 증강 · 챕터의 정해진 값과 글
using System;
using System.Collections.Generic;

namespace NowPlay
{
    [Flags] internal enum B { Fwd = 1, Back = 2, Left = 4, Right = 8, Jump = 16, Dash = 32, Fire = 64, Aim = 128, Reload = 256, Melee = 512, Nade = 1024, Next = 2048, W1 = 4096, W2 = 8192, W3 = 16384, W4 = 32768, W5 = 65536 }
    internal struct Cmd { public double Mx, My, Yaw, Pitch; public B Held, Down; public int Wheel; }
    internal struct L2 { public string Ko, En; public L2(string k, string e) { Ko = k; En = e; } public string Get(bool en) => en ? En : Ko; public static implicit operator L2(string s) { int i = s.IndexOf('|'); return i < 0 ? new L2(s, s) : new L2(s.Substring(0, i), s.Substring(i + 1)); } }

    internal sealed class Gun { public string Name; public L2 Type; public double Dmg, Head = 2, Rpm, Reload, Hip, Aim, Kick, Fall0, Fall1, Zoom = 1.25, Move = 1; public int Mag, Pellets = 1, Give, Max; public bool Auto, Shells; }
    internal enum Foe { Target, Runner, Gunner, Shield, Drone, Sniper, Echo }
    internal sealed class FoeDef { public L2 Name; public double Hp, Speed, R = 0.38, H = 1.8; public int Score; public uint Color; }
    internal sealed class Aug { public string Id; public L2 Name, Desc; public int Max; public Aug(string id, L2 n, L2 d, int max) { Id = id; Name = n; Desc = d; Max = max; } }
    internal enum Goal { Lesson, Clear, Zone, Nodes, Boss, Endless }
    internal sealed class Wave { public string Map, Foes; public L2 Say; public Wave(string m, string f, string s = "") { Map = m; Foes = f; Say = s; } }
    internal sealed class Stage { public string Id; public L2 Title, Sub, Brief, After; public Goal Goal; public Wave[] Waves; public int[] Guns; public int Look; public double Par; }

    internal static class Def
    {
        // 무기 이름은 본편 There Is No Player 의 것 (여기서는 그 첫 시제품)
        public static readonly Gun[] Guns =
        {
            new Gun { Name = "Vallix P9", Type = "권총|Pistol", Dmg = 27, Rpm = 400, Reload = 1.15, Mag = 14, Hip = 0.9, Aim = 0.25, Kick = 0.9, Fall0 = 22, Fall1 = 45, Give = -1, Zoom = 1.25 },
            new Gun { Name = "Serpyx-9", Type = "기관단총|SMG", Dmg = 17, Rpm = 840, Reload = 1.6, Mag = 34, Hip = 1.9, Aim = 0.9, Kick = 0.5, Fall0 = 14, Fall1 = 32, Give = 102, Max = 204, Auto = true, Zoom = 1.2, Move = 1.04 },
            new Gun { Name = "Breachor P8", Type = "펌프액션 산탄총|Pump shotgun", Dmg = 13, Head = 1.4, Rpm = 72, Reload = 0.46, Mag = 7, Pellets = 10, Hip = 3.6, Aim = 2.7, Kick = 3.4, Fall0 = 8, Fall1 = 22, Give = 21, Max = 42, Shells = true, Zoom = 1.15 },
            new Gun { Name = "Karaxa AR-1", Type = "돌격소총|Assault rifle", Dmg = 26, Rpm = 620, Reload = 1.9, Mag = 30, Hip = 1.7, Aim = 0.32, Kick = 0.75, Fall0 = 30, Fall1 = 60, Give = 90, Max = 180, Auto = true, Zoom = 1.4, Move = 0.97 },
            new Gun { Name = "Marksel D14", Type = "지정사수소총|Marksman rifle", Dmg = 72, Head = 2.4, Rpm = 165, Reload = 2.1, Mag = 10, Hip = 3.2, Aim = 0.04, Kick = 2.4, Fall0 = 80, Fall1 = 120, Give = 30, Max = 60, Zoom = 2.6, Move = 0.94 },
        };
        public static readonly FoeDef[] Foes =
        {
            new FoeDef { Name = "표적|Target", Hp = 20, Score = 10, Color = 0xFFC24A }, new FoeDef { Name = "추격 봇|Runner", Hp = 46, Speed = 6.4, Score = 80, Color = 0xFF5A4D }, new FoeDef { Name = "사격 봇|Gunner", Hp = 78, Speed = 3.7, Score = 100, Color = 0xFF8A3A }, new FoeDef { Name = "방패 봇|Shield", Hp = 120, Speed = 2.5, R = 0.46, Score = 160, Color = 0x9A7BFF },
            new FoeDef { Name = "드론|Drone", Hp = 42, Speed = 5.2, R = 0.42, H = 0.7, Score = 120, Color = 0xFF4FA0 }, new FoeDef { Name = "저격 봇|Sniper", Hp = 64, Speed = 2.6, Score = 180, Color = 0xFFD23A }, new FoeDef { Name = "메아리|ECHO", Hp = 1500, Speed = 5.6, R = 0.4, Score = 3000, Color = 0x4FF0DE },
        };
        public static readonly Aug[] Augs =
        {
            new Aug("mag", "확장 탄창|Extended mags", "모든 무기의 탄창 용량 +30%|All magazines +30%", 2), new Aug("hands", "빠른 손놀림|Quick hands", "재장전 시간 25% 감소|Reload time -25%", 2), new Aug("light", "경량화|Lightweight", "이동 속도 +10%|Move 10% faster", 2), new Aug("jump", "점프 부츠|Spring boots", "공중에서 한 번 더 점프|Jump once more in mid-air", 1),
            new Aug("ap", "철갑탄|Armor piercing", "모든 총기 피해량 +15%|Gun damage +15%", 3), new Aug("hp", "체력 단련|Conditioning", "최대 체력 +30|Max health +30", 3), new Aug("refill", "탄약 회수|Ammo recovery", "적을 처치하면 탄창에 6발 충전|Kills load 6 rounds", 1), new Aug("rush", "속전속결|Blitz", "적을 처치하면 3초 동안 이동 속도 +30%|Kills give +30% move speed for 3 s", 1),
            new Aug("pierce", "관통탄|Piercing rounds", "총알이 적을 한 명 더 관통|Bullets pass through one more bot", 2), new Aug("dash", "대시 부츠|Dash boots", "대시 충전 횟수 +1|Store one more dash", 2), new Aug("nade", "폭발물 보급|Explosives", "웨이브마다 수류탄 +2, 폭발 범위 +25%|+2 grenades each wave, 25% wider blast", 2), new Aug("drain", "생명 흡수|Leech", "적을 처치하면 체력 +8 회복|Kills restore 8 health", 2),
            new Aug("head", "정밀 조준|Precision", "헤드샷 피해량 +40%|Headshot damage +40%", 2), new Aug("arc", "전격탄|Shock rounds", "적을 처치하면 주변 4m의 적에게 피해 35|Kills shock bots within 4 m for 35", 2), new Aug("guard", "응급 붕대|Second chance", "웨이브마다 한 번, 치명적인 피해를 받아도 생존|Survive one fatal hit each wave", 1),
        };
        // ── 전장 모양 (칸 30 × 30, 한 칸 2m) ──
        public static readonly Dictionary<string, string> Maps = new Dictionary<string, string>
        {
            ["range"] = "f1 9 2 12 26 0; f1 9 2 1 26 3; f1 20 2 1 26 3; f1 9 2 12 1 3; f1 11 8 3 1 1; f1 16 8 3 1 1; f1 10 12 10 1 1; f1 10 13 10 2 1; f1 10 18 4 1 1; f1 16 18 4 1 1; f1 10 27 10 1 3",
            ["yard"] = "f1 5 5 20 20 0; f4 9 9 2 2 1; f4 13 6 1 3 3; f4 6 13 3 1 3; f1 14 14 2 2 3; f4 11 12 1 2 1; f4 5 5 2 2 1.5; s4 7 5 3 1 1 0 e",
            ["cross"] = "f1 4 11 22 8 0; f1 11 4 8 22 0; f4 11 11 2 2 3; f4 7 13 1 2 1; f4 13 7 2 1 1; f1 14 14 2 2 1; f4 4 11 2 2 1; f4 11 4 2 2 1; f4 9 9 2 2 0",
            ["citadel"] = "f1 4 4 22 22 0; f1 10 10 10 10 1.5; s1 14 7 2 3 0.5 1.5 n; s1 14 20 2 3 0.5 1.5 s; s1 7 14 3 2 0.5 1.5 e; s1 20 14 3 2 0.5 1.5 w; f4 10 10 2 2 3.5; f1 13 13 4 4 2; f4 5 9 2 3 1; f4 9 5 3 1 3; f4 6 6 1 1 3; f1 14 14 2 2 2.5",
            ["wards"] = "f1 4 4 22 22 0; f4 8 4 1 6 3; f4 4 12 5 1 3; f4 12 8 1 3 3; f4 10 12 2 1 1; f4 14 10 1 2 1; f4 5 5 1 2 1; f1 13 13 4 4 1; f4 11 5 1 1 1; f4 6 14 1 1 1",
            ["towers"] = "f1 4 4 22 22 0; f4 7 7 3 3 2; s4 10 8 3 1 1.5 0.5 e; f4 7 7 1 1 3; f1 13 13 4 4 0; f1 12 14 1 2 1; f1 17 14 1 2 1; f1 14 12 2 1 1; f1 14 17 2 1 1; f4 12 5 1 2 3; f4 5 12 2 1 3; f4 4 4 2 2 1",
            ["island"] = "f1 3 3 24 24 0; f4 3 3 4 4 -40; f1 12 12 6 6 1; f1 13 13 4 4 2; s1 14 11 2 1 0.5 0.5 n; s1 14 18 2 1 0.5 0.5 n; f1 14 12 2 1 1; f1 14 13 2 1 1.5; f1 14 16 2 1 1.5; f4 7 7 2 1 1; f4 7 12 1 3 3; f4 11 5 2 1 1; f4 5 10 1 2 1; f4 9 9 1 1 3",
            ["nodes"] = "f1 3 3 24 24 0; f1 3 3 6 6 0.5; f1 4 4 4 4 1; f1 21 3 6 6 0.5; f1 22 4 4 4 1; f1 11 20 8 7 0.5; f1 12 21 6 5 1; f1 12 10 6 4 3; f1 9 12 2 1 1; f1 19 12 2 1 1; f1 4 13 1 4 3; f1 25 13 1 4 3; f1 7 16 2 2 1; f1 21 16 2 2 1; f1 13 5 1 3 1; f1 16 5 1 3 1; f1 14 17 2 1 1; f1 8 21 1 3 3; f1 21 21 1 3 3; f1 5 20 2 1 1; f1 23 20 2 1 1; f1 10 7 1 2 3; f1 19 7 1 2 3",
            ["throne"] = "f1 5 5 20 20 0; f4 5 5 3 3 -40; f1 12 12 6 6 0.5; f1 13 13 4 4 1; f4 9 9 1 1 3; f4 12 7 1 1 1; f4 7 12 1 1 1; f4 6 14 1 1 1",
            ["throne2"] = "f1 5 5 20 20 0; f4 5 5 3 3 -40; f4 10 10 2 2 1; f4 13 8 1 2 3; f4 8 13 2 1 3; f1 14 14 2 2 3; f4 13 11 1 1 1",
            ["throne3"] = "f1 6 6 18 18 0; f4 6 6 4 4 -40; f4 10 10 1 1 1; f4 12 13 1 1 1; f1 9 14 1 2 1; f1 20 14 1 2 1",
            ["halls"] = "f1 4 4 22 22 0; f4 4 7 4 1 3; f4 10 7 3 1 3; f4 7 9 1 3 3; f4 10 10 1 4 3; f4 13 10 1 1 3; f1 14 14 2 2 1; f4 12 13 1 1 1; f4 5 5 1 1 1; f4 5 13 1 1 1",
            ["steps"] = "f1 4 4 22 22 0; f1 4 4 22 3 1.5; f1 4 23 22 3 1.5; s1 6 7 3 2 1 0.5 n; s1 21 7 3 2 1 0.5 n; s1 6 21 3 2 0.5 1 n; s1 21 21 3 2 0.5 1 n; f2 13 7 4 1 3; f4 9 11 2 1 1; f4 13 13 1 1 3; f4 6 12 1 2 1; f4 11 4 1 1 2.5; f1 14 14 2 2 1",
        };
        static L2 T(string s) => s;
        public static readonly Stage[] Stages =
        {
            new Stage { Id = "s1", Title = "훈련장|The Range", Sub = "첫 번째 테스터|A new arrival", Goal = Goal.Lesson, Guns = new[] { 0 }, Look = 0, Par = 130, Brief = "시설 Re:START, 테스트 1일 차.\n남은 플레이어: 1명.\n봇은 아직 아무것도 모릅니다. 당신을 보며 배웁니다.|Facility Re:START, test day 1.\nPlayers inside: 1.\nThe bots know nothing yet. They learn by watching you.", After = "봇이 처음으로 사람처럼 걸었다. 우리는 기뻐했다.|For the first time, a bot walked the way a person walks. We were glad.",
                Waves = new[] { new Wave("range", ""), new Wave("yard", "R4", "실전용 전장을 생성합니다. 발밑을 조심하세요.|Building a live arena. Watch your footing."), new Wave("yard", "R3 G3", "이번 봇은 총을 들고 있습니다. 눈이 번쩍이면 곧 사격합니다.|These ones carry guns. When the eyes flare, they are about to fire.") } },
            new Stage { Id = "s2", Title = "성채 시제품|Citadel Prototype", Sub = "스스로 바뀌는 맵|The map rebuilds itself", Goal = Goal.Clear, Guns = new[] { 0, 1, 2 }, Look = 1, Par = 190, Brief = "테스트 40일 차. 이제 전장이 웨이브마다 스스로 모습을 바꿉니다.\n기관단총과 산탄총을 지급합니다.|Test day 40. The arena now reshapes itself between waves.\nSubmachine gun and shotgun issued.", After = "이제 맵을 만드는 사람은 없다. 사람들이 어디에 숨는지만 알려 주면 된다.|Nobody draws the maps any more. We only tell it where people hide.",
                Waves = new[] { new Wave("cross", "R5 G3"), new Wave("citadel", "G5 R3 S1", "방패 봇은 사격할 때 방패를 내립니다. 수류탄도 효과적입니다.|Shield bots lower the shield to fire. Grenades work too."), new Wave("citadel", "D4 R5", "위쪽을 확인하세요. 드론입니다.|Look up. Drones."), new Wave("wards", "G5 S2 R5 D2") } },
            new Stage { Id = "s3", Title = "자기장|The Zone", Sub = "사라지는 바닥|The floor goes away", Goal = Goal.Zone, Guns = new[] { 0, 1, 2, 3 }, Look = 2, Par = 150, Brief = "테스트 112일 차. 플레이어가 한곳에 숨지 못하도록 바깥쪽부터 바닥을 제거합니다.\n빨갛게 변한 바닥은 3초 뒤 무너집니다. 150초 동안 생존하세요.|Test day 112. To stop players from hiding, the floor is erased from the outside in.\nRed tiles fall in 3 seconds. Survive for 150 seconds.", After = "오늘 테스터 열한 명이 다시는 오지 않겠다고 했다. 명단에는 이제 한 명만 남았다.|Eleven testers said they would not come back. One name is left on the list.",
                Waves = new[] { new Wave("island", ""), new Wave("towers", ""), new Wave("cross", "") } },
            new Stage { Id = "s4", Title = "A · B · C|A · B · C", Sub = "지워지지 않는 기록|Erasing the record", Goal = Goal.Nodes, Guns = new[] { 0, 1, 2, 3, 4 }, Look = 3, Par = 160, Brief = "테스트 200일 차. 봇이 당신의 습관을 거의 다 복제했습니다.\n기록 장치 A · B · C를 점령해 기록을 덮어쓰세요. 장치 옆에 서 있으면 점령됩니다.|Test day 200. The bots have copied nearly all of your habits.\nTake recorders A, B and C and overwrite them. Just stand beside each one.", After = "덮어쓴 기록이 모두 복구됐다. 원본이 아직 안에 있기 때문이다.|Every record we wiped came back. The original is still inside.",
                Waves = new[] { new Wave("nodes", "") } },
            new Stage { Id = "s5", Title = "마지막 한 명|The Last Player", Sub = "당신을 닮은 존재|Something just like you", Goal = Goal.Boss, Guns = new[] { 0, 1, 2, 3, 4 }, Look = 4, Par = 250, Brief = "테스트 마지막 날.\n한 봇이 당신의 주 무기를 들고, 당신만큼 자주 회피하고, 당신처럼 점프합니다.\n그 봇의 이름은 메아리입니다.|The last day of testing.\nOne bot carries the gun you used most, dodges as often as you do and jumps like you.\nIts name is ECHO.", After = "",
                Waves = new[] { new Wave("halls", "R5 G4 D2", "마지막 테스트입니다.|This is the final test."), new Wave("steps", "G4 S2 N2 R4"), new Wave("throne", "E1", "플레이어 수를 다시 확인합니다… 2명.|Recounting players… 2.") } },
        };
        public static readonly Stage Endless = new Stage { Id = "endless", Title = "싱글 무한|Single: Endless", Sub = "웨이브마다 증강 하나|One augment per wave", Goal = Goal.Endless, Guns = new[] { 0 }, Look = 1, Par = 0, Brief = "", After = "", Waves = new Wave[0] };
        public static readonly Stage Multi = new Stage { Id = "multi", Title = "멀티 플레이|Multiplayer", Sub = "함께 버티기|Hold out together", Goal = Goal.Endless, Guns = new[] { 0 }, Look = 1, Par = 0, Brief = "", After = "", Waves = new Wave[0] };
        public static readonly string[] EndlessMaps = { "yard", "cross", "citadel", "wards", "towers", "island", "halls", "steps" };
    }
}

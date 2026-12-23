// 무기 · 봇 · 증강 · 챕터의 정해진 값과 글
using System;
using System.Collections.Generic;

namespace NowPlay
{
    [Flags] internal enum B { Fwd = 1, Back = 2, Left = 4, Right = 8, Jump = 16, Dash = 32, Fire = 64, Aim = 128, Reload = 256, Melee = 512, Nade = 1024, Next = 2048, W1 = 4096, W2 = 8192, W3 = 16384, W4 = 32768, W5 = 65536, Sk1 = 131072, Sk2 = 262144, A1 = 524288, A2 = 1048576, A3 = 2097152, W6 = 4194304, W7 = 8388608, W8 = 16777216 }
    internal struct Cmd { public double Mx, My, Yaw, Pitch; public B Held, Down; public int Wheel; }
    internal struct L2 { public string Ko, En; public L2(string k, string e) { Ko = k; En = e; } public string Get(bool en) => en ? En : Ko; public static implicit operator L2(string s) { int i = s.IndexOf('|'); return i < 0 ? new L2(s, s) : new L2(s.Substring(0, i), s.Substring(i + 1)); } }

    internal enum Foe { Target, Runner, Gunner, Shield, Drone, Sniper, Echo, Rival }
    internal sealed class FoeDef { public L2 Name; public double Hp, Speed, R = 0.38, H = 1.8; public int Score; public uint Color; }
    internal enum Goal { Lesson, Clear, Zone, Nodes, Boss, Endless, Range, Ffa, Team, Rounds, Defense }
    internal sealed class Wave { public string Map, Foes; public L2 Say; public Wave(string m, string f, string s = "") { Map = m; Foes = f; Say = s; } }
    internal sealed class Stage { public string Id; public L2 Title, Sub, Brief, After; public Goal Goal; public Wave[] Waves; public int[] Guns; public int Look; public double Par; }

    internal static class Def
    {
        public static Gun[] Guns => Arms.Guns;
        public static readonly FoeDef[] Foes =
        {
            new FoeDef { Name = "표적|Target", Hp = 20, Score = 10, Color = 0xFFC24A }, new FoeDef { Name = "추격 수호기|Chaser", Hp = 46, Speed = 6.4, Score = 80, Color = 0xFF5A4D }, new FoeDef { Name = "사격 수호기|Gunner", Hp = 78, Speed = 3.7, Score = 100, Color = 0xFF8A3A }, new FoeDef { Name = "방패 수호기|Shield", Hp = 120, Speed = 2.5, R = 0.46, Score = 160, Color = 0x9A7BFF },
            new FoeDef { Name = "순찰 드론|Drone", Hp = 42, Speed = 5.2, R = 0.42, H = 0.7, Score = 120, Color = 0xFF4FA0 }, new FoeDef { Name = "저격 수호기|Sniper", Hp = 64, Speed = 2.6, Score = 180, Color = 0xFFD23A }, new FoeDef { Name = "미라주|MIRAGE", Hp = 1500, Speed = 5.6, R = 0.4, Score = 3000, Color = 0x4FF0DE }, new FoeDef { Name = "상대|Rival", Hp = 100, Speed = 6, R = 0.38, Score = 100, Color = 0xFF5A4D },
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
            new Stage { Id = "s1", Title = "하늘 승강장|The Sky Dock", Sub = "탈환대의 첫 착륙|First landing", Goal = Goal.Lesson, Guns = new[] { 0 }, Look = 0, Par = 130, Brief = "하늘 도시 테세라. 움직이는 타일로 지은 이 도시는 스스로 거리를 짓고 고칩니다.\n보름 전, 도시를 지키던 수호기들이 주민을 침입자로 여기기 시작했습니다.\n주민은 모두 피난했고, 당신은 도시를 되찾으러 온 탈환대입니다.|Tessera is a city in the sky, built from tiles that lay and mend its own streets.\nTwo weeks ago its guardian machines began to treat the citizens as intruders.\nEveryone was evacuated. You are here to take the city back.", After = "승강장을 확보했다. 탈환대의 첫 깃발이 섰다.|The dock is ours. The first flag is up.",
                Waves = new[] { new Wave("range", ""), new Wave("yard", "R4", "거리가 움직이고 있어요. 수호기들이 알아챘습니다. 발밑을 조심하세요.|The streets are moving. The guardians know you are here. Watch your footing."), new Wave("yard", "R3 G3", "이번엔 총을 든 수호기입니다. 눈이 번쩍이면 곧 사격합니다.|These guardians carry guns. When the eyes flare, they are about to fire.") } },
            new Stage { Id = "s2", Title = "구름 시장|The Cloud Market", Sub = "스스로 바뀌는 거리|Streets that rearrange themselves", Goal = Goal.Clear, Guns = new[] { 0, 1, 2 }, Look = 1, Par = 190, Brief = "시장은 도시로 들어가는 길목입니다. 타일이 손님에 맞춰 가게를 늘리던 곳이라 거리가 쉴 새 없이 바뀝니다.\n기관단총과 산탄총을 보냅니다.|The market is the way into the city. Its tiles used to grow new stalls for the crowds, so the streets never stay still.\nSending a submachine gun and a shotgun.", After = "시장 끝 간판에 아직 불이 들어와 있었다. ‘곧 돌아올게요.’|A sign at the end of the market was still lit: “Back soon.”",
                Waves = new[] { new Wave("cross", "R5 G3"), new Wave("citadel", "G5 R3 S1", "방패를 든 수호기는 사격할 때 방패를 내립니다. 수류탄도 효과적이에요.|Shield guardians lower the shield to fire. Grenades work too."), new Wave("citadel", "D4 R5", "위쪽을 확인하세요. 순찰 드론입니다.|Look up. Patrol drones."), new Wave("wards", "G5 S2 R5 D2") } },
            new Stage { Id = "s3", Title = "떨어지는 거리|The Falling Quarter", Sub = "부력이 끊긴 구역|Where the lift gave out", Goal = Goal.Zone, Guns = new[] { 0, 1, 2, 3 }, Look = 2, Par = 150, Brief = "이 구역은 부력 장치가 꺼져 바깥쪽 거리부터 구름 아래로 떨어지고 있습니다.\n빨갛게 변한 바닥은 3초 뒤 무너집니다. 예비 부력이 켜질 때까지 150초 동안 버티세요.|The lift engines here are failing, and the streets are dropping into the clouds from the outside in.\nRed tiles fall in 3 seconds. Hold on for 150 seconds until the reserve lift starts.", After = "예비 부력 가동. 거리의 절반은 지켜 냈다.|Reserve lift online. We saved half the quarter.",
                Waves = new[] { new Wave("island", ""), new Wave("towers", ""), new Wave("cross", "") } },
            new Stage { Id = "s4", Title = "세 신호탑|Three Relays", Sub = "끊어진 목소리|A voice cut off", Goal = Goal.Nodes, Guns = new[] { 0, 1, 2, 4, 26, 3 }, Look = 3, Par = 160, Brief = "수호기들은 심장부의 잘못된 명령을 신호탑 세 곳으로 받고 있습니다.\n신호탑 A · B · C를 점령해 우리 신호로 바꾸세요. 옆에 서 있으면 점령됩니다.|The guardians receive the Heart's broken orders through three relays.\nTake relays A, B and C and switch them to our signal. Just stand beside each one.", After = "잡음 너머로 도시의 목소리가 돌아왔다. ‘여기는 테세라. 도와주세요.’|Through the static the city spoke again: “This is Tessera. Please help.”",
                Waves = new[] { new Wave("nodes", "") } },
            new Stage { Id = "s5", Title = "테세라의 심장|The Heart of Tessera", Sub = "거울 속의 적|The enemy in the mirror", Goal = Goal.Boss, Guns = new[] { 6, 13, 15, 34, 31, 3 }, Look = 4, Par = 250, Brief = "심장부를 다시 켜면 수호기들이 멈춥니다.\n마지막 문은 미라주가 지킵니다. 침입자의 전투를 베껴 싸우는 수호기입니다.\n당신의 주 무기를 들고, 당신만큼 회피하고, 당신처럼 점프할 겁니다.|Restart the Heart and the guardians will stand down.\nThe last door is held by MIRAGE, a guardian that fights by copying the intruder.\nIt will carry your main weapon, dodge as often as you do and jump like you.", After = "",
                Waves = new[] { new Wave("halls", "R5 G4 D2", "심장부 입구입니다. 조금만 더 힘내요.|This is the way to the Heart. Nearly there."), new Wave("steps", "G4 S2 N2 R4"), new Wave("throne", "E1", "강한 신호가 하나 잡혀요… 당신과 똑같이 움직입니다.|I am reading one strong signal… it moves exactly like you.") } },
        };
        public static readonly Stage Endless = new Stage { Id = "endless", Title = "싱글 무한|Single: Endless", Sub = "웨이브마다 증강 하나|One augment per wave", Goal = Goal.Endless, Guns = new[] { 0 }, Look = 1, Par = 0, Brief = "", After = "", Waves = new Wave[0] };
        public static readonly Stage Multi = new Stage { Id = "multi", Title = "멀티 플레이|Multiplayer", Sub = "함께 버티기|Hold out together", Goal = Goal.Endless, Guns = new[] { 0 }, Look = 1, Par = 0, Brief = "", After = "", Waves = new Wave[0] };
        public static readonly string[] EndlessMaps = { "yard", "cross", "citadel", "wards", "towers", "island", "halls", "steps" };
    }
}

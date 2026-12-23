// 모드: 훈련장 · 데스매치 · 팀 매치(팀 데스매치 · 섬멸전) · 디펜스(VS 언데드)
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    internal sealed class RuleDef { public L2 Name, Desc; public bool Skill, Aug; public RuleDef(string n, string d, bool s = false, bool a = false) { Name = n; Desc = d; Skill = s; Aug = a; } }
    internal sealed class Good { public int Code, Price; public L2 Name, Desc; public Good(int c, int p, string n, string d) { Code = c; Price = p; Name = n; Desc = d; } }
    internal static class Mode
    {
        /// <summary>데스매치 규칙 </summary>
        public static readonly RuleDef[] Rules =
        {
            new RuleDef("일반|Standard", "부활할 때마다 무작위 무기|Random weapon on every respawn"), new RuleDef("스킬|Skill", "일반 규칙 + 내가 고른 스킬 두 개|Standard plus the two skills you chose", true), new RuleDef("증강|Augment", "처치할 때마다 증강을 하나 선택|Choose an augment for every kill", false, true), new RuleDef("슈퍼믹스|Supermix", "스킬과 증강을 모두 사용|Skills and augments together", true, true),
            new RuleDef("권총잡이|Pistols only", "권총과 근접 공격만 사용|Pistol and melee only"), new RuleDef("저격수 대결|Snipers", "지정사수소총과 근접 공격만 사용|Marksman rifle and melee only"), new RuleDef("칼전|Knives", "근접 공격만 사용|Melee only"), new RuleDef("원 샷, 원 킬|One Shot, One Kill", "한 발이면 쓰러짐. 탄창 1발, 재장전 5초|One hit kills. One round per magazine, 5 s reload"),
        };
        static Stage S(string id, string title, string sub, Goal g, int look) => new Stage { Id = id, Title = title, Sub = sub, Goal = g, Guns = new[] { 0 }, Look = look, Brief = "", After = "", Waves = new Wave[0] };
        public static readonly Stage Range = S("range", "훈련장|Training Range", "무기와 스킬을 자유롭게 시험|Try every weapon and skill", Goal.Range, 0), Ffa = S("ffa", "데스매치|Deathmatch", "모두가 적|Everyone for themselves", Goal.Ffa, 4), Team = S("team", "팀 데스매치|Team Deathmatch", "레드 대 블루|Red versus Blue", Goal.Team, 3), Rounds = S("rounds", "섬멸전|Annihilation", "부활 없이 3라운드 선승|No respawns, first to 3 rounds", Goal.Rounds, 2), Defense = S("defense", "디펜스|Defense", "50웨이브 생존|Survive 50 waves", Goal.Defense, 1);
        public static readonly Stage[] All = { Def.Endless, Def.Multi, Range, Ffa, Team, Rounds, Defense }; public static Stage Get(string id) => All.FirstOrDefault(s => s.Id == id);
        public static bool IsVersus(Goal g) => g == Goal.Ffa || g == Goal.Team || g == Goal.Rounds;
        public static readonly string[] BotNames = { "가람", "나래", "다온", "라온", "마루", "바름", "새론", "아라", "자람", "찬솔", "푸름", "하늘" }, BotNamesE = { "Ash", "Birch", "Cedar", "Dune", "Ember", "Flint", "Gale", "Haze", "Iris", "Jade", "Kite", "Lark" };
        /// <summary>디펜스 상점</summary>
        public static readonly Good[] Shop =
        {
            new Good(0, 200, "탄약 가득|Full ammo", "모든 무기의 예비 탄약|Reserve ammo for every weapon"), new Good(1, 150, "체력 회복|Heal", "체력 100 회복|Restore 100 health"), new Good(2, 100, "수류탄|Grenade", "수류탄 1개|One grenade"), new Good(3, 500, "방탄복|Body armor", "받는 피해 -12% (3번까지)|Damage taken -12% (up to 3)"), new Good(4, 800, "생명의 심장|Heart of life", "최대 체력 +20|Max health +20"),
            new Good(20, 800, "무작위 스킬|Random skill", "스킬 하나를 무작위로 획득|Learn a random skill"), new Good(21, 1500, "증강|Augment", "증강 셋 가운데 하나를 선택|Choose one of three augments"),
        };
    }

    internal sealed partial class Game
    {
        public int Rule, KillGoal = 25, Money = 500, Deaths, Winner = -1, RoundN, HitN; public double TimeLeft, RespT, MatchT; public readonly int[] RoundW = new int[3]; public bool Versus => Mode.IsVersus(St.Goal); public bool Respawns => St.Goal == Goal.Ffa || St.Goal == Goal.Team; public bool UseSkills => Versus ? Mode.Rules[Rule].Skill : St.Goal == Goal.Endless || St.Goal == Goal.Defense || St.Goal == Goal.Range; public readonly List<int> Asks = new List<int>(); public double DmgDone, DmgWin; double _dpsT; public double Dps; double _shift;
        /// <summary>무기고에서 정한 부착물과 근접 무기</summary>
        public void SetGear(int who, int[] att, int blade) { Use(who); for (int i = 0; i < Arms.N; i++) Att[i] = att != null && i < att.Length ? Arms.Clean(i, att[i]) : 0; Blade = Math.Max(0, Math.Min(blade, Arms.Blades.Length - 1)); if (Rule == 6 && Blade == 0) Blade = 1 + _r.Int(Arms.Blades.Length - 1); for (int i = 0; i < Arms.N; i++) if (Own[i] && Mag[i] > 0) Mag[i] = MagMax(i); Use(Local); }
        /// <summary>처음 스킬 두 개</summary>
        public void Loadout(int who, int a, int b) { Heroes[who].Want = new[] { Skills.Get(a) == null ? 0 : a, Skills.Get(b) == null || a == b ? 0 : b }; if (!UseSkills) return; Use(who); SetSkill(0, Heroes[who].Want[0]); SetSkill(1, Heroes[who].Want[1]); Use(Local); }
        void SetupMode(int humans, int bots, int rule, int goal)
        {
            Rule = Versus ? Math.Max(0, Math.Min(rule, Mode.Rules.Length - 1)) : 0; if (goal > 0) KillGoal = goal; else KillGoal = St.Goal == Goal.Team ? 50 : 25; for (int i = 0; i < Heroes.Count; i++) { Heroes[i].Team = !Versus ? 1 : St.Goal == Goal.Ffa ? i + 10 : i % 2 + 1; if (i < humans) continue; int k = i - humans; Heroes[i].Name = Mode.BotNames[k % 12]; Heroes[i].NameE = Mode.BotNamesE[k % 12]; Use(i); Heroes[i].Brain = new Bot(this, (ulong)(k * 77 + 5) ^ _seed, Diff == 0 ? 0.28 : Diff == 1 ? 0.5 : 0.75); }
            Use(0); if (St.Goal == Goal.Range) { for (int i = 0; i < Arms.N; i++) Grant(i, true); Cur = 3; P = new V3(0, World.Pos(4), 0); Yaw = 0; } if (!Versus) return; MatchT = St.Goal == Goal.Rounds ? 120 : 480; TimeLeft = MatchT; SetMap(Def.EndlessMaps[_r.Int(Def.EndlessMaps.Length)], true); _shift = 100; for (int i = 0; i < Heroes.Count; i++) { Use(i); if (i >= humans) { var l = Skills.All; Heroes[i].Want = new[] { l[_r.Int(l.Length)].Id, l[_r.Int(l.Length)].Id }; } HeroSpawn(); } Use(0); SyncRivals();
        }
        /// <summary>대결 모드에서 태어남: 상대에게서 먼 자리, 새 장비</summary>
        void HeroSpawn()
        {
            V3 best = P; double bs = -1e9; for (int n = 0; n < 60; n++) { int i = _r.Int(World.N), j = _r.Int(World.N); double z = W.To[i, j]; if (z <= World.Void || z > 1.6 || W.Warn[i, j] > 0 || Over.ContainsKey(i * 100 + j)) continue; V3 p = new V3(World.Pos(i), World.Pos(j), z); double near = 60, mate = 60; for (int k = 0; k < Heroes.Count; k++) { if (k == _cur || DeadAt(k) || !Placed(k)) continue; double d = (At(k) - p).Len; if (Foe2(_cur, k)) near = Math.Min(near, d); else mate = Math.Min(mate, d); } if (Math.Min(near, mate) < 1.6) continue; double s = Math.Min(near, 26) + _r.D() * 5; if (St.Goal != Goal.Ffa) s += St.Goal == Goal.Rounds || Time < 1 ? (Heroes[_cur].Team == 1 ? -p.Y : p.Y) * 0.8 : -Math.Min(mate, 20) * 0.3; if (s > bs) { bs = s; best = p; } }
            Heroes[_cur].Placed = true; P = Safe = best; V = default(V3); OnGround = true; Dead = false; Air = Hover = DashT = StepUp = 0; Reloading = false; NextGun = -1; Array.Clear(F, 0, F.Length); Yaw = Math.Atan2(-P.X, -P.Y); Pitch = 0; TurnTo = Yaw; Turns++; HurtT = 99; Hp = HpMax; Nades = 1; DashN = DashMax; AnchorOn = false;
            for (int i = 0; i < Arms.N; i++) Own[i] = false; Func<int, int> any = c => { var l = Arms.InCat(c); return l[_r.Int(l.Length)]; }; bool ai = Heroes[_cur].Brain != null; int g = Rule == 4 ? any(0) : Rule == 7 || Rule == 6 ? 0 : Rule == 5 ? any(5) : any(new[] { 1, 1, 2, 2, 3, 3, 3, 4, 5, 6 }[_r.Int(10)]), g2 = Rule == 7 || Rule == 6 || Rule == 4 ? 0 : any(0); if (ai) { Array.Clear(Att, 0, Att.Length); Att[g] = Arms.Random(g, _r, 0.45, 0.2); Blade = _r.Int(Arms.Blades.Length); } else if (Rule == 6 && Heroes[_cur].RandomBlade) Blade = 1 + _r.Int(Arms.Blades.Length - 1); if (Rule != 5) Grant(g2, true); Grant(g, true); Cur = Last = g; OutM = Rule == 6; ComboN = BurstN = MomN = 0; SpinK = MeleeT = 0; if (Rule == 5) Res[g] *= 2; if (Rule == 6) { Mag[0] = Res[0] = 0; Nades = 0; } if (Rule == 7) { Mag[0] = 1; Res[0] = 15; Nades = 0; } SwapT = 0.3; FireT = 0; if (Mode.Rules[Rule].Skill) for (int s = 0; s < 2; s++) { if (Sk[s] == 0) SetSkill(s, Heroes[_cur].Want[s]); } FullMags(); Fresh(); Buff(Fx.Inv, 1.5); Cue("spawnme", P);
        }
        bool Placed(int k) => Heroes[k].Placed;
        /// <summary>대결 모드에서 쓰러짐</summary>
        void Fallen(int by) { Dead = true; Deaths++; Offer = null; RespT = 3; V = new V3(0, 0, 2); int me = _cur; Cue("dead", P, by, me); if (by >= 0 && by != me) { Use(by); Kills++; Combo = 0; OnKill(); if (Mode.Rules[Rule].Aug) { OfferN++; } Use(me); } }
        public int OfferN;
        void Match()
        {
            if (Phase == "ready") { if (PhaseT > 2.5) { Phase = "fight"; PhaseT = 0; Cue("wave", P, 0); } return; } if (Phase == "round") { if (PhaseT > 4) { RoundN++; TimeLeft = MatchT; SetMap(NextMap(), false); for (int i = 0; i < Heroes.Count; i++) Heroes[i].Placed = false; Party(i => { HeroSpawn(); Hover = 3; }); Zones.Clear(); Over.Clear(); Pets.Clear(); Shots.Clear(); Bombs.Clear(); Phase = "fight"; PhaseT = 0; Cue("wave", P, RoundN); } return; }
            if (Phase != "fight") return; TimeLeft -= Dt; Party(i => { if (Dead) { if (Respawns && (RespT -= Dt) <= 0) HeroSpawn(); return; } if (OfferN > 0 && Offer == null) { OfferN--; Offer = Deal(); if (Offer != null) Cue("offer"); } if (Heroes[i].Brain != null && Offer != null) Pick(_r.Int(Offer.Length)); });
            if (St.Goal == Goal.Rounds) { bool a = false, b = false; for (int i = 0; i < Heroes.Count; i++) if (!DeadAt(i)) { if (Heroes[i].Team == 1) a = true; else b = true; } if (a && b && TimeLeft > 0) return; int w = a && b ? (Alive(1) == Alive(2) ? 0 : Alive(1) > Alive(2) ? 1 : 2) : a ? 1 : b ? 2 : 0; RoundW[w]++; if (w > 0 && RoundW[w] >= 3) { End(w); return; } Phase = "round"; PhaseT = 0; Cue("roundend", P, w); return; }
            if ((_shift -= Dt) <= 0) { _shift = 100; SetMap(NextMap(), false); SayL("전장이 바뀝니다.", "The arena is changing."); }
            if (St.Goal == Goal.Team) { int a = TeamKills(1), b = TeamKills(2); if (a >= KillGoal || b >= KillGoal || TimeLeft <= 0) End(a == b ? 0 : a > b ? 1 : 2); } else { int top = Enumerable.Range(0, Heroes.Count).Where(i => !Heroes[i].Gone).OrderByDescending(KillsOf).First(); if (KillsOf(top) >= KillGoal || TimeLeft <= 0) End(top); }
        }
        string NextMap() { string m; do m = Def.EndlessMaps[_r.Int(Def.EndlessMaps.Length)]; while (m == Map); return m; } public int Alive(int team) { int n = 0; for (int i = 0; i < Heroes.Count; i++) if (Heroes[i].Team == team && !DeadAt(i)) n++; return n; } public int TeamKills(int t) { int n = 0; for (int i = 0; i < Heroes.Count; i++) if (Heroes[i].Team == t) n += KillsOf(i); return n; } public int DeathsOf(int i) => i == _cur ? Deaths : Heroes[i].Deaths;
        /// <summary>대결 끝. 개인전은 사람 번호, 팀전은 팀 번호 (0 = 무승부)</summary>
        void End(int w) { Winner = w; Lost = true; Phase = "end"; PhaseT = 0; TimeLeft = Math.Max(0, TimeLeft); Shots.Clear(); Bombs.Clear(); Cue("won", P); }
        /// <summary>i 번째 사람의 결과: 1 승 0 무 -1 패</summary>
        public int ResultOf(int i) => Winner < 0 ? -1 : St.Goal == Goal.Ffa ? (Winner == i ? 1 : -1) : Winner == 0 ? 0 : Heroes[i].Team == Winner ? 1 : -1;

        // ── 훈련장 ──
        void RangeTick()
        {
            if (Phase == "ready") { Phase = "fight"; SayL("훈련장입니다. 탄약은 무한이고 스킬은 빠르게 충전됩니다.", "Training range. Ammo is unlimited and skills recharge quickly."); } FullAmmo(); Nades = Math.Max(Nades, 2); if ((_dpsT -= Dt) <= 0) { _dpsT = 1; Dps = Dps * 0.35 + DmgWin * 0.65; DmgWin = 0; if (Dps < 1) Dps = 0; }
            foreach (var u in Foes) if (u.Kind == Foe.Target && u.Speed > 0) { u.V = new V3(Math.Cos(Time * u.Speed + u.Id) * u.Speed * 3, 0, 0); u.P.X = u.Home + Math.Sin(Time * u.Speed + u.Id) * 3; }
            if ((_spawnT -= Dt) > 0) return; _spawnT = 0.5; double[] xs = { -7, -2.5, 3, 7.5, -5, 5, 0, -8, 8 }; int[] js = { 14, 16, 14, 16, 20, 20, 23, 26, 26 }; for (int i = 0; i < xs.Length; i++) { int id = 5000 + i; if (Foes.Any(x => x.Id == id)) continue; double y = World.Pos(js[i]); bool mv = i >= 4; Foes.Add(new Unit { Id = id, Kind = Foe.Target, Def = Def.Foes[0], Hp = 120, Max = 120, P = new V3(xs[i], y, W.At(xs[i], y)), Home = xs[i], Speed = mv ? 0.7 + i * 0.08 : 0, Yaw = Math.PI, S = St2.Move }); break; }
        }

        // ── 디펜스 ──
        void DefenseWave() { int r = WaveN + 1, n = Math.Min(150, 6 + 3 * r + 2 * r * (Here - 1)); _alive = Math.Min(24, 8 + r / 3 + Diff * 2 + 3 * (Here - 1)); for (int i = 0; i < n; i++) { int t = _r.Int(Math.Min(9, 4 + r)); _queue.Enqueue(t < 4 ? Foe.Runner : t < 6 ? Foe.Gunner : t < 7 ? Foe.Drone : t < 8 ? Foe.Shield : r >= 8 ? Foe.Sniper : Foe.Gunner); } if (r % 5 == 0) { _bossQ = true; SayL("보스가 나타납니다.", "A boss is coming."); } }
        bool _bossQ; public Unit Boss => Foes.Find(u => u.Boss);
        public void Buy(int code)
        {
            if (Remote) { Asks.Add(100 + code); return; } if (St.Goal != Goal.Defense || Dead) return; int price; if (code >= 1000) { var k = Skills.Get(code - 1000); if (k == null) return; price = 1200; } else if (code >= 700) { if (code - 700 >= Arms.Blades.Length) return; price = 400; } else if (code >= 500) { if (code - 500 >= Arms.N) return; price = Math.Max(100, Def.Guns[code - 500].Price); } else { var g = Mode.Shop.FirstOrDefault(x => x.Code == code); if (g == null) return; price = g.Price; } if (Money < price || code == 3 && VestN >= 3 || code == 1 && Hp >= HpMax || code == 21 && Offer != null || code >= 500 && code < 700 && Own[code - 500] || code >= 700 && code < 900 && Blade == code - 700) { Cue("empty"); return; } Money -= price; Cue("aug");
            switch (code) { case 0: FullAmmo(); break; case 1: Heal(100); break; case 2: Nades = Math.Min(9, Nades + 1); break; case 3: VestN++; break; case 4: HpPlus += 20; Recalc(); break; case 20: { var l = Skills.All.Where(s => s.Id != Sk[0] && s.Id != Sk[1]).ToList(); Learn(l[_r.Int(l.Count)].Id); break; } case 21: Offer = Deal(); break; default: if (code >= 1000) Learn(code - 1000); else if (code >= 700) Blade = code - 700; else { Grant(code - 500, true); NextGun = code - 500; OutM = false; SwapT = 0.36; } break; }
        }
        public void ReadyUp() { if (Remote) { Asks.Add(99); return; } Heroes[_cur].Ready = true; }
        bool AllReady { get { foreach (var h in Heroes) if (!h.Gone && !h.Ready && h.Brain == null) return false; return true; } }
        /// <summary>참가자가 부탁한 것: 0~8 증강 고르기 · 9 새로 고침 · 99 준비 · 100+ 사기</summary>
        public void Ask(int who, int k) { if (who < 0 || who >= Heroes.Count) return; Use(who); if (k < 10) Pick(k); else if (k == 99) ReadyUp(); else if (k >= 100) Buy(k - 100); Use(Local); }
    }
}

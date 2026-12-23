// 스킬 · 상태 · 장판 · 소환물 · 증강 효과. 모두 "지금 올라가 있는 사람"(Use) 기준으로 동작한다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    /// <summary>한 사람의 상태 값 (남은 초 또는 세기)</summary>
    internal static class Fx { public const int Inv = 0, Abs = 1, AbsT = 2, Spd = 3, SpdK = 4, Reg = 5, Res = 6, ResK = 7, Rapid = 8, Cloak = 9, InfM = 10, Gold = 11, Slow = 12, SlowK = 13, Stun = 14, Jam = 15, NoSk = 16, Mark = 17, Weak = 18, Poison = 19, Charge = 20, Slam = 21, Barrage = 22, Blades = 23, Saw = 24, Bees = 25, Parry = 26, Small = 27, Seen = 28, Radar = 29, Adapt = 30, Luck = 31, Band = 32, Totem = 33, VmpCd = 34, ShkCd = 35, Hook = 36, Fly = 37, T1 = 38, T2 = 39, SlamD = 40, SlamR = 41, Coup = 42, Burn = 43, N = 44; public static readonly HashSet<int> Hold = new HashSet<int> { Abs, SpdK, ResK, SlowK, Luck, Band, Totem, T1, T2, SlamD, SlamR, Coup }; }
    internal enum ZK { Bomb, Bolt, Laser, Fire, Gas, Rain, Ice, Pull, Stasis, Smoke, Mine, Trap, Heal, Flag, Scan, Wind, Wall }
    internal sealed class Zone { public int Id, Kind, Who; public V3 P, D; public double R, T, Delay, Dmg, Every, Acc; public ZK K => (ZK)Kind; public int[] Cells; }
    internal sealed class Pet { public int Kind, Who, Ammo; public V3 P, V; public double Yaw, T, Cd, Kick; }

    internal sealed partial class Game
    {
        public double[] F = new double[Fx.N]; public int[] Sk = { 0, 0 }, SkN = new int[2], SkK = new int[2]; public double[] SkT = new double[2]; public V3 AnchorP, HookP; public bool AnchorOn; public Dictionary<string, double> Ax = new Dictionary<string, double>(); double[] _past = new double[4 * 40]; int _pastN; double _pastT;
        public readonly List<Zone> Zones = new List<Zone>(); public readonly List<Pet> Pets = new List<Pet>(); public readonly List<Unit> Rivals = new List<Unit>(); int _zid; public double A(string k) { double v; return Ax.TryGetValue(k, out v) ? v : 0; } bool HasSkills => (Sk[0] | Sk[1]) != 0;
        double[] FxOf(int i) => i == _cur ? F : Heroes[i].F; public int TeamOf(int i) => Heroes[i].Team; public bool Foe2(int i, int j) => i != j && Heroes[i].Team != Heroes[j].Team; double AxOf(int i, string k) { double v; return (i == _cur ? Ax : Heroes[i].Ax).TryGetValue(k, out v) ? v : 0; }

        // ── 상대 목록 (봇 + 다른 팀 사람) ──
        void SyncRivals()
        {
            if (!Versus) return; while (Rivals.Count < Heroes.Count) Rivals.Add(new Unit { Id = -1 - Rivals.Count, HeroIx = Rivals.Count, Kind = Foe.Rival, Def = Def.Foes[7], S = St2.Move, Ground = true }); for (int i = 0; i < Heroes.Count; i++) { var u = Rivals[i]; var h = Heroes[i]; bool c = i == _cur; u.P = Remote && i != Local ? h.Vis : At(i); u.V = c ? V : h.V; u.Yaw = c ? Yaw : h.Yaw; u.Hp = DeadAt(i) ? 0 : c ? Hp : h.Hp; u.Max = c ? HpMax : h.HpMax; u.Size = SizeOf(i); }
        }
        public double SizeOf(int i) => Math.Max(0.45, (1 + AxOf(i, "scl") / 100) * (FxOf(i)[Fx.Small] > 0 ? 0.55 : 1));
        /// <summary>지금 사람의 적 (살아 있는 것만)</summary>
        public IEnumerable<Unit> Enemies() { for (int i = Foes.Count - 1; i >= 0; i--) if (i < Foes.Count && Foes[i].Hp > 0 && Foes[i].S != St2.Spawn) yield return Foes[i]; if (Versus) for (int i = 0; i < Rivals.Count; i++) if (Foe2(_cur, i) && !DeadAt(i)) yield return Rivals[i]; }
        List<Unit> Around(V3 p, double r) { var l = new List<Unit>(); foreach (var u in Enemies()) if ((u.Mid - p).Len < r + 0.4 || (u.P - p).Len < r) l.Add(u); return l; }
        /// <summary>연막 너머는 보이지 않음</summary>
        public bool Smoked(V3 a, V3 b) { foreach (var z in Zones) { if (z.K != ZK.Smoke) continue; V3 d = b - a; double l = d.Len; if (l < 0.1) continue; d = d * (1 / l); double t = Mth.Clamp((z.P + new V3(0, 0, 1.4) - a).Dot(d), 0, l); if ((a + d * t - z.P - new V3(0, 0, 1.4)).Len < z.R * 0.85) return true; } return false; }
        bool Hidden(int i, V3 from) => (FxOf(i)[Fx.Cloak] > 0 || AxOf(i, "inv") > 0) && FxOf(i)[Fx.Seen] <= 0 && (At(i) - from).Len > 5;
        /// <summary>지금 사람이 상대를 볼 수 있는가 (자동 플레이어용)</summary>
        public bool CanSee(Unit u) => W.Sees(Eye, u.Mid) && !Smoked(Eye, u.Mid) && (u.HeroIx < 0 || !Hidden(u.HeroIx, P));
        /// <summary>위치 막대와 벽 너머 표시에 보일 상대인가</summary>
        public bool Shown(Unit u) { if (!Versus) return true; if (F[Fx.Radar] > 0 || FxOf(u.HeroIx)[Fx.Seen] > 0 || AxOf(u.HeroIx, "glow") > 0) return true; return A("hawk") > 0 && (u.P - P).Len < 48; }

        // ── 상대에게 거는 상태 ──
        double Tough(int i) => 1 - AxOf(i, "ten") / 100; public void Slow(Unit u, double t, double k = 0.6) { if (Remote) return; if (u.HeroIx >= 0) { var f = FxOf(u.HeroIx); if (f[Fx.Inv] > 0) return; t *= Tough(u.HeroIx); f[Fx.Slow] = Math.Max(f[Fx.Slow], t); f[Fx.SlowK] = Math.Max(f[Fx.Slow] > 0 ? f[Fx.SlowK] : 0, k); } else u.SlowT = Math.Max(u.SlowT, u.Kind == Foe.Echo || u.Boss ? t * 0.4 : t); }
        public void Stun(Unit u, double t) { if (Remote || t <= 0) return; if (u.HeroIx >= 0) { var f = FxOf(u.HeroIx); if (f[Fx.Inv] <= 0) f[Fx.Stun] = Math.Max(f[Fx.Stun], t * Tough(u.HeroIx)); } else if (u.Kind == Foe.Echo || u.Boss) u.SlowT = Math.Max(u.SlowT, t * 0.6); else if (u.Kind != Foe.Target) { u.S = St2.Stun; u.T = Math.Max(u.S == St2.Stun ? u.T : 0, t); u.Burst = 0; } }
        public void Jam(Unit u, double t) { if (Remote || t <= 0) return; if (u.HeroIx >= 0) FxOf(u.HeroIx)[Fx.Jam] = Math.Max(FxOf(u.HeroIx)[Fx.Jam], t); else u.JamT = Math.Max(u.JamT, t); }
        public void Reveal(Unit u, double t) { if (Remote || t <= 0) return; if (u.HeroIx >= 0) FxOf(u.HeroIx)[Fx.Seen] = Math.Max(FxOf(u.HeroIx)[Fx.Seen], t); }
        public void Poison(Unit u, double t) { if (Remote) return; if (u.HeroIx >= 0) FxOf(u.HeroIx)[Fx.Poison] = Math.Max(FxOf(u.HeroIx)[Fx.Poison], t); else u.PoisonT = Math.Max(u.PoisonT, t); }
        public void Burn(Unit u, double t) { if (Remote) return; if (u.HeroIx >= 0) FxOf(u.HeroIx)[Fx.Burn] = Math.Max(FxOf(u.HeroIx)[Fx.Burn], t); else u.BurnT = Math.Max(u.BurnT, t); }
        public void Push(Unit u, V3 v) { if (Remote || u.Kind == Foe.Target) return; if (u.HeroIx >= 0) { int k = u.HeroIx; if (FxOf(k)[Fx.Inv] > 0) return; if (k == _cur) { V = V + v; F[Fx.Fly] = 0.3; if (v.Z > 1) OnGround = false; } else { Heroes[k].V = Heroes[k].V + v; Heroes[k].F[Fx.Fly] = 0.3; if (v.Z > 1) Heroes[k].OnGround = false; } } else { double m = u.Boss ? 0.2 : 1; u.V = u.V + v * m; if (v.Z > 1 && !u.Boss && u.Kind != Foe.Drone) u.Ground = false; } }
        public void Drag(Unit u) { V3 to = Floor(P + V3.Dir(Yaw, 0) * 1.8); if (Remote || u.Boss || u.Kind == Foe.Echo) return; if (u.HeroIx >= 0) MoveHero(u.HeroIx, to); else if (u.Kind != Foe.Target) u.P = to; Slow(u, 1); Cue("warp", to); }
        void MoveHero(int i, V3 p) { if (i == _cur) { P = p; V = default(V3); Safe = p; } else { Heroes[i].P = p; Heroes[i].V = default(V3); Heroes[i].Safe = p; } }
        public V3 Floor(V3 p) { V3 q = Near2(p); return q; } V3 Near2(V3 p) { double g = W.At(p.X, p.Y); if (g > World.Void && g < 2.7) return new V3(p.X, p.Y, g); V3 n = Near(p); return new V3(n.X, n.Y, Math.Max(n.Z, W.At(n.X, n.Y))); }

        // ── 나에게 거는 상태 ──
        public void Buff(int k, double t) => F[k] = Math.Max(F[k], t); public void Speed(double k, double t) { F[Fx.SpdK] = F[Fx.Spd] > 0 ? Math.Max(F[Fx.SpdK], k) : k; F[Fx.Spd] = Math.Max(F[Fx.Spd], t); } public void Resist(double k, double t) { F[Fx.ResK] = F[Fx.Res] > 0 ? Math.Max(F[Fx.ResK], k) : k; F[Fx.Res] = Math.Max(F[Fx.Res], t); }
        public void Regen(double t) => Buff(Fx.Reg, t); public void Shield(double v, double t) { F[Fx.Abs] = Math.Max(F[Fx.Abs], v); F[Fx.AbsT] = Math.Max(F[Fx.AbsT], t); } public void Heal(double v) { if (!Dead) Hp = Math.Min(HpMax, Hp + v); } public void Clean() { F[Fx.Slow] = F[Fx.Stun] = F[Fx.Poison] = F[Fx.Jam] = F[Fx.Weak] = F[Fx.Seen] = F[Fx.Burn] = 0; }
        public void FullAmmo() { for (int i = 0; i < Arms.N; i++) if (Own[i] && Def.Guns[i].Max > 0) Res[i] = Rule == 7 ? 15 : Def.Guns[i].Max; } public void FullMags() { for (int i = 0; i < Arms.N; i++) if (Own[i]) Mag[i] = MagMax(i); }
        public void Launch(V3 v) { V = v; F[Fx.Fly] = 0.6; OnGround = false; Air = 0; } public void Rush(double d) { V3 f = V3.Dir(Yaw, 0), n; double t = Math.Min(d, W.Ray(P + new V3(0, 0, 0.9), f, d, out n)); _dashV = f * (d / 0.26); DashT = 0.26 * t / d; Cue("dash", P, 0, 0, f); }
        public void Blink(double d) { V3 f = V3.Dir(Yaw, 0), n; double t = W.Ray(P + new V3(0, 0, 1.3), f, d + 0.6, out n) - 0.6; if (t < 0.5) return; for (; t > 0.5; t -= 0.5) { V3 q = P + f * t; double g = W.At(q.X, q.Y); if (g > World.Void && g < 2.7 && g <= P.Z + 1.4) { Cue("warp", P); P = new V3(q.X, q.Y, Math.Max(g, P.Z)); V = V * 0.3; Cue("warp", P); return; } } }
        public void Anchor() { if (!AnchorOn) { AnchorOn = true; AnchorP = P; SkN[_slot]++; Cue("warp", P); return; } AnchorOn = false; Cue("warp", P); MoveHero(_cur, Near2(AnchorP)); Cue("warp", P); }
        public void Rewind() { int n = Math.Min(_pastN, 30); if (n == 0) return; int i = ((_pastN - n) % 40) * 4; V3 q = Near2(new V3(_past[i], _past[i + 1], _past[i + 2])); double h = _past[i + 3]; Cue("warp", P); MoveHero(_cur, q); if (h > Hp) Hp = Math.Min(HpMax, Math.Min(h, Hp + 80)); Cue("warp", P); }
        public void Hook(double d) { V3 n, f = View; double t = W.Ray(Eye, f, d, out n); if (t >= d) { SkN[_slot]++; Cue("empty"); return; } HookP = Eye + f * (t - 0.5); F[Fx.Hook] = 1.1; Cue("trace", HookP, 0, 4, f); }
        public void Slam(double dmg, double r) { Launch(new V3(V.X, V.Y, 10.5)); F[Fx.Slam] = 4; F[Fx.SlamD] = dmg; F[Fx.SlamR] = r; }
        public V3 Aim(double max) { V3 d = View, n; double t = W.Ray(Eye, d, max, out n); bool h, s; double tu; var u = Cast(Eye, d, t, null, out tu, out h, out s); if (u != null) return Near2(u.P); V3 p = Eye + d * Math.Max(0, t - 0.3); double g = W.Ground(p.X, p.Y, 0.2, p.Z + 0.6); return g > World.Void ? new V3(p.X, p.Y, g) : Near2(p); }

        // ── 공격 ──
        double SkDmg(double d) => d * DmgK(false); public void SkillHit(Unit u, double d, V3 dir) { if (d <= 0) return; Cue("hit", u.Mid, d, (int)u.Kind, dir); Damage(u, SkDmg(d), false, dir); }
        public int Nova(double r, double dmg, double slow = 0, double stun = 0, double jam = 0, double noSkill = 0, double push = 0, double up = 0, double heal = 0, double weak = 0, double reveal = 0, V3? at = null)
        {
            V3 c = at ?? P; Cue("nova", c, r); int n = 0; foreach (var u in Around(c, r)) { if (!W.Sees(c + new V3(0, 0, 1.2), u.Mid) && (u.P - c).Len > 3) continue; n++; V3 d = new V3(u.P.X - c.X, u.P.Y - c.Y, 0).Norm; if (slow > 0) Slow(u, slow); Stun(u, stun); Jam(u, jam); Reveal(u, reveal); if (push > 0 || up > 0) Push(u, d * push + new V3(0, 0, Math.Max(up, push * 0.25))); if (u.HeroIx >= 0) { var f = FxOf(u.HeroIx); if (noSkill > 0) { f[Fx.NoSk] = noSkill; f[Fx.Inv] = 0; } if (weak > 0) f[Fx.Weak] = weak; } else if (weak > 0) u.WeakT = weak; SkillHit(u, dmg, d); if (heal > 0) Heal(heal); }
            return n;
        }
        /// <summary>앞쪽 부채꼴. max = 맞힐 수 (0 = 모두)</summary>
        public int Cone(double r, double dot, double dmg, double up, int max = 0) { Cue("swing", P); V3 f = V3.Dir(Yaw, 0); int n = 0; foreach (var u in Around(P, r).OrderBy(x => (x.P - P).Len)) { V3 d = new V3(u.P.X - P.X, u.P.Y - P.Y, 0).Norm; if (d.Dot(f) < dot || !W.Sees(Eye, u.Mid)) continue; if (up > 0) Push(u, new V3(d.X * 3, d.Y * 3, up)); SkillHit(u, dmg, d); if (++n == max) break; } return n; }
        /// <summary>지나온 길 위의 적을 벰</summary>
        public void Cut(V3 a, double len, double w, double dmg) { V3 f = V3.Dir(Yaw, 0); foreach (var u in Around(a + f * (len / 2), len / 2 + 2)) { V3 q = u.P - a; double t = Mth.Clamp(q.Dot(f), 0, len); if ((q - f * t).Flat < w && Math.Abs(q.Z) < 2 && W.Sees(a + new V3(0, 0, 1.2), u.Mid)) SkillHit(u, dmg, f); } }
        public void Ray(double len, double dmg, int pierce, uint col, Action<Unit> on = null)
        {
            V3 o = Eye, d = View, n; double wall = W.Ray(o, d, len, out n), end = wall; var done = new HashSet<int>(); while (pierce-- > 0) { double t; bool h, s; var u = Cast(o, d, wall, done, out t, out h, out s, 0.25); if (u == null) break; done.Add(u.Id); SkillHit(u, h ? dmg * 1.4 : dmg, d); if (u.Hp > 0) on?.Invoke(u); if (pierce == 0) end = t; } Cue("ray", o + V3.Cross(d, new V3(0, 0, 1)).Norm * 0.2 + new V3(0, 0, -0.2), end, (int)col, d);
        }
        public void Pellets(int n, double len, double dmg) { V3 o = Eye, n0; for (int i = 0; i < n; i++) { V3 d = Jit(View, 6); double wall = W.Ray(o, d, len, out n0), t; bool h, s; var u = Cast(o, d, wall, null, out t, out h, out s); Cue("trace", o + d * (u != null ? t : wall), i, 2, d); if (u != null) SkillHit(u, dmg, d); } Cue("shot", o, 0, 2, View); }
        public void Chain(double r, double dmg, int jumps) { V3 a = Eye + new V3(0, 0, -0.3); var hit = new HashSet<int>(); for (int k = 0; k < jumps; k++) { Unit b = null; double bd = k == 0 ? r : 9; foreach (var u in Enemies()) { double d = (u.Mid - a).Len; if (d < bd && !hit.Contains(u.Id) && W.Sees(a, u.Mid)) { bd = d; b = u; } } if (b == null) { if (k == 0) SkN[_slot]++; return; } hit.Add(b.Id); Cue("arc", b.Mid, 0, 0, a); a = b.Mid; SkillHit(b, dmg, default(V3)); } }
        Unit Closest(double r, bool see = true) { Unit b = null; double bd = r; foreach (var u in Enemies()) { double d = (u.P - P).Len; if (d < bd && u.Kind != Foe.Target && (!see || W.Sees(Eye, u.Mid))) { bd = d; b = u; } } return b; }
        public void SwapPlace(double r) { var u = Closest(r); if (u == null || u.Boss || u.Kind == Foe.Echo || u.Kind == Foe.Drone) { SkN[_slot]++; Cue("empty"); return; } V3 a = P, b = u.P; Cue("warp", a); Cue("warp", b); MoveHero(_cur, b); if (u.HeroIx >= 0) MoveHero(u.HeroIx, a); else u.P = a; }
        public void Behind(double r) { var u = Closest(r); if (u == null) { SkN[_slot]++; Cue("empty"); return; } V3 q = Near2(u.P - new V3(Math.Sin(u.Yaw), Math.Cos(u.Yaw), 0) * 1.6); Cue("warp", P); MoveHero(_cur, q); TurnTo = Math.Atan2(u.P.X - q.X, u.P.Y - q.Y); Turns++; Speed(0.4, 2); Cue("warp", P); } public double TurnTo; public int Turns;
        public void Mark(double r, double t) { var u = Closest(r); if (u == null) { SkN[_slot]++; Cue("empty"); return; } if (u.HeroIx >= 0) FxOf(u.HeroIx)[Fx.Mark] = t; else u.MarkT = t; Reveal(u, t); Cue("nova", u.P, 1.5); }
        public void Allies(double r, Action f) { int me = _cur; V3 c = P; Cue("nova", c, r); for (int i = 0; i < Heroes.Count; i++) { if (i != me && Foe2(me, i) || DeadAt(i) || (At(i) - c).Len > r) continue; Use(i); f(); } Use(me); }
        public void Rocket(double speed, double dmg, double r, bool home, double drop, double turn = 0) { V3 d = V3.Dir(Yaw + turn, Pitch + (home ? 0.25 : 0)); Shots.Add(new Shot { P = Eye + d * 0.6 + new V3(0, 0, -0.2), Old = Eye, V = d * speed, Dmg = dmg, Boom = r, Home = home, Drop = drop, Who = _cur, Life = 5, Size = 0.16, Color = 0xFFB060 }); Cue("throw", P); }
        public Zone Zone(ZK k, V3 p, double r, double t, double dmg, double delay = 0, double every = 1) { var z = new Zone { Id = ++_zid, Kind = (int)k, Who = _cur, P = p, R = r, T = t, Dmg = dmg, Delay = delay, Every = every, D = V3.Dir(Yaw, 0) }; Zones.Add(z); if (Zones.Count > 80) DropZone(0); return z; }
        public void AddPet(int kind, double t, int ammo) { V3 f = V3.Dir(Yaw, 0), p = Near2(P + f * (kind == 0 ? 2.4 : 1.6) + new V3(f.Y, -f.X, 0) * 1.8 * (Pets.Count(x => x.Who == _cur) % 2 == 0 ? 1 : -1)); if (kind == 0) { var old = Pets.Where(x => x.Who == _cur && x.Kind == 0).ToList(); if (old.Count >= 2) Pets.Remove(old[0]); } Pets.Add(new Pet { Kind = kind, Who = _cur, P = p, T = t, Ammo = ammo, Yaw = Yaw }); Cue("warp", p); }
        public void Wall(double h, double t)
        {
            V3 f = Math.Abs(Math.Sin(Yaw)) > Math.Abs(Math.Cos(Yaw)) ? new V3(Math.Sign(Math.Sin(Yaw)), 0, 0) : new V3(0, Math.Sign(Math.Cos(Yaw)), 0), s = new V3(f.Y, -f.X, 0), c = P + f * 3; var cells = new List<int>(); for (int k = -1; k <= 1; k++) { V3 q = c + s * (k * 2); int i = World.Ix(q.X), j = World.Ix(q.Y); if (!World.In(i, j) || W.To[i, j] <= World.Void || W.To[i, j] > 1.2 || W.Warn[i, j] > 0 || Over.ContainsKey(i * 100 + j)) continue; V3 m = new V3(World.Pos(i), World.Pos(j), 0); bool busy = false; for (int a = 0; a < Heroes.Count; a++) if (!DeadAt(a) && Math.Max(Math.Abs(At(a).X - m.X), Math.Abs(At(a).Y - m.Y)) < 1.4) busy = true; foreach (var u in Foes) if (Math.Max(Math.Abs(u.P.X - m.X), Math.Abs(u.P.Y - m.Y)) < 1.4) busy = true; if (busy) continue; cells.Add(i * 100 + j); }
            if (cells.Count == 0) { SkN[_slot]++; Cue("empty"); return; } var z = Zone(ZK.Wall, c, 1, t, 0); z.Cells = cells.ToArray(); foreach (int k in cells) { double o = W.To[k / 100, k % 100]; Over[k] = new[] { o, o + h }; W.Raise(k / 100, k % 100, o + h); } Cue("fall", c);
        }
        /// <summary>스킬로 잠깐 바뀐 칸: 번호 → { 원래 높이, 지금 높이 }</summary>
        public readonly Dictionary<int, double[]> Over = new Dictionary<int, double[]>(); void DropZone(int i) { var z = Zones[i]; Zones.RemoveAt(i); if (z.Cells != null) foreach (int k in z.Cells) { double[] o; if (!Over.TryGetValue(k, out o)) continue; W.Raise(k / 100, k % 100, o[0]); Over.Remove(k); } }

        // ── 스킬 쓰기 · 충전 ──
        int _slot; public void SetSkill(int s, int id) { Sk[s] = id; var k = Skills.Get(id); SkN[s] = k == null ? 0 : k.Max; SkT[s] = 0; SkK[s] = 0; AnchorOn = false; }
        public void Learn(int id) { if (Sk[0] == id || Sk[1] == id) { int s = Sk[0] == id ? 0 : 1; SkN[s] = Math.Min(SkN[s] + 1, Skills.Get(id).Max + 1); return; } int e = Sk[0] == 0 ? 0 : Sk[1] == 0 ? 1 : _learn++ % 2 == 0 ? 1 : 0; SetSkill(e, id); } int _learn;
        void UseSkill(int s) { var k = Skills.Get(Sk[s]); if (k == null || Remote) return; if (SkN[s] <= 0 || F[Fx.Stun] > 0 || F[Fx.NoSk] > 0) { Cue("empty"); return; } _slot = s; SkN[s]--; bool act = _acting; _acting = false; Cue("skill", P, 0, k.Id); k.Act(this); _acting = act; Me.Skills++; }
        void Charge2() { double sp = St.Goal == Goal.Range ? 10 : 1; for (int s = 0; s < 2; s++) { var k = Skills.Get(Sk[s]); if (k == null || SkN[s] >= k.Max) { SkT[s] = 0; continue; } if ((SkT[s] += Dt * sp) >= k.Cd) { SkT[s] = 0; SkN[s]++; Cue("dashready"); } } }

        // ── 매 걸음: 상태 ──
        void FxTimers() { for (int i = 0; i < Fx.N; i++) if (!Fx.Hold.Contains(i) && F[i] > 0) F[i] = Math.Max(0, F[i] - Dt); if (F[Fx.AbsT] <= 0) F[Fx.Abs] = 0; }
        void FxWork()
        {
            Charge2(); if ((_pastT -= Dt) <= 0) { _pastT = 0.1; int i = _pastN++ % 40 * 4; _past[i] = P.X; _past[i + 1] = P.Y; _past[i + 2] = P.Z; _past[i + 3] = Hp; }
            double rg = A("reg") * 2.5 + (F[Fx.Reg] > 0 ? 8 : 0); if (rg > 0 && Hp < HpMax) Hp = Math.Min(HpMax, Hp + rg * Dt); if (A("pact") > 0 && Hp > 20) Hp = Math.Max(20, Hp - 5 * Dt); if (F[Fx.Poison] > 0 && Hp > 6) { Hp -= 6 * Dt; HurtT = Math.Min(HurtT, 0.5); } if (F[Fx.Burn] > 0 && Hp > 6) { Hp -= 9 * Dt; HurtT = Math.Min(HurtT, 0.5); }
            if (F[Fx.Blades] > 0 || F[Fx.Saw] > 0 || F[Fx.Bees] > 0) if ((F[Fx.T1] -= Dt) <= 0) { F[Fx.T1] = 0.5; if (F[Fx.Blades] > 0) foreach (var u in Around(P, 7).Where(x => W.Sees(Eye, x.Mid)).OrderBy(x => (x.P - P).Len).Take(3)) { Cue("arc", u.Mid, 1, 0, Eye); SkillHit(u, 12, default(V3)); } if (F[Fx.Saw] > 0) foreach (var u in Around(P, 2.8)) SkillHit(u, 15, default(V3)); if (F[Fx.Bees] > 0) { var u = Closest(8); if (u != null) { Cue("arc", u.Mid, 1, 0, Eye); SkillHit(u, 6, default(V3)); } } }
            if (F[Fx.Barrage] > 0 && (F[Fx.T2] -= Dt) <= 0) { F[Fx.T2] = 0.35; Rocket(28, 25, 2.2, false, 0); } if (F[Fx.Charge] > 0) foreach (var u in Around(P, 1.6)) if (u.HitT <= 0) { u.HitT = 1; Stun(u, 2); Push(u, V3.Dir(Yaw, 0) * 8 + new V3(0, 0, 3)); SkillHit(u, 25, V3.Dir(Yaw, 0)); }
            if (F[Fx.Slam] > 0 && OnGround && F[Fx.Fly] <= 0) { F[Fx.Slam] = 0; Cue("boom", P, F[Fx.SlamR]); Nova(F[Fx.SlamR], F[Fx.SlamD], up: 7); }
        }

        // ── 장판 ──
        void ZoneTick()
        {
            for (int i = Zones.Count - 1; i >= 0; i--)
            {
                if (i >= Zones.Count) continue; var z = Zones[i]; if (Heroes[z.Who].Gone) { DropZone(i); continue; } if (z.Delay > 0) { z.Delay -= Dt; if (z.Delay > 0) continue; if (z.K == ZK.Bomb || z.K == ZK.Bolt) { Use(z.Who); if (z.K == ZK.Bolt) Cue("bolt", z.P, z.R); Blast(z.P, z.R, z.Dmg, z.K == ZK.Bolt ? 0 : 5); DropZone(i); continue; } } if (z.K == ZK.Bomb || z.K == ZK.Bolt) { z.Delay = 0.01; continue; }
                Use(z.Who); z.T -= Dt; z.Acc += Dt; bool tick = z.Acc >= z.Every; if (tick) z.Acc -= z.Every; switch (z.K)
                {
                    case ZK.Laser: case ZK.Fire: case ZK.Gas: case ZK.Rain: if (tick) foreach (var u in Around(z.P, z.R)) SkillHit(u, z.Dmg, default(V3)); break;
                    case ZK.Ice: foreach (var u in Around(z.P, z.R)) { Slow(u, 0.4, 0.65); if (tick) SkillHit(u, z.Dmg * z.Every, default(V3)); } break; case ZK.Stasis: if (tick) foreach (var u in Around(z.P, z.R)) { Slow(u, 0.4, 0.92); Jam(u, 0.4); } break;
                    case ZK.Pull: foreach (var u in Around(z.P, z.R)) { V3 d = z.P - u.P; if (d.Flat > 0.8) Push(u, new V3(d.X, d.Y, 0).Norm * (34 * Dt)); } if (z.T <= 0) Blast(z.P, 4, z.Dmg, 6); break;
                    case ZK.Wind: { V3 q = z.P + z.D * (5 * Dt); double g = W.At(q.X, q.Y); if (g > World.Void && g < z.P.Z + 1.3) z.P = new V3(q.X, q.Y, g); if (tick) foreach (var u in Around(z.P, z.R)) { Push(u, new V3(0, 0, 4)); SkillHit(u, z.Dmg, default(V3)); } break; }
                    case ZK.Mine: case ZK.Trap: { var u = Around(z.P, 1.5).FirstOrDefault(x => x.Kind != Foe.Drone && x.Kind != Foe.Target); if (u == null) break; if (z.K == ZK.Mine) Blast(z.P, z.R, z.Dmg, 6); else { Slow(u, 3, 0.95); SkillHit(u, z.Dmg, default(V3)); Cue("block", z.P); } z.T = 0; break; }
                    case ZK.Heal: case ZK.Flag: if (tick) { int me = _cur; for (int k = 0; k < Heroes.Count; k++) if ((k == me || !Foe2(me, k)) && !DeadAt(k) && (At(k) - z.P).Len < z.R) { Use(k); if (Hp < HpMax) Cue("pick", P, 0, 1); Heal(z.Dmg); if (z.K == ZK.Flag) Resist(0.2, 1.2); } Use(me); } break;
                    case ZK.Scan: if (tick) foreach (var u in Around(z.P, z.R)) Reveal(u, 1.2); break;
                }
                if (z.T <= 0) { i = Zones.IndexOf(z); if (i >= 0) DropZone(i); else i = Zones.Count; }
            }
            Use(Local);
        }
        /// <summary>지금 사람이 일으킨 폭발. 다른 팀에게만 피해</summary>
        void Blast(V3 p, double r, double dmg, double push, bool quiet = false) { if (dmg > 0 && push > 0 && !quiet) Cue("boom", p, r); foreach (var u in Around(p + new V3(0, 0, 0.5), r)) { double d = Math.Max(0, (u.Mid - p).Len - 0.8); if (d > 1.5 && !W.Sees(p + new V3(0, 0, 0.5), u.Mid)) continue; V3 k = new V3(u.P.X - p.X, u.P.Y - p.Y, 0).Norm; if (u.Kind == Foe.Shield) u.Open = 1.4; if (push > 0) Push(u, k * push + new V3(0, 0, push * 0.4)); SkillHit(u, dmg * (1 - 0.5 * Math.Min(1, d / r)), k); } }

        // ── 소환물 ──
        void PetTick()
        {
            for (int i = Pets.Count - 1; i >= 0; i--)
            {
                var p = Pets[i]; p.T -= Dt; p.Cd -= Dt; p.Kick = Math.Max(0, p.Kick - Dt * 8); if (p.T <= 0 || Heroes[p.Who].Gone || p.Kind == 0 && p.Ammo <= 0) { Cue("spark", p.P + new V3(0, 0, 0.8), 0, 0, new V3(0, 0, 1)); Pets.RemoveAt(i); continue; } Use(p.Who); V3 eye = p.P + new V3(0, 0, p.Kind == 0 ? 0.95 : 1.3); Unit b = null; double bd = p.Kind == 1 ? 40 : 24; foreach (var u in Enemies()) { double d = (u.Mid - eye).Len; if (d < bd && u.Kind != Foe.Target && (p.Kind == 1 || W.Sees(eye, u.Mid) && !Smoked(eye, u.Mid) && (u.HeroIx < 0 || !Hidden(u.HeroIx, p.P)))) { bd = d; b = u; } }
                double g = W.Ground(p.P.X, p.P.Y, 0.25, p.P.Z + 1.2); if (g <= World.Void) { p.P = Near2(p.P); g = p.P.Z; } p.P.Z = p.P.Z > g + 0.05 ? Math.Max(g, p.P.Z - 9 * Dt) : g; if (b != null) p.Yaw = Mth.Turn(p.Yaw, Math.Atan2(b.P.X - p.P.X, b.P.Y - p.P.Y), 9 * Dt); V3 want = default(V3); if (p.Kind == 1 && b != null) want = bd > 1.5 ? new V3(b.P.X - p.P.X, b.P.Y - p.P.Y, 0).Norm * 8.5 : default(V3); else if (p.Kind > 0) { V3 q = P - p.P; if (q.Len > 16) { p.P = Near2(P); Cue("warp", p.P); } else if (q.Flat > 3) want = new V3(q.X, q.Y, 0).Norm * 6.6; if (b == null && want.Len > 0.1) p.Yaw = Mth.Turn(p.Yaw, Math.Atan2(want.X, want.Y), 9 * Dt); }
                p.V = want; if (want.Len > 0) { double x = p.P.X + want.X * Dt, y = p.P.Y + want.Y * Dt; W.Push(ref x, ref y, 0.3, p.P.Z, 1.15); if (W.At(x, y) > World.Void) { p.P.X = x; p.P.Y = y; } }
                if (b == null || p.Cd > 0) continue; V3 dir = (b.Mid - eye).Norm; if (p.Kind == 1) { if (bd < 2.2) { p.Cd = 1; SkillHit(b, 15, dir); Reveal(b, 1.5); } } else { p.Cd = p.Kind == 0 ? 0.2 : 0.25; p.Ammo--; p.Kick = 1; Cue("petshot", eye + dir * 0.5, (b.Mid - eye).Len, p.Kind, dir); if (_r.Hit(0.72)) SkillHit(b, 6, dir); }
            }
            Use(Local);
        }

        // ── 증강 ──
        /// <summary>모든 피해에 곱하는 값</summary>
        public double DmgK(bool gun) { double k = 1 + A("dmg") / 100 + F[Fx.Luck]; double hp = Hp / HpMax; if (A("rage") > 0 && hp <= 0.5) k += 0.35; if (A("frenzy") > 0) k += hp <= 0.2 ? 1 : hp <= 0.5 ? 0.5 : 0; if (gun && A("focus") > 0) k += AimK > 0.8 ? 0.4 : -0.1; if (F[Fx.Weak] > 0) k *= 0.6; return Math.Max(0.1, k); }
        public void Recalc() { Ax.Clear(); foreach (var kv in Augs) { var a = NowPlay.Augs.Get(kv.Key); if (a == null) continue; foreach (var s in a.Spec) Ax[s.Key] = (Ax.TryGetValue(s.Key, out double o) ? o : 0) + s.Value * kv.Value; } double m = Math.Max(20, 100 + HpPlus + A("hp") * 5); if (m > HpMax) Hp += m - HpMax; HpMax = m; Hp = Math.Min(Hp, HpMax); }
        public double HpPlus; public int VestN;
        /// <summary>증강 하나를 받음</summary>
        public void Gain(Aug a, int depth = 0)
        {
            int meta = (int)a.Get("meta"); if (meta == 1) { if (_r.Hit(0.5)) { var x = Roll(1); if (x != null) { Gain(x, depth + 1); return; } } HpPlus += 20; Recalc(); return; } if (meta == 4) { var old = Augs.Keys.Select(NowPlay.Augs.Get).Where(x => x != null).ToList(); Augs.Clear(); foreach (var o in old) { var x = Roll(o.Tier); if (x != null) Augs[x.Key] = 1; } Recalc(); return; } Augs[a.Key] = 1; Recalc(); if (meta == 2) for (int i = 0; i < 2; i++) { var x = Roll(0); if (x != null) Gain(x, depth + 1); } if (meta == 3) { Offer = Deal(2); return; }
            foreach (var s in a.Spec) if (s.Key == "sk") Learn((int)s.Value); else if (s.Key == "bld") { int o = Blade; do Blade = 1 + _r.Int(Arms.Blades.Length - 1); while (Blade == o); Cue("aug"); } else if (s.Key == "lmg") GiveCat(4); else if (s.Key == "spc") GiveCat(6); else if (s.Key == "pst") { int g = GiveCat(0); if (g >= 0) Att[g] = Arms.Clean(g, Arms.With(Att[g], Arms.PerkS, 1 + _r.Int(Arms.Opts[Arms.PerkS].Length - 1))); } else if (s.Key == "perk") { int g = NextGun >= 0 ? NextGun : Cur; var l = Arms.Allowed(g, Arms.PerkS); if (l.Length < 2) { g = Enumerable.Range(0, Arms.N).First(i => Own[i] && Arms.Allowed(i, Arms.PerkS).Length > 1 || i == Arms.N - 1); l = Arms.Allowed(g, Arms.PerkS); } if (l.Length > 1) { Att[g] = Arms.With(Att[g], Arms.PerkS, l[1 + _r.Int(l.Length - 1)]); Mag[g] = Math.Min(Mag[g], MagMax(g)); } } else if (s.Key == "dsh") { DashMax++; DashN++; } else if (s.Key == "gun") for (int i = 0; i < s.Value; i++) GiveGun(); if (a.Get("mag") > 0) FullMags(); Fresh(a);
        }
        int GiveCat(int c) { var l = Arms.InCat(c).Where(i => !Own[i]).ToArray(); if (l.Length == 0) { FullAmmo(); return -1; } int g = l[_r.Int(l.Length)]; Grant(g, true); NextGun = g; OutM = false; SwapT = 0.36; Cue("newgun", P, 0, g); return g; }
        void GiveGun() { var l = Enumerable.Range(1, Arms.N - 1).Where(i => !Own[i] && Def.Guns[i].Cat > 0).ToList(); if (l.Count > 0) { int g = l[_r.Int(l.Count)]; Grant(g, true); NextGun = g; SwapT = 0.36; Cue("newgun", P, 0, g); } FullAmmo(); FullMags(); }
        /// <summary>부활하거나 웨이브가 시작될 때 주는 것. a 가 있으면 그 증강 것만</summary>
        void Fresh(Aug a = null)
        {
            Func<string, double> g = k => a == null ? A(k) : a.Get(k); if (a == null) { F[Fx.Band] = F[Fx.Totem] = 0; F[Fx.Luck] = A("gamble") > 0 ? (_r.Hit(0.5) ? 0.5 : -0.2) : 0; } else if (g("gamble") > 0) F[Fx.Luck] = _r.Hit(0.5) ? 0.5 : -0.2; if (g("abs") > 0) { F[Fx.Abs] = Math.Max(F[Fx.Abs], A("abs") * 10); F[Fx.AbsT] = 1e6; } if (g("nade") > 0) Nades = Math.Min(9, Nades + (int)g("nade")); if (g("med") > 0) Heal(40); if (g("tspd") > 0) Speed(0.4, g("tspd")); if (g("tres") > 0) Resist(0.2, g("tres")); if (g("tinv") > 0) Buff(Fx.Cloak, g("tinv")); if (a == null && g("skup") > 0) for (int s = 0; s < 2; s++) { var k = Skills.Get(Sk[s]); if (k != null) SkN[s] = Math.Min(k.Max, SkN[s] + (int)g("skup")); }
        }
        Aug Roll(int tier) { var l = NowPlay.Augs.All.Where(a => a.Tier == tier && !Augs.ContainsKey(a.Key)).ToList(); return l.Count == 0 ? null : l[_r.Int(l.Count)]; }
        /// <summary>같은 등급 셋 (tier -1 = 무작위 등급)</summary>
        Aug[] Deal(int tier = -1) { if (tier < 0) { double up = Versus ? 0.1 : Math.Min(0.35, 0.02 * Math.Max(0, WaveN)), q = _r.D(); tier = q < 0.03 + up * 0.3 ? 3 : q < 0.15 + up ? 2 : q < 0.50 + up ? 1 : A("clover") > 0 ? 1 : 0; } var o = new List<Aug>(); for (int k = 0; k < 30 && o.Count < 3; k++) { var x = Roll(tier); if (x == null) { if (tier < 3) tier++; else break; continue; } if (!o.Contains(x)) o.Add(x); } F[Fx.Coup] = A("coupon") > 0 ? 1 : 0; return o.Count == 0 ? null : o.ToArray(); }

        // ── 총알이 맞았을 때 · 처치했을 때 ──
        void OnHit(Unit u, double dm, V3 dir, bool knife = false)
        {
            if (!knife) { var g = G; if (g.Tracer) Reveal(u, 3); if (g.Fire == FireMode.Flame) Burn(u, 2); switch (g.Perk) { case Arms.PLeech: Heal(dm * 0.15); break; case Arms.PFire: Burn(u, 3); break; case Arms.PVenom: Poison(u, 3); break; case Arms.PKnock: Push(u, new V3(dir.X, dir.Y, 0).Norm * 4); break; case Arms.PShock: if (_r.Hit(0.15)) Stun(u, 0.5); break; case Arms.PFrost: Slow(u, 2, 0.4); if (++u.FrostN % 4 == 0) Stun(u, 1.2); break; case Arms.PGale: if (_r.Hit(0.35)) { Cue("nova", u.P, 3); foreach (var o in Around(u.P, 4)) Push(o, new V3(o.P.X - P.X, o.P.Y - P.Y, 0).Norm * 8 + new V3(0, 0, 2)); } break; case Arms.PChain: foreach (var o in Around(u.P, 5).Where(x => x != u).Take(3)) { Cue("arc", o.Mid, 0, 0, u.Mid); Damage(o, dm * 0.6, false, default(V3)); } break; case Arms.PBlast: { V3 p = u.Mid; Cue("boom", p, 1.4); foreach (var o in Around(p, 2.5).Where(x => x != u)) Damage(o, dm * 0.25, false, default(V3)); break; } } }
            if (A("vmp") > 0 && F[Fx.VmpCd] <= 0) { F[Fx.VmpCd] = A("vmp") >= 3 ? 1 : 3; Heal(20); } if (u.Hp <= 0) return; if (A("trc") > 0) Reveal(u, 3); if (A("shk") > 0 && F[Fx.ShkCd] <= 0) { F[Fx.ShkCd] = 3; Slow(u, 1, 0.75); } if (A("stn") > 0 && _r.Hit(A("stn") / 100)) Stun(u, 0.6); if (A("gst") > 0 && _r.Hit(A("gst") / 100)) Push(u, new V3(dir.X, dir.Y, 0).Norm * 9 + new V3(0, 0, 2));
            if (A("spl") > 0) foreach (var o in Around(u.P, 4).Where(x => x != u).Take(2)) { Cue("arc", o.Mid, 0, 0, u.Mid); Damage(o, dm * 0.4, false, default(V3)); } if (A("bom") > 0 && _r.Hit(A("bom") / 100)) { V3 p = u.Mid; Cue("boom", p, 1.6); foreach (var o in Around(p, 2)) Damage(o, 15, false, default(V3)); }
        }
        void OnKill()
        {
            if (A("kh") > 0) Heal(20); if (A("ks") > 0) Speed(0.4, A("ks")); if (A("ka") > 0) Mag[Cur] = MagMax(Cur); if (G.Perk == Arms.PScav && !Fists && Res[Cur] >= 0) Res[Cur] = Math.Min(Def.Guns[Cur].Max, Res[Cur] + (int)Math.Ceiling(MagMax(Cur) * 0.3)); if (A("kinv") > 0) Buff(Fx.Cloak, A("kinv")); if (A("kf") > 0) Nades = Math.Min(9, Nades + 1); if (A("kab") > 0) Shield(Math.Max(20, F[Fx.Abs]), 10); if (F[Fx.Gold] > 0) { Heal(40); FullAmmo(); FullMags(); } for (int s = 0; s < 2; s++) { var k = Skills.Get(Sk[s]); if (k == null || SkN[s] >= k.Max) continue; if (++SkK[s] >= k.Kills) { SkK[s] = 0; SkN[s]++; } } if (St.Goal == Goal.Defense) Money += 50 + 5 * (WaveN + 1);
        }
    }
}

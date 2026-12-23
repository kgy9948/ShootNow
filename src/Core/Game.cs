// 규칙: 플레이어 · 총 · 봇 · 웨이브 · 진행. 1초에 120번 같은 간격으로 진행하며 화면과 무관하다 (같은 입력 → 같은 결과).
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    internal struct Ev { public string Name; public V3 P, D; public double Val; public int I, Who; public bool Mine; }
    internal enum St { Spawn, Move, Wind, Act, Stun }
    internal sealed class Unit
    {
        public V3 Net; public double NetYaw, SlowT, JamT, MarkT, PoisonT, BurnT, WeakT, HitT, Speed, Home, Size = 1; public int HeroIx = -1, FrostN; public bool Boss; public int Id; public Foe Kind; public FoeDef Def; public V3 P, V, Aim; public double Yaw, Hp, Max, T, Cd, Hurt, Walk, SeeT, Side = 1, SideT, Open, Boost; public St S = St.Spawn; public int Burst, Gun, Phase; public bool See, Ground, Safe; public double DashCd, NadeCd, Kick;
        public V3 Eye => new V3(P.X, P.Y, P.Z + (Kind == Foe.Drone ? 0.35 : 1.5)); public V3 Mid => new V3(P.X, P.Y, P.Z + (Kind == Foe.Drone ? 0.35 : 1.0)); public V3 Muzzle => P + new V3(Math.Sin(Yaw) * 0.55 + Math.Cos(Yaw) * 0.26, Math.Cos(Yaw) * 0.55 - Math.Sin(Yaw) * 0.26, Kind == Foe.Drone ? 0.3 : 1.28);
    }
    internal sealed class Shot { public int Who = -1; public double Boom, Drop; public bool Home, Quiet, Gun; public V3 P, V, Old; public double Dmg, Life = 4; public uint Color; public double Size = 0.09; public bool Dead; }
    internal sealed class Bomb { public int Who; public V3 P, V; public double T; public bool Mine; public double Spin; }
    internal sealed class Drop { public V3 P; public int Kind; public double T, Vz; }          // 0 탄약 1 체력 2 수류탄
    internal sealed class Node { public V3 P; public double Got; public bool Done, On, Fight; public char Name; }
    internal sealed class Say { public string Ko, En; public double T, Max; public int Who; public string Get(bool en) => en ? En : Ko; }
    /// <summary>지금까지의 버릇 (미라주가 따라 함)</summary>
    internal sealed class Habit { public double[] Gun = new double[Arms.N]; public double Dash, Jump, Nade, Secs, Shots, Hits, Skills; }

    internal sealed partial class Game
    {
        public const double Dt = 1 / 120.0, Radius = 0.36, EyeH = 1.62; public readonly World W = new World(); public readonly Stage St; public readonly int Diff; readonly Rng _r; public readonly List<Ev> Cues = new List<Ev>();
        // 플레이어
        public V3 P, V, Safe; public double Yaw, Pitch, Hp = 100, HpMax = 100, HurtT = 99, KickP, KickY, AimK, Spread, StepUp, Bob, DashT, DashCd, MeleeT, NadeT, SwapT, FireT, ReloadT, ReloadMax, RushT, Air, Hover; public int DashN = 1, DashMax = 1, Jumps; public bool OnGround, Reloading, Dead; V3 _dashV; double _buf, _jumpBuf, _coyote;
        public bool[] Own = new bool[Arms.N]; public int[] Mag = new int[Arms.N], Res = new int[Arms.N], Att = new int[Arms.N]; public int Blade, SwingN, ComboN, BurstN, MomN; public bool OutM, Heavy; public double MeleeMax = 0.32, SpinK, ComboH; public int Cur, Last, Nades = 2, NadeMax = 4, NextGun = -1; public bool Guard;
        // 상대
        public readonly List<Unit> Foes = new List<Unit>(); public readonly List<Shot> Shots = new List<Shot>(); public readonly List<Bomb> Bombs = new List<Bomb>(); public readonly List<Drop> Drops = new List<Drop>(); public readonly List<Node> Nodes = new List<Node>(); public Unit Echo; int _id; double _flowT;
        // 진행
        public double Time, PhaseT; public int WaveN = -1, Lesson, Score, Kills, Heads, Fired, Hit, Combo, BestCombo, Retries; public double ComboT, Taken, ZoneT, ZoneR = 99, Rest; double _spawnT, _ringT; public bool Won, Lost, Ending; public string Phase = "ready"; readonly Queue<Foe> _queue = new Queue<Foe>(); int _alive = 8; public Dictionary<string, int> Augs = new Dictionary<string, int>(); public Aug[] Offer; public readonly Queue<Say> Says = new Queue<Say>(); public Say Now; public Habit Me = new Habit(); public readonly Habit Past; public int ShotN; int _targets; public string Map = ""; double _moved; public int LessonGot, LessonNeed; public int[] UsedByGun = new int[Arms.N]; bool _warnedZone, _nodeSaid;
        public double Dmg => (Diff == 0 ? 0.5 : Diff == 1 ? 0.8 : 1.25) * (St.Goal == Goal.Defense ? 1 + 0.045 * Math.Max(0, WaveN) : St.Goal == Goal.Endless ? 1 + 0.05 * Math.Max(0, WaveN) : 1); int Tokens => (Diff == 0 ? 2 : Diff == 1 ? 3 : 4) + (St.Goal == Goal.Endless ? Math.Min(3, WaveN / 6) : 0);

        public Game(Stage st, int diff, ulong seed, Habit past = null, int startWave = 0, int heroes = 1, int bots = 0, int rule = 0, int goal = 0)
        {
            St = st; Diff = diff; _seed = seed; _r = new Rng(seed); Past = past ?? new Habit(); Hp = HpMax = 100; foreach (int g in st.Guns) Grant(g, true); Cur = Last = st.Guns[st.Guns.Length - 1]; if (st.Goal == Goal.Endless || st.Goal == Goal.Defense) { Grant(1, true); Cur = 1; } SwapT = 0.4; WaveN = startWave - 1; string m = st.Goal == Goal.Range ? "range" : st.Waves.Length == 0 ? "yard" : st.Waves[Math.Min(startWave, st.Waves.Length - 1)].Map; SetMap(m, true); Place(st.Goal == Goal.Lesson && startWave == 0 ? new V3(0, World.Pos(4), 0) : new V3(0, World.Pos(6), 0)); if (st.Goal == Goal.Boss && startWave == 2) Place(new V3(0, World.Pos(7), 0)); AddHeroes(heroes + bots); SetupMode(heroes, bots, rule, goal);
            if (st.Goal == Goal.Nodes) { AddNode('A', 6, 6); AddNode('B', 23, 6); AddNode('C', 15, 23); } PhaseT = 0; if (st.Goal == Goal.Lesson && startWave == 0) { Phase = "lesson"; WaveN = 0; SayL("들리나요? 관제사 하린입니다. 먼저 몸을 풀어 보세요.", "Do you read me? This is Harin at flight control. Walk around a little first."); }
        }
        readonly ulong _seed; void AddNode(char n, int i, int j) => Nodes.Add(new Node { Name = n, P = new V3(World.Pos(i) + (i == 15 ? -1 : 0), World.Pos(j), W.To[i, j]) });
        void Place(V3 p) { double z = W.ToAt(p.X, p.Y); if (z <= World.Void || z > 2.6) p = Near(p); P = new V3(p.X, p.Y, W.ToAt(p.X, p.Y)); Safe = P; V = default(V3); OnGround = true; Vector(); } void Vector() { Yaw = St.Goal == Goal.Lesson ? 0 : Math.Atan2(-P.X, -P.Y); }
        /// <summary>새 모양에서 설 수 있는 가장 가까운 칸</summary>
        V3 Near(V3 p) { double b = 1e18; V3 r = p; for (int i = 0; i < World.N; i++) for (int j = 0; j < World.N; j++) { double z = W.To[i, j]; if (z <= World.Void || z > 2.6 || W.Warn[i, j] > 0) continue; double x = World.Pos(i), y = World.Pos(j), d = (x - p.X) * (x - p.X) + (y - p.Y) * (y - p.Y); if (d < b) { b = d; r = new V3(x, y, z); } } return r; }
        void Cue(string n, V3 p = default(V3), double v = 0, int i = 0, V3 d = default(V3)) { if (_mute) return; if (Cues.Count < 600) Cues.Add(new Ev { Name = n, P = p, Val = v, I = i, D = d, Who = _cur, Mine = _acting }); }
        public void SayL(string ko, string en, int who = 0) => Says.Enqueue(new Say { Ko = ko, En = en, Max = 1.6 + Math.Max(ko.Length * 0.085, en.Length * 0.045), Who = who }); void SayL(L2 t) { if (!string.IsNullOrEmpty(t.Ko)) SayL(t.Ko, t.En); }
        void Grant(int g, bool full) { Own[g] = true; Mag[g] = MagMax(g); Res[g] = Def.Guns[g].Give; } public Gun GunOf(int g) => Arms.Eff(g, Att[g]);
        public int Lv(string a) { int n; return Augs.TryGetValue(a, out n) ? n : 0; } public int MagMax(int g) => Rule == 7 ? 1 : Math.Max(1, (int)Math.Round(GunOf(g).Mag * (1 + A("mag") / 100))); double FastK => (1 + A("rl") / 100) * (F[Fx.Rapid] > 0 ? 2 : 1); double ReloadK => (Rule == 7 ? 5 / G.Reload : 1) / FastK;
        public Gun G => GunOf(Cur); public Blade Bl => Arms.Blades[Blade]; public bool Fists => OutM || Rule == 6; public V3 Eye => new V3(P.X, P.Y, P.Z + EyeH - StepUp); public V3 View => V3.Dir(Yaw + KickY, Mth.Clamp(Pitch + KickP, -1.55, 1.55)); public double Speed01 => Mth.Clamp(new V3(V.X, V.Y, 0).Len / 6, 0, 1.6);

        // ── 한 걸음 ──
        public void Step(Cmd c) { _solo[0] = c; Step(_solo); }
        public void Step(Cmd[] cs)
        {
            Time += Dt; PhaseT += Dt; bool mv = W.Moving; W.Tick(Dt); if (mv && !W.Moving) { Cue("settled"); _flowT = 0; } SyncRivals(); Party(i => { if (Heroes[i].Brain != null) { _brain = Lost || Dead ? default(Cmd) : Heroes[i].Brain.Next(); } if (!Dead) { Player(Heroes[i].Brain != null ? _brain : i < cs.Length ? cs[i] : default(Cmd)); if (!Dead) FxWork(); } else { V.Z -= 20 * Dt; double g = W.Ground(P.X, P.Y, 0.3, P.Z + 0.5); P.Z = Math.Max(g > World.Void ? g : -30, P.Z + V.Z * Dt); } });
            if ((_flowT -= Dt) <= 0) { _flowT = 0.2; FlowAll(); } Direct(); for (int i = 0; i < Foes.Count; i++) { if (Multi) Use(Nearest(Foes[i].P)); Think(Foes[i]); } Use(Local); Split(); if (Zones.Count > 0) ZoneTick(); if (Pets.Count > 0) PetTick(); SyncRivals(); Projectiles(); for (int i = Foes.Count - 1; i >= 0; i--) if (Foes[i].Hp <= 0) Foes.RemoveAt(i);
            if (Combo > 0 && (ComboT -= Dt) <= 0) Combo = 0; if (Now == null && Says.Count > 0) { Now = Says.Dequeue(); Cue("say"); } if (Now != null && (Now.T += Dt) > Now.Max) Now = null;
        }

        Cmd _brain; double Grav => 20 * Math.Max(0.3, 1 + A("grav") / 100);
        void Player(Cmd c)
        {
            FxTimers(); if (F[Fx.Stun] > 0) { c.Mx = c.My = 0; c.Down = 0; c.Held = 0; } if (F[Fx.Charge] > 0) { c.Mx = 0; c.My = 1; }
            _acting = true; Me.Secs += Dt; Yaw = c.Yaw; Pitch = c.Pitch; bool aim = (c.Held & B.Aim) != 0 && !Fists && !Reloading && DashT <= 0 && SwapT <= 0; AimK = Mth.Clamp(AimK + (aim ? 1 : -1) * Dt / 0.14, 0, 1); HurtT += Dt; RushT -= Dt; if (HurtT > (Versus ? 6 : Diff == 2 ? 6 : 4.5) && Hp < HpMax && A("pact") <= 0) Hp = Math.Min(HpMax, Hp + (Diff == 0 ? 26 : Diff == 1 ? 18 : 12) * Dt);
            // 움직임
            double sp = 6.3 * Math.Max(0.3, 1 + A("spd") / 100 + A("spe") * 0.2 + (F[Fx.Spd] > 0 ? F[Fx.SpdK] : 0)) * (F[Fx.Slow] > 0 ? 1 - F[Fx.SlowK] : 1) * (F[Fx.Charge] > 0 ? 2.2 : 1) * (Fists ? Bl.Move : G.Move * Mth.Lerp(1, G.AimMove * (1 + A("amv") / 100), AimK)) * (1 - 0.42 * AimK), l = Math.Sqrt(c.Mx * c.Mx + c.My * c.My); if (l > 1) { c.Mx /= l; c.My /= l; } V3 f = new V3(Math.Sin(Yaw), Math.Cos(Yaw), 0), r = new V3(f.Y, -f.X, 0), want = (f * c.My + r * c.Mx) * sp;
            if (DashN < DashMax && (DashCd -= Dt) <= 0) { DashN++; DashCd = 2.6; Cue("dashready"); } if ((c.Down & B.Dash) != 0 && DashN > 0 && DashT <= 0) { DashN--; if (DashCd <= 0) DashCd = 2.6; DashT = 0.17; Me.Dash++; V3 d = l > 0.1 ? want.Norm : f; _dashV = d * 21; Cue("dash", P, 0, 0, d); if (V.Z < 0) V.Z = 0; }
            if (DashT > 0) { DashT -= Dt; V.X = _dashV.X; V.Y = _dashV.Y; if (DashT <= 0) { V.X *= 0.4; V.Y *= 0.4; } } else { double ac = F[Fx.Fly] > 0 ? 0.6 : OnGround ? 13 : 4.2; V.X = Mth.Damp(V.X, want.X, ac, Dt); V.Y = Mth.Damp(V.Y, want.Y, ac, Dt); }
            _jumpBuf -= Dt; _coyote -= Dt; if ((c.Down & B.Jump) != 0) _jumpBuf = 0.13; if (OnGround) { _coyote = 0.10; Jumps = 0; } if (F[Fx.Hook] > 0) { V3 hk = HookP - P; if (hk.Len < 1.6) { F[Fx.Hook] = 0; V = V * 0.4; } else { V = hk.Norm * 24; OnGround = false; _coyote = 0; } } if (_jumpBuf > 0 && _coyote > 0 && A("jmp") > -100 && F[Fx.Fly] <= 0) { _jumpBuf = _coyote = 0; V.Z = 7.25 * Math.Sqrt(Math.Max(0.1, 1 + A("jmp") / 100)); OnGround = false; Me.Jump++; Cue("jump", P); }
            double x = P.X, y = P.Y; P.X += V.X * Dt; P.Y += V.Y * Dt; double step = OnGround ? World.Step : 0.12; W.Push(ref P.X, ref P.Y, Radius, P.Z, step); double g = W.Ground(P.X, P.Y, Radius * 0.8, P.Z + World.Step); if (l > 0.1 && OnGround) { double d = Math.Sqrt((P.X - x) * (P.X - x) + (P.Y - y) * (P.Y - y)); _moved += d; double b0 = Bob; Bob += d; if ((int)(b0 / 2.3) != (int)(Bob / 2.3)) Cue("step", P); }
            if (Hover > 0) { Hover -= Dt; V = default(V3); double t = W.ToAt(P.X, P.Y); P.Z = Mth.Damp(P.Z, Math.Max(t + 0.3, g > World.Void ? g + 0.3 : t + 0.3), 6, Dt); if (!W.Moving) Hover = 0; }
            else if (OnGround && g >= P.Z - World.Step - 0.02 && V.Z <= 0) { double dz = g - P.Z; if (Math.Abs(dz) > 0.08) StepUp = Mth.Clamp(StepUp + dz, -0.7, 0.7); P.Z = g; V.Z = 0; Air = 0; }
            else { if (F[Fx.Hook] <= 0) V.Z -= (F[Fx.Slam] > 0 && V.Z < 3 ? 60 : Grav) * Dt; P.Z += V.Z * Dt; Air += Dt; if (P.Z <= g && V.Z <= 0) { if (Air > 0.25) Cue("land", P, -V.Z); P.Z = g; OnGround = true; V.Z = 0; Air = 0; } else OnGround = false; } StepUp = Mth.Damp(StepUp, 0, 13, Dt);
            if (OnGround && W.ToAt(P.X, P.Y) > World.Void && W.ToAt(P.X, P.Y) < 2.7 && !Warned(P.X, P.Y)) Safe = P; if (P.Z < -11) { F[Fx.Hook] = 0; if (A("fall") <= 0) Hurt(28, P, true); if (!Dead) { V3 s = Near(Safe); P = new V3(s.X, s.Y, Math.Max(s.Z, W.At(s.X, s.Y)) + 0.2); V = default(V3); OnGround = false; Air = 0; Cue("warp", P); } }
            // 총 바꾸기
            if ((c.Down & B.W8) != 0 && !OutM) { OutM = true; Reloading = false; SwapT = 0.3; BurstN = 0; Cue("swap"); } int nx = -1; for (int i = 0; i < 7; i++) if ((c.Down & Keys[i]) != 0) { int from = NextGun >= 0 ? NextGun : Cur; bool same = Def.Guns[from].Cat == i && Own[from] && !OutM; for (int k = 1; k <= Arms.N; k++) { int q = ((same ? from : Arms.N - 1) + k) % Arms.N; if (Own[q] && Def.Guns[q].Cat == i) { nx = q; break; } } if (nx == from && OutM) { OutM = false; SwapT = 0.3; Cue("swap"); } } int wh = c.Wheel + ((c.Down & B.Next) != 0 ? 1 : 0); if (wh != 0) { int k = NextGun >= 0 ? NextGun : Cur; int g0 = 0; do k = (k + Math.Sign(wh) + Arms.N) % Arms.N; while (!Own[k] && g0++ < Arms.N); if (Own[k]) nx = k; if (OutM) { OutM = false; SwapT = 0.3; } } if (nx >= 0 && nx != (NextGun >= 0 ? NextGun : Cur)) { NextGun = nx; OutM = false; BurstN = 0; Reloading = false; if (SwapT < 0.18) SwapT = 0.36; Cue("swap"); } if (SwapT > 0) { SwapT -= Dt; if (NextGun >= 0 && SwapT <= 0.18) { Last = Cur; Cur = NextGun; NextGun = -1; FireT = 0; Spread = 0; } }
            if (!_mute) { if ((c.Down & B.Sk1) != 0) UseSkill(0); if ((c.Down & B.Sk2) != 0) UseSkill(1); if (Offer != null && Versus) for (int i = 0; i < Offer.Length; i++) if ((c.Down & (B)((int)B.A1 << i)) != 0) { Pick(i); break; } }
            // 손 동작
            double m0 = MeleeT; MeleeT -= Dt; if (ComboH > 0 && (ComboH -= Dt) <= 0) ComboN = 0; if ((c.Held & B.Fire) == 0 || Fists || Reloading) SpinK = Math.Max(0, SpinK - Dt * 1.2); NadeT -= Dt; FireT -= Dt; _buf -= Dt; KickP = Mth.Damp(KickP, 0, 8, Dt); KickY = Mth.Damp(KickY, 0, 8, Dt); Spread = Mth.Damp(Spread, 0, 5, Dt);
            bool lite = (c.Down & B.Melee) != 0 || Fists && (c.Held & B.Fire) != 0, hv = Fists && (c.Held & B.Aim) != 0; if ((lite || hv) && MeleeT <= -MeleeMax * 0.47 && SwapT <= 0.1 && F[Fx.Stun] <= 0) { Heavy = hv; double tm = Bl.Time * (hv ? 1.7 : 1) / (F[Fx.Rapid] > 0 ? 1.5 : 1) / (1 + A("msp") / 100); MeleeMax = MeleeT = tm * 0.68; m0 = MeleeT; Reloading = false; SwingN++; BurstN = 0; Cue("melee", P, tm, Blade); if (Fists && OnGround && Bl.Kind != BladeKind.Saw) { V = V + f * (hv ? 4.5 : 2.5); } } { double hm = MeleeMax * 0.6; if (m0 > hm && MeleeT <= hm) Slash(); }
            if ((c.Down & B.Nade) != 0 && NadeT <= 0 && Nades > 0) { Nades--; NadeT = 0.6; Me.Nade++; V3 d = V3.Dir(Yaw, Mth.Clamp(Pitch + 0.16, -1.4, 1.4)); if (!Remote) Bombs.Add(new Bomb { P = Eye + d * 0.5, V = d * 17 + new V3(V.X, V.Y, 0) * 0.4, T = 1.5, Mine = true, Who = _cur }); Cue("throw", P); }
            if ((c.Down & B.Reload) != 0) StartReload(); if ((c.Down & B.Fire) != 0) _buf = 0.14; bool busy = F[Fx.Jam] > 0 || Fists || MeleeT > 0.05 || SwapT > 0 || NadeT > 0.38 || DashT > 0.06; bool trig = _buf > 0 || BurstN > 0 || G.Auto && (c.Held & B.Fire) != 0;
            if (Reloading) { ReloadT -= Dt; if (G.Shells && trig && Mag[Cur] > 0) Reloading = false; else if (ReloadT <= 0) { if (G.Shells) { Mag[Cur]++; Res[Cur]--; Cue("shell"); if (Mag[Cur] < MagMax(Cur) && Res[Cur] > 0) ReloadT = ReloadMax = G.Reload * ReloadK; else { Reloading = false; Cue("reloaded"); } } else { int n = MagMax(Cur) - Mag[Cur]; if (Res[Cur] >= 0) { n = Math.Min(n, Res[Cur]); Res[Cur] -= n; } Mag[Cur] += n; Reloading = false; Cue("reloaded"); } } }
            if (trig && !busy && !Reloading && FireT <= 0) { if (Mag[Cur] > 0) { _buf = 0; Shoot(); } else { BurstN = 0; if (_buf > 0) Cue("empty"); _buf = 0; if (!StartReload() && FireT <= 0) { FireT = 0.25; } } } _acting = false;
        }
        bool Warned(double x, double y) { int i = World.Ix(x), j = World.Ix(y); return World.In(i, j) && W.Warn[i, j] > 0; }
        static readonly B[] Keys = { B.W1, B.W2, B.W3, B.W4, B.W5, B.W6, B.W7 };
        bool StartReload() { if (Reloading || Fists || SwapT > 0 || Mag[Cur] >= MagMax(Cur) || Res[Cur] == 0) return false; Reloading = true; BurstN = 0; MomN = 0; ReloadT = ReloadMax = G.Reload * ReloadK * (G.Shells ? 1.25 : 1); Cue("reload", default(V3), ReloadMax, Cur); return true; }
        V3 Jit(V3 d, double deg) { if (deg <= 0) return d; V3 r = V3.Cross(d, Math.Abs(d.Z) > 0.9 ? new V3(1, 0, 0) : new V3(0, 0, 1)).Norm, u = V3.Cross(r, d); double a = _r.D() * Math.PI * 2, k = Math.Sqrt(_r.D()) * deg * Math.PI / 180; return (d + r * (Math.Cos(a) * k) + u * (Math.Sin(a) * k)).Norm; }
        public double SpreadNow { get { double mv = OnGround ? Speed01 * 0.35 : 1.0; return Mth.Lerp(G.Hip * (1 + mv) + Spread, G.Aim * (1 + mv * 0.6) + Spread * 0.35, AimK) * Math.Max(0.3, 1 + A("sp") / 100); } }
        void Shoot()
        {
            var g = G; if (F[Fx.InfM] <= 0 && !(A("sav") > 0 && Fix(ShotN, 3) < A("sav") / 100) && !(g.Perk == Arms.PInf && Fix(ShotN, 5) < 0.5)) Mag[Cur]--; double spin = g.Spin ? g.Perk == Arms.PSpin && !Def.Guns[Cur].Spin ? 1 + 0.65 * SpinK : (0.35 + 0.65 * SpinK) * (g.Perk == Arms.PSpin ? 1 + 0.4 * SpinK : 1) : 1; if (g.Spin) SpinK = Math.Min(1, SpinK + (Def.Guns[Cur].Spin ? 0.07 : 0.12)); FireT = 60 / g.Rpm / FastK / spin; if (g.Burst > 0) { if (BurstN <= 0) BurstN = g.Burst; if (--BurstN == 0) FireT += 0.24; } if (Versus && !g.Silent) F[Fx.Seen] = Math.Max(F[Fx.Seen], 0.5); if (F[Fx.Cloak] > 0) F[Fx.Cloak] = 0; Fired++; Me.Shots++; Me.Gun[Cur]++; UsedByGun[Cur]++; V3 o = Eye, d0 = View; double sp = SpreadNow; bool counted = false; bool any = false, head = false; var seen = new HashSet<int>(); double dealt = 0; ShotN++; int look = (g.Silent ? 1 : 0) + (g.NoFlash ? 2 : 0); if (g.Fire == FireMode.Rocket || g.Fire == FireMode.Plasma || g.Fire == FireMode.Bow) { if (!Remote) { V3 dd = Jit(d0, sp); Shots.Add(new Shot { P = o + dd * 0.5 + new V3(0, 0, -0.12), Old = o, V = dd * g.Speed, Dmg = g.Dmg, Boom = g.Boom, Drop = g.Drop, Who = _cur, Life = 5, Size = g.Fire == FireMode.Bow ? 0.05 : g.Fire == FireMode.Plasma ? 0.13 : 0.17, Color = g.Glow, Quiet = g.Fire != FireMode.Rocket, Gun = true }); } Cue("shot", o, look, Cur, d0); double k1 = g.Kick * Math.PI / 180 * (1 - 0.35 * AimK); KickP += k1; KickY += k1 * (Fix(ShotN, 2) - 0.5) * 0.7 * g.KickH; Spread = Math.Min(g.Hip * 1.1 + 1.2, Spread + g.Hip * 0.2); return; }
            for (int k = 0; k < g.Pellets && !_mute; k++)
            {
                V3 d = Jit(d0, sp); V3 n; double wall = W.Ray(o, d, g.Range, out n), end = wall; int left = 1 + (int)A("pc") + g.Pierce; var done = new HashSet<int>(); while (left-- > 0) { bool hd; bool shield; double t; var u = Cast(o, d, wall, done, out t, out hd, out shield); if (u == null) break; done.Add(u.Id); V3 at = o + d * t; if (shield && g.Perk == Arms.PArmor) { shield = false; Cue("block", at, 0, 0, d); } if (shield) { end = t; Cue("block", at, 0, 0, d); any = true; break; } double fall = t <= g.Fall0 ? 1 : t >= g.Fall1 ? 0.45 : 1 - 0.55 * (t - g.Fall0) / (g.Fall1 - g.Fall0), dm = (Rule == 7 ? 999 : g.Dmg) * fall * DmgK(true) * (hd ? g.Head * (1 + A("hsd") / 100) * (g.Perk == Arms.PPrec ? 1.3 : 1) : g.Perk == Arms.PPrec ? 0.9 : 1) * (g.Perk == Arms.PExec && u.Hp < u.Max * 0.3 ? 1.4 : 1) * (g.Perk == Arms.PMom ? 1 + 0.04 * MomN : 1); if (u.Hp <= 0) continue; any = true; head |= hd; dealt += dm; if (seen.Add(u.Id)) Cue(hd ? "hithead" : "hit", at, dm, (int)u.Kind, d); else Cue("bit", at, dm, (int)u.Kind, d); Wound(u, dm, hd, d, false, !counted); counted = true; if (left <= 0) end = t; }
                if (end >= wall && wall < g.Range - 1 && g.Fire != FireMode.Flame) Cue("spark", o + d * wall, k, 0, n); if (g.Fire == FireMode.Rail) Cue("ray", o + V3.Cross(d, new V3(0, 0, 1)).Norm * 0.15 + new V3(0, 0, -0.14), end, (int)g.Glow, d); else Cue(g.Fire == FireMode.Flame ? "flame" : "trace", o + d * end, k, Cur, d);
            }
            if (any && !Far) { Hit++; Me.Hits++; } if (!_mute) MomN = any ? Math.Min(5, MomN + 1) : 0; Cue("shot", o, look, Cur, d0); double kk = g.Kick * Math.PI / 180 * (1 - 0.35 * AimK); kk *= Math.Max(0.1, 1 + A("rec") / 100); KickP += kk * (0.9 + 0.2 * Fix(ShotN, 1)); KickY += kk * (Fix(ShotN, 2) - 0.5) * 0.7 * g.KickH * (g.Auto ? 1.4 : 1); Spread = Math.Min(g.Hip * 1.1 + 1.2, Spread + g.Hip * (g.Auto ? 0.16 : 0.5)); if (Mag[Cur] == 0 && Res[Cur] != 0) _buf = 0;
        }
        /// <summary>광선에 먼저 닿는 봇</summary>
        Unit Cast(V3 o, V3 d, double max, HashSet<int> skip, out double best, out bool head, out bool shield, double fat = 0)
        {
            best = max; head = shield = false; Unit r = null; foreach (var u in Versus ? Enemies() : Foes)
            {
                if (skip != null && skip.Contains(u.Id) || u.S == St2.Spawn && u.T > 0.25 || u.Hp <= 0) continue; V3 q = u.Mid - o; double a = q.Dot(d); double sz = u.Size; if (a < -2 || (q - d * a).Len > 1.6 * Math.Max(1, sz) + fat) continue; double t; if (u.Kind == Foe.Drone) { if (Sph(o, d, u.P + new V3(0, 0, 0.35), 0.44 + fat, out t) && t < best) { best = t; r = u; head = false; shield = false; } continue; }
                if (u.Kind == Foe.Target) { if (Sph(o, d, u.P + new V3(0, 0, 1.25), 0.5, out t) && t < best) { best = t; r = u; head = Sph(o, d, u.P + new V3(0, 0, 1.25), 0.2, out t); shield = false; } continue; }
                if (u.Kind == Foe.Shield && u.Open <= 0) { V3 f = new V3(Math.Sin(u.Yaw), Math.Cos(u.Yaw), 0), s = new V3(f.Y, -f.X, 0); double dn = d.Dot(f); if (dn < -0.15) { double ts = (u.P + f * 0.62 - o).Dot(f) / dn; V3 h = o + d * ts - u.P; if (ts > 0 && ts < best && Math.Abs(h.Dot(s)) < 0.62 && h.Z > 0.15 && h.Z < 1.62) { best = ts; r = u; head = false; shield = true; continue; } } }
                double hz = u.Kind == Foe.Echo ? 1.66 : 1.62; if (Sph(o, d, u.P + new V3(0, 0, hz * sz), 0.23 * sz + fat * 0.5, out t) && t < best) { best = t; r = u; head = true; shield = false; } if (Cap(o, d, u.P, 0.3 * sz, 1.32 * sz, (u.Def.R - 0.02) * sz + fat, out t) && t < best - 0.02) { best = t; r = u; head = false; shield = false; }
            } return r;
        }
        static bool Sph(V3 o, V3 d, V3 c, double r, out double t) { V3 q = o - c; double b = q.Dot(d), k = q.Dot(q) - r * r, h = b * b - k; t = 0; if (h < 0) return false; t = -b - Math.Sqrt(h); if (t < 0) t = 0; return b < 0 || k < 0; }
        /// <summary>세로로 선 알약 모양</summary>
        static bool Cap(V3 o, V3 d, V3 foot, double z0, double z1, double r, out double t) { t = 1e9; double ox = o.X - foot.X, oy = o.Y - foot.Y, a = d.X * d.X + d.Y * d.Y, b = ox * d.X + oy * d.Y, c = ox * ox + oy * oy - r * r, h = b * b - a * c; bool ok = false; if (a > 1e-9 && h >= 0) { double q = (-b - Math.Sqrt(h)) / a; double z = o.Z + d.Z * q - foot.Z; if (q >= 0 && z >= z0 && z <= z1) { t = q; ok = true; } } double s; if (Sph(o, d, foot + new V3(0, 0, z0), r, out s) && s < t) { t = s; ok = true; } if (Sph(o, d, foot + new V3(0, 0, z1), r, out s) && s < t) { t = s; ok = true; } return ok; }
        /// <summary>근접 무기를 휘두름 (가까운 순서로 Max 명)</summary>
        void Slash()
        {
            if (_mute) return; var bl = Bl; V3 f = View; double reach = bl.Reach * (1 + A("mrg") / 100), dm = bl.Dmg * (Heavy ? bl.Heavy : 1) * (1 + 0.12 * ComboN) * (1 + A("mel") / 100) * (Rule == 6 ? 0.8 : 1); int n = 0; foreach (var u in (Versus ? Enemies() : Foes).Where(u => u.Hp > 0).OrderBy(u => (u.Mid - Eye).Len).ToList()) { V3 q = u.Mid - Eye; double d = q.Len - u.Def.R * u.Size; if (d > reach) break; V3 qn = new V3(q.X, q.Y, 0).Norm, fn = new V3(f.X, f.Y, 0).Norm; if (qn.Dot(fn) < bl.Dot && q.Flat > 1.1 || Math.Abs(q.Z - f.Z * q.Len) > 1.7 || !W.Sees(Eye, u.Mid)) continue; Cue("hit", u.Mid, dm, (int)u.Kind, f); Wound(u, dm * DmgK(false), false, f, true, n == 0); if (++n >= bl.Max + (Heavy ? 1 : 0)) break; }
            if (n > 0) { if (!Far) Hit++; Fired++; if (bl.Combo > 0) { ComboN = Math.Min(bl.Combo, ComboN + 1); ComboH = 1.2; } } else { V3 w; double t = W.Ray(Eye, f, Math.Min(reach, 3), out w); if (t < Math.Min(reach, 3)) Cue("spark", Eye + f * t, 0, 0, w); }
        }
        /// <summary>근접 무기로 맞힌 뒤의 효과</summary>
        void BladeHit(Unit u, double dm, V3 f)
        {
            var bl = Bl; if (A("mls") > 0) Heal(dm * A("mls") / 100); if (u.Hp <= 0 && bl.Fx != "leech") return; if (u.HeroIx < 0 && bl.Time > 0.4 && u.S != St2.Spawn && !u.Boss && u.Kind != Foe.Echo && u.Kind != Foe.Target) { u.S = St2.Stun; u.T = Math.Max(u.S == St2.Stun ? u.T : 0, 0.4); } V3 k = new V3(f.X, f.Y, 0).Norm; if (u.Kind == Foe.Shield) u.Open = 1.4; if (bl.Push != 0) Push(u, k * (bl.Push * (Heavy ? 1.5 : 1)) + new V3(0, 0, bl.Push > 12 ? 4 : 0));
            switch (bl.Fx) { case "bleed": Poison(u, 3); break; case "burn": Burn(u, 3); break; case "stun": Stun(u, Heavy ? 1.2 : 0.7); break; case "slow": Slow(u, 2, 0.5); break; case "leech": Heal(dm * 0.25); break; case "chain": { var o = Around(u.P, 5).FirstOrDefault(x => x != u); if (o != null) { Cue("arc", o.Mid, 0, 0, u.Mid); Damage(o, dm * 0.6, false, default(V3)); } break; } }
        }

        public void Damage(Unit u, double dm, bool head, V3 dir)
        {
            if (u.HeroIx >= 0) { int a = _cur, v = u.HeroIx; if (!Foe2(a, v) || DeadAt(v)) return; Use(v); double h0 = Hp + F[Fx.Abs]; Hurt(dm, At(a), false, a); u.Hp = Dead ? 0 : Hp; Use(a); DmgDone += dm; return; }
            if (u.Safe || u.Hp <= 0) return; if (u.MarkT > 0) dm *= 1.3; if (St.Goal == Goal.Range) { DmgWin += dm; DmgDone += dm; } u.Hp -= dm; u.Hurt = 1; if (u.Kind == Foe.Echo) { double p = u.Hp / u.Max; if (u.Phase == 0 && p < 0.66 || u.Phase == 1 && p < 0.33) { u.Hp = Math.Max(u.Hp, u.Max * (u.Phase == 0 ? 0.64 : 0.31)); EchoShift(u); return; } }
            if (u.Hp > 0) { if (u.Kind != Foe.Echo && !u.Boss && dm >= u.Max * 0.45 && u.S != St2.Spawn && u.S != St2.Stun) { u.S = St2.Stun; u.T = 0.35; u.Burst = 0; } return; }
            Kills++; if (head) Heads++; Combo++; ComboT = 4; BestCombo = Math.Max(BestCombo, Combo); int pt = (int)(u.Def.Score * (head ? 1.5 : 1) * (1 + 0.25 * Math.Min(8, Combo - 1))); Score += pt; Cue("kill", u.Mid, pt, (int)u.Kind, dir); if (u.Kind == Foe.Target) { _targets--; LessonGot++; return; } OnKill();
            if (u.Kind == Foe.Echo) { EchoDown(u); return; } double q = _r.D(); int kind = q < 0.36 ? 0 : q < 0.36 + (Hp < 55 ? 0.30 : 0.10) ? 1 : q > 0.93 ? 2 : -1; if (Res[Cur] >= 0 && Res[Cur] < G.Mag && kind < 0 && _r.Hit(0.6)) kind = 0; if (kind >= 0 && Drops.Count < 14) Drops.Add(new Drop { P = u.P + new V3(0, 0, 0.5), Kind = kind, Vz = 3 });
        }
        public void Hurt(double dm, V3 from, bool fall = false, int by = -1)
        {
            if (Remote || Dead || Won || Hover > 0 && !fall) return; bool act = _acting; _acting = false; try { Hurt2(dm, from, fall, by); } finally { _acting = act; }
        }
        void Hurt2(double dm, V3 from, bool fall, int by)
        {
             if (Lost || St.Goal == Goal.Range || F[Fx.Inv] > 0 && !fall) { if (!fall) Cue("block", P + new V3(0, 0, 1)); return; } if (F[Fx.Parry] > 0 && !fall) { Cue("block", P + new V3(0, 0, 1)); if (by >= 0 && (At(by) - P).Len < 6) { int me = _cur; F[Fx.Parry] = 0; Damage(Rivals[by], 30, false, default(V3)); Use(me); } else if (by < 0) foreach (var u in Around(P, 6).OrderBy(x => (x.P - P).Len).Take(1)) SkillHit(u, 30, default(V3)); return; }
            if (DashT > 0 && !fall) dm *= 0.3; if (!fall && by < 0) dm *= Dmg; if (!fall) { dm *= Math.Max(0.15, 1 - 0.2 * A("res")) * (_ap ? 1 : Math.Max(0.3, 1 - 0.12 * (A("arm") + VestN))) * (F[Fx.Res] > 0 ? 1 - F[Fx.ResK] : 1) * (F[Fx.Adapt] > 0 ? 0.8 : 1) * (F[Fx.Mark] > 0 ? 1.3 : 1); if (A("adapt") > 0) F[Fx.Adapt] = 3; F[Fx.Cloak] = 0; if (F[Fx.Abs] > 0) { double b = Math.Min(F[Fx.Abs], dm); F[Fx.Abs] -= b; dm -= b; } if (A("refl") > 0 && _refl < 1) { _refl++; int me = _cur; double back = dm * A("refl") / 100; if (by >= 0) { Damage(Rivals[by], back, false, default(V3)); Use(me); } else foreach (var u in Around(from, 3).Take(1)) Damage(u, back, false, default(V3)); _refl--; } }
            Hp -= dm; Taken += dm; HurtT = 0; if (A("totem") > 0 && F[Fx.Totem] == 0 && Hp <= 20) { F[Fx.Totem] = 1; Hp = Math.Max(0, Hp) + 40; F[Fx.Inv] = 3; Cue("guard", P); } else if (A("bandage") > 0 && F[Fx.Band] == 0 && Hp > 0 && Hp <= 30) { F[Fx.Band] = 1; Heal(20); Regen(5); Cue("guard", P); } Combo = Math.Max(0, Combo - 1); Cue("hurt", from, dm); if (Hp > 0) return; if (Versus) { Hp = 0; Fallen(by); return; } if (St.Goal == Goal.Lesson && WaveN == 0) { Hp = 50; return; } Hp = 0; Dead = true; Offer = null; V = new V3(0, 0, 2); Cue("dead", P); if (AnyAlive) return; Lost = true; Phase = "lost"; PhaseT = 0;
        }
        void Boom(V3 p, bool mine, int who) { if (mine) Use(who); double rad = mine ? 5 * (1 + A("nrad") / 100) : 4.2; if (mine && A("nfire") > 0) Zone(ZK.Fire, Near2(p), 3, 4, 8, 0.1, 0.5); Cue("boom", p, rad); if (mine) foreach (var u in Enemies().ToList()) { double d = (u.Mid - p).Len - 0.4; if (d > rad || u.S == St2.Spawn && u.T > 0.25) continue; if (d > 1.5 && !W.Sees(p + new V3(0, 0, 0.3), u.Mid)) continue; double dm = 130 * (1 - 0.75 * Math.Max(0, d) / rad) * (u.Kind == Foe.Echo ? 0.7 : 1); V3 k = (u.Mid - p).Norm; Push(u, new V3(k.X, k.Y, 0) * 6); if (A("nstn") > 0) Stun(u, 1); if (u.Kind == Foe.Shield) { u.Open = 1.4; u.S = St2.Stun; u.T = 0.8; } Cue("hit", u.Mid, dm, (int)u.Kind, k); Damage(u, dm * DmgK(false), false, k); } else Party(i => { double d = (Eye + new V3(0, 0, -0.6) - p).Len; if (d < rad && W.Sees(p + new V3(0, 0, 0.3), Eye)) Hurt(42 * (1 - 0.7 * d / rad), p); }); Use(Local); }

        void Projectiles()
        {
            foreach (var s in Shots)
            {
                s.Old = s.P; if (s.Drop > 0) s.V.Z -= s.Drop * Dt; if (s.Who >= 0) { Rkt(s); continue; } double sp = s.V.Len * Dt; V3 d = s.V.Norm, n; s.Life -= Dt; double t = W.Ray(s.P, d, sp, out n); if (t < sp) { s.Dead = true; Cue("zap", s.P + d * t, 0, 0, n); continue; } s.P = s.P + d * sp; if (s.Life <= 0) { s.Dead = true; continue; }
                for (int h = 0; h < Heroes.Count && !s.Dead; h++) { V3 q = s.P - At(h) - new V3(0, 0, 0.35); if (q.Len > 3 || Heroes[h].Gone) continue; Use(h); if (Dead) continue; double z = Mth.Clamp(q.Z, 0, 1.25); q.Z -= z; if (q.Len < 0.36) { s.Dead = true; Hurt(s.Dmg, s.P - s.V * 0.3); } else if (q.Len < 1.1 && s.Life < 90) { s.Life = Math.Min(s.Life, 3); if (s.Size > 0) { Cue("whiz", s.P); s.Size = -s.Size; } } }
            } Use(Local); Shots.RemoveAll(s => s.Dead);
            foreach (var g in Bombs) { g.T -= Dt; g.Spin += Dt * 9; g.V.Z -= 20 * Dt; double sp = g.V.Len * Dt; V3 d = g.V.Norm, n; double t = W.Ray(g.P, d, sp + 0.12, out n); if (t < sp + 0.12) { double k = g.V.Dot(n); if (k < -2) Cue("bounce", g.P, -k); g.V = (g.V - n * (k * 1.45)) * 0.62; g.P = g.P + n * 0.02; } else g.P = g.P + d * sp; if (g.Mine) { Use(g.Who); foreach (var u in Enemies()) if ((u.Mid - g.P).Len < 0.75 + (u.Kind == Foe.Echo ? 0.1 : 0)) g.T = 0; Use(Local); } if (g.T <= 0) Boom(g.P, g.Mine, g.Who); } Bombs.RemoveAll(g => g.T <= 0 || g.P.Z < -12);
            foreach (var d in Drops) { d.T += Dt; double fl = W.Ground(d.P.X, d.P.Y, 0.1, d.P.Z + 0.6) + 0.45; d.Vz -= 14 * Dt; d.P.Z += d.Vz * Dt; if (d.P.Z < fl) { d.P.Z = fl; d.Vz = 0; } for (int h = 0; h < Heroes.Count && d.T < 1e8; h++) { if (Heroes[h].Gone) continue; Use(h); V3 q = P + new V3(0, 0, 0.7) - d.P; double l = q.Len; if (Dead || l > 3.4 || d.T < 0.25) continue; if (d.Kind == 1 && Hp >= HpMax || d.Kind == 2 && Nades >= NadeMax || d.Kind == 0 && !NeedAmmo()) continue; d.P = d.P + q.Norm * Math.Min(l, 11 * Dt); if (l < 0.75) { d.T = 1e9; if (d.Kind == 1) Hp = Math.Min(HpMax, Hp + 30); else if (d.Kind == 2) Nades++; else for (int i = 0; i < Arms.N; i++) if (Own[i] && Def.Guns[i].Max > 0) Res[i] = Math.Min(Def.Guns[i].Max, Res[i] + (int)Math.Ceiling(Def.Guns[i].Mag * (i == Cur ? 0.9 : 0.5))); Cue("pick", d.P, 0, d.Kind); } } } Use(Local); Drops.RemoveAll(d => d.T > 40 || d.P.Z < -12);
        }
        int _refl;
        /// <summary>사람이 쏜 로켓 · 유탄</summary>
        void Rkt(Shot s)
        {
            Use(s.Who); s.Life -= Dt; if (s.Home) { Unit b = null; double bd = 40; foreach (var u in Enemies()) { double q = (u.Mid - s.P).Len; if (q < bd && u.Kind != Foe.Target && W.Sees(s.P, u.Mid)) { bd = q; b = u; } } if (b != null) s.V = V3.Lerp(s.V.Norm, (b.Mid - s.P).Norm, Math.Min(1, 5 * Dt)).Norm * s.V.Len; }
            double sp = s.V.Len * Dt, tu; V3 d = s.V.Norm, n; double t = W.Ray(s.P, d, sp, out n); bool h, sh; var hit = Cast(s.P, d, Math.Min(t, sp), null, out tu, out h, out sh, 0.2); if (hit != null) t = Math.Min(t, tu); s.P = s.P + d * Math.Min(t, sp); if (hit != null || t < sp || s.Life <= 0 || s.P.Z < -12) { s.Dead = true; if (s.Gun && hit != null) { Hit++; Me.Hits++; } if (s.P.Z > -12) { if (s.Quiet) { Cue("zap", s.P, 0, 0, -d); Blast(s.P - d * 0.05, s.Boom, s.Dmg, 0.01, true); } else Blast(s.P - d * 0.05, s.Boom, s.Dmg, 6); } } Use(Local);
        }
        bool NeedAmmo() { for (int i = 0; i < Arms.N; i++) if (Own[i] && Def.Guns[i].Max > 0 && Res[i] < Def.Guns[i].Max) return true; return false; }

        // ── 진행 ──
        void SetMap(string m, bool instant) { Map = m; W.Morph(World.Parse(Def.Maps[m]), instant, P.X, P.Y); _flowT = 0; Over.Clear(); Zones.RemoveAll(z => z.Cells != null); if (instant) return; MapN++; MapAt = P; Drops.Clear(); Shots.Clear(); Cue("morph", P); Party(i => Settle()); }
        void Settle() { double z = W.ToAt(P.X, P.Y); if (z <= World.Void || z > 2.6 || Dead) { V3 q = Near(P); Cue("warp", q); P = new V3(q.X, q.Y, Math.Max(P.Z, q.Z)); Hover = 3; V = default(V3); } Safe = new V3(P.X, P.Y, W.ToAt(P.X, P.Y)); }
        void Queue(string s) { foreach (var t in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int n = int.Parse(t.Substring(1)); Foe k = "TRGSDNE".IndexOf(t[0]) is int i && i >= 0 ? (Foe)i : Foe.Runner; if (k == Foe.Echo) n = 1; else if (Diff == 0) n = Math.Max(1, (int)Math.Round(n * 0.8)); else if (Diff == 2) n = (int)Math.Ceiling(n * 1.3); for (int q = 0; q < n; q++) _pre.Add(k); } while (_pre.Count > 0) { int j = _r.Int(_pre.Count); _queue.Enqueue(_pre[j]); _pre.RemoveAt(j); } } readonly List<Foe> _pre = new List<Foe>();
        public int Left => (Remote ? NetQ : _queue.Count) + Foes.Count(u => u.Kind != Foe.Target);
        void Refill() { Nades = Math.Min(Math.Max(NadeMax, Nades), Nades + 1); Fresh(); for (int i = 0; i < Arms.N; i++) if (Own[i] && Def.Guns[i].Max > 0) Res[i] = Math.Max(Res[i], Def.Guns[i].Give); Hp = Math.Min(HpMax, Hp + 40); }
        void Direct()
        {
            if (Versus) { if (!Lost) Match(); return; } if (St.Goal == Goal.Range) { RangeTick(); return; } if (Lost) return; if (Ending) { PhaseT += 0; if (PhaseT > 2 && new V3(P.X, P.Y, 0).Len < 2.3 && P.Z < 3) { Won = true; Ending = false; Phase = "won"; PhaseT = 0; Cue("exit", P); } return; } if (Won) return;
            if (Phase == "lesson") { Lessons(); return; }
            if (Phase == "ready" && PhaseT > 1.4) { NextWave(); return; }
            if (Phase == "rest") { if (Multi && St.Goal != Goal.Defense && PhaseT > 25) Party(i => { if (Offer != null) Pick(_r.Int(Offer.Length)); }); if (!W.Moving && (St.Goal == Goal.Defense ? PhaseT > 3 && (AllReady || PhaseT > 40) : !Offering && PhaseT > Rest)) NextWave(); return; }
            if (Phase != "fight") return;
            // 나오게 하기
            if ((_spawnT -= Dt) <= 0 && _queue.Count > 0 && Foes.Count < _alive && !W.Moving) { _spawnT = 0.35 + 0.5 * _r.D(); Spawn(_queue.Dequeue()); } if (_bossQ && !W.Moving) { _bossQ = false; Spawn(Foe.Runner, true); }
            switch (St.Goal)
            {
                case Goal.Zone: Zone(); break; case Goal.Nodes: DoNodes(); break;
                default: if (_queue.Count == 0 && Foes.Count == 0 && Echo == null && !_bossQ) EndWave(); break;
            }
        }
        void NextWave()
        {
            WaveN++; Phase = "fight"; PhaseT = 0; _spawnT = 0.6; _alive = 7 + Diff * 2; if (WaveN > 0 || St.Goal != Goal.Clear) Party(i => Refill()); Cue("wave", P, WaveN);
            if (St.Goal == Goal.Endless) { int n = WaveN + 1; double b = (5 + n * 2.0 + n * n * 0.07) * (1 + 0.6 * (Here - 1)); _alive = Math.Min(16 + 3 * (Here - 1), 7 + n / 3 + Diff * 2 + 3 * (Here - 1)); while (b > 0) { double q = _r.D(); Foe k = n >= 5 && q < 0.10 ? Foe.Sniper : n >= 4 && q < 0.24 ? Foe.Shield : n >= 3 && q < 0.42 ? Foe.Drone : n >= 2 && q < 0.70 ? Foe.Gunner : Foe.Runner; b -= k == Foe.Runner ? 1 : k == Foe.Gunner ? 1.4 : k == Foe.Drone ? 1.5 : 2.3; _queue.Enqueue(k); } return; }
            if (St.Goal == Goal.Defense) { foreach (var h in Heroes) h.Ready = false; Party(i => { if (Offer != null) Pick(_r.Int(Offer.Length)); }); DefenseWave(); return; }
            var w = St.Waves[Math.Min(WaveN, St.Waves.Length - 1)]; SayL(w.Say); if (w.Foes != "") Queue(w.Foes); if (St.Goal == Goal.Zone) { ZoneR = 30; ZoneT = ZoneT <= 0 ? 150 : ZoneT; _ringT = 9; }
        }
        void EndWave()
        {
            Cue("clear", P, WaveN); if (St.Goal == Goal.Defense) { if (WaveN + 1 >= 50) { Win(); return; } Score += 100 * (WaveN + 1); Phase = "rest"; PhaseT = 0; Rest = 3; Revive(); Party(i => { Money += 100 * (WaveN + 1); Refill(); Offer = null; }); if ((WaveN + 1) % 3 == 0) SetMap(NextMap(), false); Cue("shop", P); return; } if (St.Goal != Goal.Endless && WaveN + 1 >= St.Waves.Length) { Win(); return; } Phase = "rest"; PhaseT = 0; Rest = 2.2; Score += St.Goal == Goal.Endless ? 200 * (WaveN + 1) : 300;
            if (St.Goal == Goal.Endless) { int n = WaveN + 1; Revive(); Party(h => { int gc = n == 1 ? 2 : n == 3 ? 3 : n == 5 ? 5 : n == 8 ? 4 : n == 11 ? 6 : n > 11 && n % 4 == 3 ? 1 + _r.Int(6) : -1; if (gc >= 0) { var gl = Arms.InCat(gc).Where(q => !Own[q]).ToArray(); if (gl.Length > 0) Give(gl[_r.Int(gl.Length)]); } Offer = Deal(); if (Offer != null) Cue("offer"); }); if (n % 2 == 0) { string m; do m = Def.EndlessMaps[_r.Int(Def.EndlessMaps.Length)]; while (m == Map); SetMap(m, false); } }
            else { string m = St.Waves[WaveN + 1].Map; if (m != Map) SetMap(m, false); }
        }
        void Give(int g) { if (Own[g]) return; Grant(g, true); Cue("newgun", P, 0, g); if (_cur == Local) SayL("새 무기를 지급합니다: " + Def.Guns[g].Name, "New weapon issued: " + Def.Guns[g].Name); }
        public void Pick(int i)
        {
            if (Offer == null || i < 0 || i != 9 && i >= Offer.Length) return; if (Remote) { Asks.Add(i); if (i != 9) Offer = null; return; } if (i == 9) { if (F[Fx.Coup] <= 0) return; int tier = Offer[0].Tier; var o = Deal(tier); F[Fx.Coup] = 0; if (o != null) Offer = o; Cue("offer"); return; } var a = Offer[i]; Offer = null; if (!Versus && St.Goal != Goal.Defense) { PhaseT = 0; Rest = 1.6; } Cue("aug"); Gain(a);
        }
        void Win() { Phase = "won"; PhaseT = 0; Won = true; if (St.Par > 0 && St.Goal != Goal.Zone) Score += (int)(Math.Max(0, St.Par * 1.5 - Time) * 10); Score += (int)Math.Max(0, 1500 - Taken * 5); if (St.Goal == Goal.Zone) Score += 1000; Cue("won", P); }
        public string Rank { get { if (!Won) return "—"; double q = 0; q += Taken < 60 ? 2 : Taken < 160 ? 1 : 0; q += St.Goal == Goal.Zone ? (Kills >= 30 ? 2 : Kills >= 18 ? 1 : 0) : Time < St.Par ? 2 : Time < St.Par * 1.5 ? 1 : 0; q += Fired > 0 && Hit >= Fired * 0.45 ? 1 : 0; q -= Retries; return q >= 4 && Retries == 0 ? "S" : q >= 3 ? "A" : q >= 1 ? "B" : "C"; } }

        void Lessons()
        {
            Action<string, string> next = (k, e) => { Lesson++; LessonGot = 0; PhaseT = 0; Says.Clear(); Now = null; SayL(k, e); Cue("lesson", P, Lesson); }; Action<double, double> tgt = (x, y) => { Foes.Add(new Unit { Id = ++_id, Kind = Foe.Target, Def = Def.Foes[0], Hp = 20, Max = 20, P = new V3(x, y, W.At(x, y)), Yaw = Math.PI, S = St2.Move, T = 0 }); _targets++; };
            switch (Lesson)
            {
                case 0: if (_moved > 7) next("좋습니다. 앞에 있는 낮은 벽을 점프로 넘으세요.", "Good. Now jump over the low wall ahead."); break;
                case 1: if (P.Y > World.Pos(15) - 0.6) { next("표적 네 개를 맞히세요. 탄창이 비면 자동으로 재장전합니다.", "Shoot the four targets. The gun reloads by itself when empty."); LessonNeed = 4; tgt(-7, World.Pos(19)); tgt(-2.5, World.Pos(17)); tgt(3, World.Pos(19)); tgt(7.5, World.Pos(17)); } break;
                case 2: if (_targets == 0) { next("조준한 상태로 멀리 있는 표적 두 개의 중앙을 맞히세요.", "Aim down sights and hit the centre of two far targets."); LessonNeed = 2; tgt(-5, World.Pos(26)); tgt(5, World.Pos(26)); } break;
                case 3: if (_targets == 0) { next("대시로 총알을 피할 수 있습니다. 한 번 사용해 보세요.", "You can dodge bullets with a dash. Try it."); _lDash = Me.Dash; } break;
                case 4: if (Me.Dash > _lDash) { next("모여 있는 표적에 수류탄을 던지세요.", "Throw a grenade at the cluster of targets."); LessonNeed = 3; Nades = Math.Max(Nades, 3); tgt(-1.4, World.Pos(23)); tgt(0, World.Pos(23) + 1); tgt(1.4, World.Pos(23)); } break;
                case 5: if (Nades == 0 && Bombs.Count == 0 && _targets > 0) Nades = 1; if (_targets == 0) { next("준비됐네요. 수호기가 몰려옵니다!", "You are ready. Guardians incoming!"); Phase = "rest"; Rest = 2.5; PhaseT = 0; WaveN = 0; Nades = 2; SetMap("yard", false); } break;
            }
        } double _lDash;
        void Zone()
        {
            ZoneT -= Dt; if (ZoneT <= 0) { foreach (var u in Foes.ToArray()) { Cue("kill", u.Mid, 0, (int)u.Kind); } Foes.Clear(); _queue.Clear(); Win(); return; }
            if (!W.Moving && (_ringT -= Dt) <= 0) { if (ZoneR > 9) { if (ZoneR > 29) ZoneR = 23; ZoneR -= 3.1; _ringT = 7.5 - Diff * 0.6; Cue("zonewarn", P, ZoneR); if (!_warnedZone) { _warnedZone = true; SayL("바깥쪽 바닥이 무너집니다. 안쪽으로 이동하세요.", "The outer floor is about to fall. Move inward."); } for (int i = 0; i < World.N; i++) for (int j = 0; j < World.N; j++) if (W.To[i, j] > World.Void && Math.Sqrt(World.Pos(i) * World.Pos(i) + World.Pos(j) * World.Pos(j)) > ZoneR) W.Warn[i, j] = 3; } else { _mapN++; ZoneR = 30; _ringT = 9; var m = St.Waves[_mapN % St.Waves.Length].Map; SayL("전장을 다시 구성합니다.", "Rebuilding the arena."); foreach (var u in Foes) Cue("warp", u.P); Foes.Clear(); SetMap(m, false); Refill(); } }
            for (int i = 0; i < World.N; i++) for (int j = 0; j < World.N; j++) if (W.Warn[i, j] > 0 && (W.Warn[i, j] -= Dt) <= 0) { W.Warn[i, j] = 0; W.Fall(i, j); if (_r.Hit(0.12)) Cue("fall", new V3(World.Pos(i), World.Pos(j), 0)); }
            double el = 150 - ZoneT; int cap = (int)(4 + el / 25) + Diff; _alive = cap; if (_queue.Count == 0 && Foes.Count < cap && !W.Moving && (_sp2 -= Dt) <= 0) { _sp2 = 1.1; double q = _r.D(); _queue.Enqueue(el > 60 && q < 0.12 ? Foe.Shield : el > 35 && q < 0.32 ? Foe.Drone : q < 0.62 ? Foe.Gunner : Foe.Runner); }
        } double _sp2; int _mapN;
        void DoNodes()
        {
            foreach (var n in Nodes) { n.On = !n.Done && new V3(P.X - n.P.X, P.Y - n.P.Y, 0).Len < 3.9 && Math.Abs(P.Z - n.P.Z) < 2.5; n.Fight = n.On && Foes.Any(u => u.Kind != Foe.Drone && u.S != St2.Spawn && new V3(u.P.X - n.P.X, u.P.Y - n.P.Y, 0).Len < 3.6); if (n.On && !n.Fight) { double o = n.Got; n.Got += Dt / 13; if ((int)(o * 13) != (int)(n.Got * 13)) Cue("tick", n.P, n.Got); if (n.Got >= 1) { n.Done = true; n.Got = 1; Score += 800; Cue("node", n.P); int k = Nodes.Count(z => z.Done); Refill(); if (k == 1) SayL("신호탑 " + n.Name + " 연결 복구. 저격 수호기가 움직입니다.", "Relay " + n.Name + " is ours. Sniper guardians are moving."); else if (k == 2) SayL("두 번째도 성공! 수호기가 더 빨리 몰려올 거예요.", "Two down. They will come faster now."); } } }
            int d = Nodes.Count(z => z.Done); if (d == 3) { _queue.Clear(); if (!_nodeSaid) { _nodeSaid = true; SayL("세 곳 모두 연결됐어요. 남은 수호기를 처치하세요.", "All three are back. Clear out the rest."); } if (Foes.Count == 0) Win(); return; }
            int cap = 5 + d * 2 + Diff; _alive = cap; if (_queue.Count == 0 && Foes.Count < cap && (_sp2 -= Dt) <= 0) { _sp2 = 1.7 - 0.35 * d; double q = _r.D(); int sn = Foes.Count(u => u.Kind == Foe.Sniper); _queue.Enqueue(d > 0 && q < 0.16 && sn < 2 ? Foe.Sniper : q < 0.28 ? Foe.Drone : q < 0.42 && Foes.Count(u => u.Kind == Foe.Shield) < 2 ? Foe.Shield : q < 0.72 ? Foe.Gunner : Foe.Runner); }
        }

        void Spawn(Foe k, bool boss = false)
        {
            if (Multi) Use(AnyHero()); var d = Def.Foes[(int)k]; V3 best = default(V3); double bs = -1e9; for (int n = 0; n < 70; n++)
            {
                int i = _r.Int(World.N), j = _r.Int(World.N); double z = W.To[i, j]; if (z <= World.Void || z > (k == Foe.Sniper ? 2.6 : 2.2) || W.Warn[i, j] > 0 || W.Dist[i, j] > 1e8) continue; double x = World.Pos(i), y = World.Pos(j), ds = Math.Sqrt((x - P.X) * (x - P.X) + (y - P.Y) * (y - P.Y)); if (ds < 9 || Multi && (At(Nearest(new V3(x, y, z))) - new V3(x, y, z)).Flat < 9) continue; if (St.Goal == Goal.Zone && Math.Sqrt(x * x + y * y) > ZoneR - 3.5) continue; if (Foes.Any(u => new V3(u.P.X - x, u.P.Y - y, 0).Len < 2.2)) continue; double s = _r.D() * 6 - Math.Abs(ds - (k == Foe.Sniper ? 30 : 20)) * 0.3; if (W.Sees(new V3(x, y, z + 1.5), Eye)) s -= k == Foe.Sniper ? -4 : 7; if (k == Foe.Sniper && z >= 0.9) s += 7; if (s > bs) { bs = s; best = new V3(x, y, z); }
            }
            if (bs < -1e8) { if (boss) _bossQ = true; else _queue.Enqueue(k); Use(Local); return; } var q = new Unit { Id = ++_id, Kind = k, Def = d, P = best, T = k == Foe.Echo ? 2.2 : 0.9, Yaw = Math.Atan2(P.X - best.X, P.Y - best.Y), Side = _r.Hit(0.5) ? 1 : -1, Cd = 0.8 + _r.D() }; q.Hp = q.Max = d.Hp * (k == Foe.Echo ? (Diff == 0 ? 0.7 : Diff == 1 ? 1 : 1.3) : Diff == 2 ? 1.12 : 1) * (St.Goal == Goal.Endless ? 1 + 0.05 * WaveN : St.Goal == Goal.Defense ? 0.8 + 0.09 * WaveN : 1); if (boss) { q.Boss = true; q.Size = 1.7; q.Hp = q.Max = (500 + 130 * (WaveN + 1)) * (1 + 0.6 * (Here - 1)); } if (k == Foe.Drone) q.P.Z += 3; if (k == Foe.Echo) { q.P = new V3(0, 0, W.ToAt(0, 0)); q.Yaw = Math.Atan2(P.X, P.Y); Echo = q; q.Gun = Fav(0); q.DashCd = 2; q.NadeCd = 6; SayL("침입자 확인.", "Intruder confirmed.", 1); SayL("전투 방식 복사 완료.", "Combat pattern copied.", 1); } Foes.Add(q); Cue("spawn", q.P, 0, (int)k); Use(Local);
        }
        /// <summary>가장 많이 쓴 총 (n 번째)</summary>
        int Fav(int n) { var g = new double[Arms.N]; for (int i = 0; i < Arms.N; i++) g[i] = (Past.Gun[i] * 0.5 + Me.Gun[i]) / (Def.Guns[i].Rpm / 200) + (i == 3 ? 0.02 : i == 2 ? 0.01 : 0); return Enumerable.Range(0, Arms.N).OrderByDescending(i => g[i]).ElementAt(n); } static int Style(int g) => new[] { 0, 1, 2, 3, 3, 4, 3 }[Def.Guns[g].Cat];

        // ── 봇 ──
        void Split() { for (int i = 0; i < Foes.Count; i++) for (int j = i + 1; j < Foes.Count; j++) { var a = Foes[i]; var b = Foes[j]; if (Math.Abs(a.P.Z - b.P.Z) > 1.5 || a.Kind == Foe.Target || b.Kind == Foe.Target) continue; double dx = b.P.X - a.P.X, dy = b.P.Y - a.P.Y, d = Math.Sqrt(dx * dx + dy * dy), m = a.Def.R + b.Def.R + 0.25; if (d >= m || d < 1e-6) continue; double k = (m - d) / d * 0.12; a.P.X -= dx * k; a.P.Y -= dy * k; b.P.X += dx * k; b.P.Y += dy * k; } }
        void Body(Unit u, V3 want, double acc)
        {
            u.V.X = Mth.Damp(u.V.X, want.X, acc, Dt); u.V.Y = Mth.Damp(u.V.Y, want.Y, acc, Dt); double sp = Math.Sqrt(u.V.X * u.V.X + u.V.Y * u.V.Y), nx = u.P.X + u.V.X * Dt, ny = u.P.Y + u.V.Y * Dt;
            // 낭떠러지로는 가지 않음
            if (u.Ground && W.At(nx + u.V.X / Math.Max(sp, 0.1) * 0.3, ny + u.V.Y / Math.Max(sp, 0.1) * 0.3) < u.P.Z - 3.3 && W.At(u.P.X, u.P.Y) > World.Void) { bool xo = W.At(nx + Math.Sign(u.V.X) * 0.3, u.P.Y) >= u.P.Z - 3.3, yo = W.At(u.P.X, ny + Math.Sign(u.V.Y) * 0.3) >= u.P.Z - 3.3; if (!xo) { nx = u.P.X; u.V.X = 0; } if (!yo) { ny = u.P.Y; u.V.Y = 0; } if (xo && yo) { nx = u.P.X; ny = u.P.Y; } u.Side = -u.Side; }
            u.P.X = nx; u.P.Y = ny; bool hit = W.Push(ref u.P.X, ref u.P.Y, u.Def.R, u.P.Z, u.Ground ? World.Step : 0.1); double g = W.Ground(u.P.X, u.P.Y, u.Def.R * 0.7, u.P.Z + World.Step); if (hit && u.Ground && want.Len > 0.5) { V3 d = want.Norm; double h = W.At(u.P.X + d.X * 0.9, u.P.Y + d.Y * 0.9); if (h > u.P.Z + World.Step && h < u.P.Z + 1.2) { u.V.Z = 7; u.Ground = false; } }
            if (u.Ground && g >= u.P.Z - World.Step - 0.02 && u.V.Z <= 0) { u.P.Z = g; u.V.Z = 0; } else { u.V.Z -= 20 * Dt; u.P.Z += u.V.Z * Dt; u.Ground = false; if (u.P.Z <= g && u.V.Z <= 0) { u.P.Z = g; u.V.Z = 0; u.Ground = true; } } if (u.P.Z < -10) { if (u.Kind == Foe.Echo) { V3 q = Near(default(V3)); u.P = new V3(q.X, q.Y, q.Z + 1); u.V = default(V3); Cue("warp", u.P); } else { u.Hp = 0; Kills++; Score += 20; Cue("kill", u.P, 20, (int)u.Kind); } } u.Walk += sp * Dt;
        }
        bool Token() => Foes.Count(o => (o.S == St2.Wind || o.S == St2.Act) && o.Kind != Foe.Runner) < Tokens;
        void Fire(Unit u, V3 at, double speed, double dmg, double spread, uint col, double size = 0.09) { V3 m = u.Muzzle, d = Jit((at - m).Norm, spread); Shots.Add(new Shot { P = m, Old = m, V = d * speed, Dmg = dmg, Color = col, Size = size }); u.Kick = 1; Cue("foeshot", m, 0, (int)u.Kind, d); }
        V3 Lead(Unit u, double speed) { V3 c = P + new V3(0, 0, 1.15); double t = (c - u.Muzzle).Len / speed, k = Diff == 0 ? 0.15 : Diff == 1 ? 0.45 : 0.8; return c + new V3(V.X, V.Y, 0) * (t * k); }
        void Think(Unit u)
        {
            u.Hurt = Math.Max(0, u.Hurt - Dt * 6); u.Kick = Math.Max(0, u.Kick - Dt * 8); u.Open -= Dt; u.HitT = Math.Max(0, u.HitT - Dt); if (u.Kind == Foe.Target || u.Hp <= 0) return; u.SlowT -= Dt; u.JamT -= Dt; u.MarkT -= Dt; u.WeakT -= Dt; if (u.PoisonT > 0 || u.BurnT > 0) { u.Hp -= ((u.PoisonT > 0 ? 8 : 0) + (u.BurnT > 0 ? 11 : 0)) * Dt; u.PoisonT -= Dt; u.BurnT -= Dt; if (u.Hp <= 0) { u.Hp = 0.01; Damage(u, 1, false, default(V3)); return; } } if (u.JamT > 0) { u.Cd = Math.Max(u.Cd, 0.3); if (u.S == St2.Wind || u.S == St2.Act) u.S = St2.Move; } if (u.S == St2.Spawn) { u.T -= Dt; if (!W.Moving || u.Kind == Foe.Drone) { } if (u.Kind != Foe.Drone) u.P.Z = W.Ground(u.P.X, u.P.Y, 0.2, u.P.Z + 1); if (u.T <= 0) { u.S = St2.Move; u.Ground = true; } return; }
            if ((u.SeeT -= Dt) <= 0) { u.SeeT = 0.09 + 0.03 * _r.D(); u.See = !Dead && W.Sees(u.Eye, Eye) && !Hidden(_cur, u.P) && !Smoked(u.Eye, Eye); } V3 q = P - u.P; double dist = q.Flat, face = Math.Atan2(q.X, q.Y); V3 to = new V3(q.X, q.Y, 0).Norm, side = new V3(to.Y, -to.X, 0) * u.Side; if ((u.SideT -= Dt) <= 0) { u.SideT = 0.8 + 1.4 * _r.D(); if (_r.Hit(0.5)) u.Side = -u.Side; } double sp = u.Def.Speed * (Diff == 2 ? 1.12 : Diff == 0 ? 0.9 : 1) * (u.SlowT > 0 ? 0.4 : 1) * (u.Boss ? 0.72 : 1); V3 path = W.Toward(u.P.X, u.P.Y, W.Dist); u.Cd -= Dt; if (Dead) { Body(u, default(V3), 6); return; }
            if (u.S == St2.Stun) { if ((u.T -= Dt) <= 0) u.S = St2.Move; if (u.Kind == Foe.Drone) Fly(u, default(V3)); else Body(u, default(V3), 5); return; }
            switch (u.Kind)
            {
                case Foe.Runner:
                    if (u.S == St2.Wind) { u.Yaw = Mth.Turn(u.Yaw, face, 3 * Dt); Body(u, new V3(Math.Sin(u.Yaw), Math.Cos(u.Yaw), 0) * (u.T < 0.14 ? 7 : 1.5), 14); if ((u.T -= Dt) <= 0) { u.S = St2.Move; u.Cd = 0.75; Cue("swing", u.Mid); if (dist < 2.1 && Math.Abs(q.Z) < 1.6 && Math.Abs(Mth.Wrap(face - u.Yaw)) < 1.1) Hurt((u.Boss ? 34 : 16) * (u.WeakT > 0 ? 0.6 : 1), u.P); } break; }
                    { V3 w = u.See && dist < 6 && Math.Abs(q.Z) < 0.6 ? to : path; if (dist > 7 && u.See) w = (w + side * 0.55).Norm; if (dist < 1.3) w = default(V3); Body(u, w * sp, 9); u.Yaw = Mth.Turn(u.Yaw, w.Len > 0.1 ? Math.Atan2(w.X, w.Y) : face, 9 * Dt); if (dist < (u.Boss ? 2.3 : 1.9) && Math.Abs(q.Z) < 1.5 && u.Cd <= 0 && u.See) { u.S = St2.Wind; u.T = 0.42; Cue("wind", u.Mid, 0.42, 1); } } break;
                case Foe.Gunner:
                    u.Yaw = Mth.Turn(u.Yaw, u.See ? face : path.Len > 0.1 ? Math.Atan2(path.X, path.Y) : u.Yaw, 7 * Dt);
                    if (u.S == St2.Wind) { Body(u, default(V3), 8); if (!u.See && u.T > 0.2) { u.S = St2.Move; u.Cd = 0.3; break; } if ((u.T -= Dt) <= 0) { u.S = St2.Act; u.Burst = 3 + Diff / 2; u.T = 0; } break; }
                    if (u.S == St2.Act) { Body(u, side * 1.0, 8); if ((u.T -= Dt) <= 0) { if (u.Burst-- <= 0) { u.S = St2.Move; u.Cd = 1.3 + 1.2 * _r.D(); break; } u.T = 0.13; Fire(u, Lead(u, 27), 27, 10, 1.4, 0xFF9A3A); } break; }
                    { V3 w = !u.See || dist > 17 ? path : dist < 6.5 ? to * -0.8 + side * 0.5 : side * 0.8; Body(u, w * sp, 7); if (u.See && dist < 26 && u.Cd <= 0 && Token()) { u.S = St2.Wind; u.T = Diff == 2 ? 0.45 : 0.6; Cue("wind", u.Eye, u.T, 2); } } break;
                case Foe.Shield:
                    u.Yaw = Mth.Turn(u.Yaw, u.See ? face : path.Len > 0.1 ? Math.Atan2(path.X, path.Y) : u.Yaw, 2.1 * Dt);
                    if (u.S == St2.Wind) { Body(u, default(V3), 8); if ((u.T -= Dt) <= 0) { u.S = St2.Act; u.Burst = 2; u.T = 0; } u.Open = Math.Max(u.Open, 0.1); break; }
                    if (u.S == St2.Act) { u.Open = Math.Max(u.Open, 0.35); Body(u, default(V3), 8); if ((u.T -= Dt) <= 0) { if (u.Burst-- <= 0) { u.S = St2.Move; u.Cd = 1.9; break; } u.T = 0.3; Fire(u, Lead(u, 22), 22, 15, 1.0, 0xA58CFF, 0.13); } break; }
                    { V3 w = !u.See || dist > 7 ? path : dist < 2.6 ? default(V3) : to * 0.6; Body(u, w * sp, 6); if (dist < 2.2 && u.Cd <= 0 && Math.Abs(q.Z) < 1.5) { u.Cd = 1.4; Cue("swing", u.Mid); if (Math.Abs(Mth.Wrap(face - u.Yaw)) < 0.9) { Hurt(18, u.P); V.X += to.X * 9; V.Y += to.Y * 9; } } else if (u.See && dist < 20 && u.Cd <= 0 && Math.Abs(Mth.Wrap(face - u.Yaw)) < 0.3 && Token()) { u.S = St2.Wind; u.T = 0.6; Cue("wind", u.Eye, 0.6, 3); } } break;
                case Foe.Drone:
                    u.Yaw = Mth.Turn(u.Yaw, face, 6 * Dt); { double wz = Math.Max(P.Z, W.Ground(u.P.X, u.P.Y, 0.6, 99)) + 3.0 + Math.Sin(Time * 1.3 + u.Id) * 0.35; V3 w = u.S != St2.Move ? default(V3) : !u.See || dist > 13 ? to : dist < 7 ? to * -0.8 + side * 0.6 : side; w = w * sp; w.Z = Mth.Clamp((wz - u.P.Z) * 2.4, -4, 4); Fly(u, w); }
                    if (u.S == St2.Wind) { if ((u.T -= Dt) <= 0) { u.S = St2.Act; u.Burst = 2; u.T = 0; } } else if (u.S == St2.Act) { if ((u.T -= Dt) <= 0) { if (u.Burst-- <= 0) { u.S = St2.Move; u.Cd = 1.7 + _r.D(); break; } u.T = 0.2; Fire(u, Lead(u, 20), 20, 11, 0.8, 0xFF5AB0, 0.12); } } else if (u.See && dist < 22 && u.Cd <= 0 && Token()) { u.S = St2.Wind; u.T = 0.55; Cue("wind", u.Eye, 0.55, 4); } break;
                case Foe.Sniper:
                    if (u.S == St2.Wind) { V3 aim = P + new V3(0, 0, 1.15); double lag = u.T > 0.38 ? (Diff == 0 ? 2.6 : 4.5) : 0; u.Aim = u.Aim + (aim - u.Aim) * (1 - Math.Exp(-lag * Dt)); u.Yaw = Mth.Turn(u.Yaw, Math.Atan2(u.Aim.X - u.P.X, u.Aim.Y - u.P.Y), 6 * Dt); Body(u, default(V3), 9); if (!u.See && u.T > 0.5) { u.S = St2.Move; u.Cd = 1; break; } if ((u.T -= Dt) <= 0) { u.S = St2.Move; u.Cd = 2.4; V3 m = u.Muzzle, d = (u.Aim - m).Norm, n; double t = W.Ray(m, d, 120, out n); V3 a = P + new V3(0, 0, 0.3); double tc; if (Cap(m, d, P, 0.35, 1.5, 0.36, out tc) && tc < t) { Hurt(44, u.P); t = tc; } Cue("snipe", m, t, 0, d); u.Kick = 1; } break; }
                    u.Yaw = Mth.Turn(u.Yaw, face, 4 * Dt); Body(u, u.See ? (dist < 9 ? to * -1 : default(V3)) * sp : path * sp, 7); if (u.See && u.Cd <= 0 && dist > 5) { u.S = St2.Wind; u.T = Diff == 2 ? 1.15 : 1.5; u.Aim = P + new V3(0, 0, 1.15) + side * 1.5; Cue("wind", u.Eye, u.T, 5); } break;
                case Foe.Echo: EchoThink(u, q, dist, face, to, side, path); break;
            }
        }
        void Fly(Unit u, V3 want) { u.V.X = Mth.Damp(u.V.X, want.X, 4, Dt); u.V.Y = Mth.Damp(u.V.Y, want.Y, 4, Dt); u.V.Z = Mth.Damp(u.V.Z, want.Z, 5, Dt); u.P = u.P + u.V * Dt; if (W.Push(ref u.P.X, ref u.P.Y, 0.5, u.P.Z - 0.2, 0)) u.Side = -u.Side; double g = W.Ground(u.P.X, u.P.Y, 0.4, u.P.Z + 0.5); if (u.P.Z < g + 0.6) u.P.Z = g + 0.6; u.Walk += Dt; }

        // ── 미라주: 당신의 버릇대로 ──
        double EchoDash => Mth.Clamp(9 / Math.Max(0.8, (Past.Dash + Me.Dash) / Math.Max(1, (Past.Secs + Me.Secs) / 60)) * 1.6, 1.6, 5.5); double EchoJump => Mth.Clamp((Past.Jump + Me.Jump) / Math.Max(30, Past.Secs + Me.Secs), 0.02, 0.5);
        void EchoThink(Unit u, V3 q, double dist, double face, V3 to, V3 side, V3 path)
        {
            if (u.Safe) { u.T -= Dt; Body(u, default(V3), 8); u.Yaw = Mth.Turn(u.Yaw, face, 5 * Dt); if (u.T <= 0 && !W.Moving) { u.Safe = false; u.S = St2.Move; u.Cd = 0.4; Cue("echoon", u.Mid); } return; } int g = Style(u.Gun); double best = g == 2 ? 6 : g == 1 ? 9 : g == 4 ? 20 : 13; u.Yaw = Mth.Turn(u.Yaw, u.See ? face : path.Len > 0.1 ? Math.Atan2(path.X, path.Y) : face, 8 * Dt); u.DashCd -= Dt; u.NadeCd -= Dt; bool danger = Bombs.Any(b => b.Mine && (b.P - u.P).Len < 4.5) || u.Hurt > 0.8;
            V3 w = !u.See || dist > best + 4 ? path : dist < best - 3 ? to * -0.7 + side * 0.8 : side; if (u.Boost > 0) { u.Boost -= Dt; Body(u, u.Aim * 17, 40); } else { Body(u, w * u.Def.Speed * (u.S == St2.Act && g != 1 ? 0.55 : 1), 9); if (u.DashCd <= 0 && u.Ground && (danger || u.See && _r.Hit(0.01))) { u.DashCd = EchoDash; u.Boost = 0.18; V3 d = danger ? side : (side + to * (dist > best ? 0.7 : -0.7)).Norm; if (W.ToAt(u.P.X + d.X * 3.4, u.P.Y + d.Y * 3.4) <= World.Void) d = -d; if (W.ToAt(u.P.X + d.X * 3.4, u.P.Y + d.Y * 3.4) <= World.Void) d = default(V3); u.Aim = d; Cue("echodash", u.Mid, 0, 0, d); } if (u.Ground && u.See && _r.Hit(EchoJump * Dt)) { u.V.Z = 7.2; u.Ground = false; Cue("jump", u.P); } }
            if (u.NadeCd <= 0 && u.See && dist > 6 && dist < 24 && u.S == St2.Move) { u.NadeCd = Past.Nade + Me.Nade > 2 ? 7 : 13; V3 m = u.Eye, t = P + new V3(V.X, V.Y, 0) * 0.5 - m; double hz = t.Flat, tm = Mth.Clamp(hz / 15, 0.5, 1.4); Bombs.Add(new Bomb { P = m, V = new V3(t.X / tm, t.Y / tm, t.Z / tm + 10 * tm), T = tm + 0.55 }); Cue("throw", u.P, 1); }
            if (u.S == St2.Wind) { if (!u.See && u.T > 0.15) { u.S = St2.Move; u.Cd = 0.2; return; } if ((u.T -= Dt) <= 0) { u.S = St2.Act; u.T = 0; u.Burst = g == 0 ? 5 : g == 1 ? 14 : g == 2 ? 2 : g == 3 ? 7 : 1; } return; }
            if (u.S == St2.Act) { if ((u.T -= Dt) > 0) return; if (u.Burst-- <= 0) { u.S = St2.Move; u.Cd = (g == 1 ? 1.5 : g == 4 ? 1.1 : 1.0) * (u.Phase == 2 ? 0.7 : 1) * (Diff == 0 ? 1.4 : 1); return; } switch (g) { case 0: u.T = 0.2; Fire(u, Lead(u, 34), 34, 11, 0.9, 0x4FF0DE); break; case 1: u.T = 0.08; Fire(u, Lead(u, 30), 30, 6, 3.2, 0x4FF0DE); break; case 2: u.T = 0.6; for (int i = 0; i < 9; i++) Fire(u, Lead(u, 26), 26, 6, 5.5, 0x4FF0DE, 0.07); break; case 3: u.T = 0.11; Fire(u, Lead(u, 32), 32, 9, 1.8, 0x4FF0DE); break; default: Fire(u, Lead(u, 60), 60, 32, 0.2, 0x9FFFF4, 0.16); break; } return; }
            if (u.See && u.Cd <= 0 && dist < 34) { u.S = St2.Wind; u.T = g == 4 ? 0.75 : g == 2 ? 0.45 : 0.4; Cue("wind", u.Eye, u.T, 6); }
        }
        void EchoShift(Unit u)
        {
            u.Phase++; u.Safe = true; u.T = 3; u.S = St2.Move; u.Boost = 0; Cue("echoshift", u.Mid, u.Phase); Shots.Clear(); u.Gun = Fav(u.Phase == 1 ? 1 : 0); SetMap(u.Phase == 1 ? "throne2" : "throne3", false); if (W.ToAt(u.P.X, u.P.Y) <= World.Void || W.ToAt(u.P.X, u.P.Y) > 2.6) { V3 n = Near(-P); u.P = new V3(n.X, n.Y, Math.Max(u.P.Z, n.Z)); Cue("warp", u.P); } Refill(); if (u.Phase == 1) { SayL("다음 무기로 전환.", "Switching to your next weapon.", 1); Queue("R3 G1"); } else { SayL("도시를… 지켜야 한다.", "The city… must be protected.", 1); Queue("R3 D2"); }
        }
        void EchoDown(Unit u) { Echo = null; Ending = true; _queue.Clear(); foreach (var o in Foes) if (o != u && o.Hp > 0) { Cue("kill", o.Mid, 0, (int)o.Kind); o.Hp = 0; } Shots.Clear(); Phase = "exit"; PhaseT = 0; Score += (int)(Math.Max(0, St.Par * 1.5 - Time) * 10) + (int)Math.Max(0, 1500 - Taken * 5); Says.Clear(); Now = null; SayL("미라주 정지 확인. 해냈어요!", "MIRAGE is down. You did it!"); SayL("중앙의 빛이 심장부 스위치예요. 들어가서 도시를 깨워 주세요.", "The light in the centre is the switch. Step in and wake the city."); SetMap("throne", false); Cue("won", P); }
    }
    // St 라는 이름이 스테이지와 겹쳐 짧은 별명
    internal static class St2 { public const St Spawn = NowPlay.St.Spawn, Move = NowPlay.St.Move, Wind = NowPlay.St.Wind, Act = NowPlay.St.Act, Stun = NowPlay.St.Stun; }
}

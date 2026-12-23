// 여러 명이 함께 하는 규칙: 한 번에 한 사람의 상태를 Game 에 올려 두고(Use) 규칙을 돌린다. 혼자일 때는 바꿀 것이 없다.
// 방장이 규칙을 모두 돌리고, 참가자는 자기 움직임만 미리 계산한 뒤 방장이 보낸 상태에 맞춘다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NowPlay
{
    /// <summary>한 사람의 상태 (Game 에 올라가 있지 않은 동안 여기에 보관)</summary>
    internal sealed class Hero
    {
        public string Name = "", NameE; public string Show => NameE != null && NowKitEn() ? NameE : Name; public static Func<bool> NowKitEn = () => false; public int Team = 1; public Bot Brain; public int[] Want = new int[2]; public bool Ready, Placed, RandomBlade; public bool Gone, Far; public V3 Vis; public double VisYaw, VisPitch;      // Gone 나감 · Far 다른 컴퓨터에서 조작
        public V3 P, V, Safe, DashV; public double Yaw, Pitch, Hp = 100, HpMax = 100, HurtT = 99, KickP, KickY, AimK, Spread, StepUp, Bob, DashT, DashCd, MeleeT, NadeT, SwapT, FireT, ReloadT, ReloadMax, RushT, Air, Hover, Buf, JumpBuf, Coyote, Moved, Taken;
        public int DashN = 1, DashMax = 1, Jumps, Cur, Last, Nades = 2, NadeMax = 4, NextGun = -1, Kills, Heads, Fired, Hit, ShotN; public bool OnGround, Reloading, Dead, Guard;
        public bool[] Own = new bool[Arms.N]; public int[] Mag = new int[Arms.N], Res = new int[Arms.N], Used = new int[Arms.N], Att = new int[Arms.N]; public int Blade, SwingN, ComboN, BurstN, MomN; public bool OutM, Heavy; public double MeleeMax = 0.32, SpinK, ComboH; public Dictionary<string, int> Augs = new Dictionary<string, int>(); public Aug[] Offer; public Habit Me = new Habit();
        public double[] F = new double[Fx.N]; public int[] Sk = { 0, 0 }, SkN = new int[2], SkK = new int[2]; public double[] SkT = new double[2], Past = new double[160]; public V3 AnchorP, HookP; public bool AnchorOn; public Dictionary<string, double> Ax = new Dictionary<string, double>(); public int PastN, Money = 500, Deaths, VestN, OfferN, Turns, Learn; public double PastT, HpPlus, RespT, TurnTo;
    }
    /// <summary>참가자가 맞혔다고 알리는 것</summary>
    internal struct Claim { public int Id; public double Dmg; public bool Head, Knife, First; public V3 D; }

    /// <summary>쓰기와 읽기를 한 줄로 (순서가 어긋나지 않게)</summary>
    internal sealed class Ser
    {
        public BinaryWriter W; public BinaryReader R; public bool Read => R != null;
        public void D(ref double v) { if (R != null) { v = R.ReadDouble(); if (double.IsNaN(v) || double.IsInfinity(v)) throw new InvalidDataException(); } else W.Write(v); }
        public void F(ref double v) { if (R != null) { v = R.ReadSingle(); if (double.IsNaN(v) || double.IsInfinity(v)) throw new InvalidDataException(); } else W.Write((float)v); }
        public void I(ref int v) { if (R != null) v = R.ReadInt32(); else W.Write(v); } public void B(ref bool v) { if (R != null) v = R.ReadBoolean(); else W.Write(v); } public void S(ref string v) { if (R != null) v = R.ReadString(); else W.Write(v ?? ""); }
        public void Y(ref int v) { if (R != null) v = R.ReadSByte(); else W.Write((sbyte)v); } public void U(ref uint v) { if (R != null) v = R.ReadUInt32(); else W.Write(v); }
        public void D(ref V3 v) { D(ref v.X); D(ref v.Y); D(ref v.Z); } public void F(ref V3 v) { F(ref v.X); F(ref v.Y); F(ref v.Z); }
        public int N(int n, int max) { if (R != null) { n = R.ReadUInt16(); if (n > max) throw new InvalidDataException(); } else W.Write((ushort)n); return n; }
    }

    internal sealed partial class Game
    {
        public readonly List<Hero> Heroes = new List<Hero> { new Hero() }; public int Local; int _cur; readonly Cmd[] _solo = new Cmd[1]; public string NameOf(int i) => Heroes[i].Show; public bool Remote; bool _mute, _acting; public int NetQ, MapN; public V3 MapAt; public readonly List<Claim> Claims = new List<Claim>();
        public bool Multi => Heroes.Count > 1; bool Far => Heroes[_cur].Far; public int Here => Math.Max(1, Heroes.Count(h => !h.Gone));
        static void Sw<T>(ref T a, ref T b) { T t = a; a = b; b = t; }
        void Trade(Hero h)
        {
            Sw(ref P, ref h.P); Sw(ref V, ref h.V); Sw(ref Safe, ref h.Safe); Sw(ref _dashV, ref h.DashV); Sw(ref Yaw, ref h.Yaw); Sw(ref Pitch, ref h.Pitch); Sw(ref Hp, ref h.Hp); Sw(ref HpMax, ref h.HpMax); Sw(ref HurtT, ref h.HurtT); Sw(ref KickP, ref h.KickP); Sw(ref KickY, ref h.KickY); Sw(ref AimK, ref h.AimK); Sw(ref Spread, ref h.Spread); Sw(ref StepUp, ref h.StepUp); Sw(ref Bob, ref h.Bob); Sw(ref DashT, ref h.DashT); Sw(ref DashCd, ref h.DashCd); Sw(ref MeleeT, ref h.MeleeT); Sw(ref NadeT, ref h.NadeT); Sw(ref SwapT, ref h.SwapT); Sw(ref FireT, ref h.FireT); Sw(ref ReloadT, ref h.ReloadT); Sw(ref ReloadMax, ref h.ReloadMax); Sw(ref RushT, ref h.RushT); Sw(ref Air, ref h.Air); Sw(ref Hover, ref h.Hover); Sw(ref _buf, ref h.Buf); Sw(ref _jumpBuf, ref h.JumpBuf); Sw(ref _coyote, ref h.Coyote); Sw(ref _moved, ref h.Moved); Sw(ref Taken, ref h.Taken);
            Sw(ref DashN, ref h.DashN); Sw(ref DashMax, ref h.DashMax); Sw(ref Jumps, ref h.Jumps); Sw(ref Cur, ref h.Cur); Sw(ref Last, ref h.Last); Sw(ref Nades, ref h.Nades); Sw(ref NadeMax, ref h.NadeMax); Sw(ref NextGun, ref h.NextGun); Sw(ref Kills, ref h.Kills); Sw(ref Heads, ref h.Heads); Sw(ref Fired, ref h.Fired); Sw(ref Hit, ref h.Hit); Sw(ref ShotN, ref h.ShotN); Sw(ref OnGround, ref h.OnGround); Sw(ref Reloading, ref h.Reloading); Sw(ref Dead, ref h.Dead); Sw(ref Guard, ref h.Guard); Sw(ref Own, ref h.Own); Sw(ref Mag, ref h.Mag); Sw(ref Res, ref h.Res); Sw(ref UsedByGun, ref h.Used); Sw(ref Augs, ref h.Augs); Sw(ref Offer, ref h.Offer); Sw(ref Me, ref h.Me);
            Sw(ref Att, ref h.Att); Sw(ref Blade, ref h.Blade); Sw(ref SwingN, ref h.SwingN); Sw(ref ComboN, ref h.ComboN); Sw(ref BurstN, ref h.BurstN); Sw(ref MomN, ref h.MomN); Sw(ref OutM, ref h.OutM); Sw(ref Heavy, ref h.Heavy); Sw(ref MeleeMax, ref h.MeleeMax); Sw(ref SpinK, ref h.SpinK); Sw(ref ComboH, ref h.ComboH);
            Sw(ref F, ref h.F); Sw(ref Sk, ref h.Sk); Sw(ref SkN, ref h.SkN); Sw(ref SkK, ref h.SkK); Sw(ref SkT, ref h.SkT); Sw(ref _past, ref h.Past); Sw(ref _pastN, ref h.PastN); Sw(ref _pastT, ref h.PastT); Sw(ref AnchorP, ref h.AnchorP); Sw(ref HookP, ref h.HookP); Sw(ref AnchorOn, ref h.AnchorOn); Sw(ref Ax, ref h.Ax); Sw(ref Money, ref h.Money); Sw(ref Deaths, ref h.Deaths); Sw(ref VestN, ref h.VestN); Sw(ref OfferN, ref h.OfferN); Sw(ref Turns, ref h.Turns); Sw(ref TurnTo, ref h.TurnTo); Sw(ref HpPlus, ref h.HpPlus); Sw(ref RespT, ref h.RespT); Sw(ref _learn, ref h.Learn);
        }
        /// <summary>i 번째 사람을 Game 에 올림</summary>
        public void Use(int i) { if (i == _cur) return; Trade(Heroes[_cur]); _cur = i; Trade(Heroes[i]); }
        void Party(Action<int> f) { for (int i = 0; i < Heroes.Count; i++) { if (Heroes[i].Gone) continue; Use(i); f(i); } Use(Local); }
        public V3 At(int i) => i == _cur ? P : Heroes[i].P; public bool DeadAt(int i) => Heroes[i].Gone || (i == _cur ? Dead : Heroes[i].Dead); public int KillsOf(int i) => i == _cur ? Kills : Heroes[i].Kills; public double HpOf(int i) => i == _cur ? Hp / HpMax : Heroes[i].Hp / Heroes[i].HpMax;
        bool AnyAlive { get { for (int i = 0; i < Heroes.Count; i++) if (!DeadAt(i)) return true; return false; } } public bool Offering { get { for (int i = 0; i < Heroes.Count; i++) if (!Heroes[i].Gone && (i == _cur ? Offer : Heroes[i].Offer) != null) return true; return false; } }
        int Nearest(V3 p) { int b = Local; double d = 1e18; for (int i = 0; i < Heroes.Count; i++) { if (DeadAt(i)) continue; double q = (At(i) - p).Len; if (q < d) { d = q; b = i; } } return b; }
        int AnyHero() { int n = 0; for (int i = 0; i < Heroes.Count; i++) if (!DeadAt(i)) n++; if (n == 0) return Local; n = _r.Int(n); for (int i = 0; i < Heroes.Count; i++) if (!DeadAt(i) && n-- == 0) return i; return Local; }
        readonly V3[] _from = new V3[8]; void FlowAll() { if (!Multi) { W.Flow(P.X, P.Y); return; } int n = 0; for (int i = 0; i < Heroes.Count && n < 8; i++) if (!DeadAt(i)) _from[n++] = At(i); if (n > 0) W.Flow(_from, n, W.Dist); }
        void AddHeroes(int n) { for (int i = 1; i < n; i++) { Heroes.Add(new Hero()); Use(i); foreach (int g in St.Guns) Grant(g, true); Grant(1, true); Cur = Last = 1; SwapT = 0.4; Place(Spot(i)); } Use(0); }
        /// <summary>먼저 선 사람들과 겹치지 않는 시작 자리</summary>
        V3 Spot(int n) { V3 b = At(0), r = b; double bd = 1e18; for (int i = 0; i < World.N; i++) for (int j = 0; j < World.N; j++) { double z = W.To[i, j]; if (z <= World.Void || z > 1) continue; V3 p = new V3(World.Pos(i), World.Pos(j), z); double d = (p - b).Len; if (d >= bd) continue; bool ok = true; for (int k = 0; k < n; k++) ok &= (At(k) - p).Flat >= 1.9; if (ok) { bd = d; r = p; } } return r; }
        /// <summary>웨이브를 넘기면 쓰러진 사람이 동료 곁에서 다시 일어남</summary>
        void Revive() { if (!Multi) return; Party(i => { if (!Dead) return; V3 q = Near(At(Nearest(P)) + new V3(1.2, 0, 0)); P = Safe = q; V = default(V3); Dead = false; Hp = HpMax * 0.6; HurtT = 0; Hover = 0; DashT = 0; Air = 0; OnGround = true; Reloading = false; Cue("warp", P); Cue("revive", P); }); }
        /// <summary>접속이 끊긴 사람을 뺌</summary>
        public void Leave(int i) { if (i < 0 || i >= Heroes.Count || Heroes[i].Gone) return; Heroes[i].Gone = true; if (!Versus && !AnyAlive && !Lost) { Lost = true; Phase = "lost"; PhaseT = 0; } }
        /// <summary>몇 번째 총알인지로 정해지는 0~1 값 (방장과 참가자가 같은 반동을 계산하게)</summary>
        static double Fix(int n, int k) { uint h = unchecked((uint)n * 2654435761u + (uint)k * 0x9E3779B9u); h ^= h >> 15; h = unchecked(h * 0x85EBCA6Bu); h ^= h >> 13; h = unchecked(h * 0xC2B2AE35u); h ^= h >> 16; return h / 4294967296.0; }

        void Wound(Unit u, double dm, bool head, V3 d, bool knife, bool first)
        {
            if (Remote) { Claims.Add(new Claim { Id = u.Id, Dmg = dm, Head = head, Knife = knife, First = first, D = d }); u.Hurt = 1; return; } if (Far) return; Struck(u, dm, head, d, knife);
        }
        void Struck(Unit u, double dm, bool head, V3 d, bool knife) { _ap = !knife && G.Perk == Arms.PArmor; try { Damage(u, dm, head, d); } finally { _ap = false; } OnHit(u, dm, d, knife); if (knife) BladeHit(u, dm, d); } bool _ap;
        /// <summary>(방장) 참가자가 맞힌 것을 반영</summary>
        public void Accept(int who, Claim c)
        {
            if (Lost || who < 0 || who >= Heroes.Count || DeadAt(who) || !(c.Dmg >= 0)) return; Use(who); if (c.First) { Hit++; Me.Hits++; } var u = c.Id < 0 ? Versus && -1 - c.Id < Rivals.Count ? Rivals[-1 - c.Id] : null : Foes.Find(x => x.Id == c.Id); if (u != null && (u.HeroIx >= 0 ? !DeadAt(u.HeroIx) : u.Hp > 0)) { double dm = Math.Min(c.Dmg, 1500); Struck(u, dm, c.Head, c.D, c.Knife); } Use(Local);
        }
        public void PickFor(int who, int i) { if (who < 0 || who >= Heroes.Count) return; Use(who); Pick(i); Use(Local); }

        // ── 참가자 ──
        /// <summary>내 움직임은 바로, 나머지는 방장이 마지막으로 알려 준 대로 이어 감</summary>
        public void Guess(Cmd c)
        {
            Time += Dt; PhaseT += Dt; W.Tick(Dt); SyncRivals(); if (Phase == "fight" && TimeLeft > 0) TimeLeft -= Dt; if (!Dead) Player(c); else { V.Z -= 20 * Dt; double g = W.Ground(P.X, P.Y, 0.3, P.Z + 0.5); P.Z = Math.Max(g > World.Void ? g : -30, P.Z + V.Z * Dt); }
            foreach (var u in Foes) { u.Net = u.Net + u.V * Dt; u.P = new V3(Mth.Damp(u.P.X, u.Net.X, 22, Dt), Mth.Damp(u.P.Y, u.Net.Y, 22, Dt), Mth.Damp(u.P.Z, u.Net.Z, 26, Dt)); u.Yaw += Mth.Wrap(u.NetYaw - u.Yaw) * (1 - Math.Exp(-22 * Dt)); u.Walk += u.V.Flat * Dt; u.Hurt = Math.Max(0, u.Hurt - Dt * 6); u.Kick = Math.Max(0, u.Kick - Dt * 8); u.Open -= Dt; if (u.S == St2.Spawn || u.S == St2.Wind) u.T = Math.Max(0, u.T - Dt); }
            for (int i = 0; i < Heroes.Count; i++) { if (i == Local) continue; var h = Heroes[i]; h.P = h.P + h.V * Dt; h.Bob += h.OnGround ? h.V.Flat * Dt : 0; Show(h, Dt); }
            foreach (var s in Shots) { s.Old = s.P; double sp = s.V.Len * Dt; V3 n; if (W.Ray(s.P, s.V.Norm, sp, out n) < sp) s.Dead = true; s.P = s.P + s.V * Dt; } Shots.RemoveAll(s => s.Dead); foreach (var b in Bombs) { b.T -= Dt; b.Spin += Dt * 9; b.V.Z -= 20 * Dt; b.P = b.P + b.V * Dt; double g = W.At(b.P.X, b.P.Y) + 0.12; if (b.P.Z < g && b.P.Z > g - 0.8) { b.P.Z = g; b.V.Z = 0; } } foreach (var d in Drops) d.T += Dt; foreach (var z in Zones) { if (z.Delay > 0) z.Delay -= Dt; else z.T -= Dt; if (z.K == ZK.Wind) z.P = z.P + z.D * (5 * Dt); } foreach (var p in Pets) { p.P = p.P + p.V * Dt; p.Kick = Math.Max(0, p.Kick - Dt * 8); }
            if (Combo > 0 && (ComboT -= Dt) <= 0) Combo = 0; if (Now != null && (Now.T += Dt) > Now.Max) Now = null;
        }
        static void Show(Hero h, double dt) { V3 d = h.P - h.Vis; if (d.Len > 4) { h.Vis = h.P; h.VisYaw = h.Yaw; h.VisPitch = h.Pitch; return; } double k = 1 - Math.Exp(-20 * dt); h.Vis = h.Vis + d * k; h.VisYaw += Mth.Wrap(h.Yaw - h.VisYaw) * k; h.VisPitch += (h.Pitch - h.VisPitch) * k; }
        /// <summary>아직 방장이 처리하지 않은 내 입력을 다시 계산</summary>
        public void Replay(IEnumerable<Cmd> cs) { _mute = true; try { foreach (var c in cs) if (!Dead) Player(c); } finally { _mute = _acting = false; } }
        /// <summary>남의 화면에 보일 자리 (방장은 실제 자리, 참가자는 부드럽게 이은 자리)</summary>
        public V3 Seen(int i) => Remote ? Heroes[i].Vis : Heroes[i].P;

        /// <summary>한 사람의 상태. full = 본인에게 보내는 전부, 아니면 남이 보기에 필요한 것만</summary>
        static void One(Ser s, Hero h, bool full)
        {
            s.B(ref full); s.B(ref h.Gone); s.B(ref h.Dead); s.Y(ref h.Cur); s.I(ref h.Kills); s.I(ref h.Deaths); s.Y(ref h.Team); s.B(ref h.Ready); if (s.Read && (h.Cur < 0 || h.Cur >= Arms.N)) throw new InvalidDataException(); if (!full)
            {
                s.F(ref h.P); s.F(ref h.V); s.F(ref h.Yaw); s.F(ref h.Pitch); s.F(ref h.Hp); s.F(ref h.HpMax); s.F(ref h.HurtT); s.F(ref h.KickP); s.B(ref h.OnGround); bool of = h.Offer != null; s.B(ref of); if (s.Read) h.Offer = of ? h.Offer ?? new Aug[0] : null; foreach (int k in SeenFx) s.F(ref h.F[k]); double scl = s.Read ? 0 : h.Ax.TryGetValue("scl", out double q) ? q : 0, inv = s.Read ? 0 : h.Ax.TryGetValue("inv", out q) ? q : 0, gl = s.Read ? 0 : h.Ax.TryGetValue("glow", out q) ? q : 0; s.I(ref h.Att[h.Cur]); s.Y(ref h.Blade); s.B(ref h.OutM); s.F(ref h.MeleeT); s.F(ref h.MeleeMax); s.I(ref h.SwingN); s.F(ref h.AimK); s.B(ref h.Reloading); s.F(ref h.ReloadT); s.F(ref h.ReloadMax); if (s.Read) { h.Att[h.Cur] = Arms.Clean(h.Cur, h.Att[h.Cur]); if (h.Blade < 0 || h.Blade >= Arms.Blades.Length) throw new InvalidDataException(); } s.F(ref scl); s.F(ref inv); s.F(ref gl); if (s.Read) { h.Ax["scl"] = scl; h.Ax["inv"] = inv; h.Ax["glow"] = gl; } return;
            }
            s.D(ref h.P); s.D(ref h.V); s.D(ref h.Safe); s.D(ref h.DashV); s.D(ref h.Yaw); s.D(ref h.Pitch); s.D(ref h.Hp); s.D(ref h.HpMax); s.D(ref h.HurtT); s.D(ref h.KickP); s.D(ref h.KickY); s.D(ref h.AimK); s.D(ref h.Spread); s.D(ref h.StepUp); s.D(ref h.Bob); s.D(ref h.DashT); s.D(ref h.DashCd); s.D(ref h.MeleeT); s.D(ref h.NadeT); s.D(ref h.SwapT); s.D(ref h.FireT); s.D(ref h.ReloadT); s.D(ref h.ReloadMax); s.D(ref h.RushT); s.D(ref h.Air); s.D(ref h.Hover); s.D(ref h.Buf); s.D(ref h.JumpBuf); s.D(ref h.Coyote); s.F(ref h.Moved); s.F(ref h.Taken);
            s.Y(ref h.DashN); s.Y(ref h.DashMax); s.Y(ref h.Jumps); s.Y(ref h.Last); s.Y(ref h.Nades); s.Y(ref h.NadeMax); s.Y(ref h.NextGun); s.I(ref h.Heads); s.I(ref h.Fired); s.I(ref h.Hit); s.I(ref h.ShotN); s.B(ref h.OnGround); s.B(ref h.Reloading); s.B(ref h.Guard);
            for (int i = 0; i < Arms.N; i++) { s.B(ref h.Own[i]); bool any = h.Me.Gun[i] > 0; s.B(ref any); if (any) s.F(ref h.Me.Gun[i]); if (!h.Own[i]) continue; s.I(ref h.Mag[i]); s.I(ref h.Res[i]); s.I(ref h.Att[i]); if (s.Read) h.Att[i] = Arms.Clean(i, h.Att[i]); } s.Y(ref h.Blade); s.B(ref h.OutM); s.B(ref h.Heavy); s.D(ref h.MeleeMax); s.D(ref h.SpinK); s.D(ref h.ComboH); s.I(ref h.SwingN); s.Y(ref h.ComboN); s.Y(ref h.BurstN); s.Y(ref h.MomN); if (s.Read && (h.Blade < 0 || h.Blade >= Arms.Blades.Length)) throw new InvalidDataException(); s.F(ref h.Me.Dash); s.F(ref h.Me.Jump); s.F(ref h.Me.Nade); s.F(ref h.Me.Secs); s.F(ref h.Me.Shots); s.F(ref h.Me.Hits); if (s.Read && (h.NextGun < -1 || h.NextGun >= Arms.N)) throw new InvalidDataException();
            for (int i = 0; i < Fx.N; i++) s.D(ref h.F[i]); for (int i = 0; i < 2; i++) { s.I(ref h.Sk[i]); s.Y(ref h.SkN[i]); s.Y(ref h.SkK[i]); s.F(ref h.SkT[i]); } s.B(ref h.AnchorOn); s.D(ref h.HookP); s.I(ref h.Money); s.Y(ref h.VestN); s.Y(ref h.OfferN); s.I(ref h.Turns); s.D(ref h.TurnTo); s.F(ref h.RespT); s.F(ref h.HpPlus);
            int n = s.N(h.Augs.Count, 200); if (s.Read) { var keys = new List<string>(); for (int i = 0; i < n; i++) keys.Add(s.R.ReadByte().ToString()); if (keys.Count != h.Augs.Count || !keys.All(h.Augs.ContainsKey)) { h.Augs.Clear(); h.Ax.Clear(); foreach (var k in keys) { var a = NowPlay.Augs.Get(k); if (a == null) continue; h.Augs[k] = 1; foreach (var e in a.Spec) h.Ax[e.Key] = (h.Ax.TryGetValue(e.Key, out double o1) ? o1 : 0) + e.Value; } } } else foreach (var k in h.Augs.Keys) s.W.Write(byte.Parse(k));
            int o = s.N(h.Offer == null ? 0 : h.Offer.Length, 3); if (s.Read) { var a = new Aug[o]; for (int i = 0; i < o; i++) { a[i] = NowPlay.Augs.Get(s.R.ReadByte().ToString()); if (a[i] == null) throw new InvalidDataException(); } h.Offer = o == 0 ? null : h.Offer != null && h.Offer.SequenceEqual(a) ? h.Offer : a; } else for (int i = 0; i < o; i++) s.W.Write((byte)h.Offer[i].Id);
        }
        static readonly int[] SeenFx = { Fx.Inv, Fx.Abs, Fx.Cloak, Fx.Small, Fx.Seen, Fx.Blades, Fx.Saw, Fx.Stun };
        /// <summary>사람들의 상태를 who 에게 보낼 모양으로</summary>
        public void SyncHeroes(Ser s, int who)
        {
            int park = _cur; Trade(Heroes[_cur]); try { int hn = s.N(Heroes.Count, 8); if (hn != Heroes.Count) throw new InvalidDataException(); for (int i = 0; i < hn; i++) One(s, Heroes[i], i == who); } finally { Trade(Heroes[park]); }
        }
        /// <summary>모두에게 같은 상태</summary>
        public void Sync(Ser s)
        {
            s.D(ref Time); s.D(ref PhaseT); s.S(ref Phase); s.I(ref WaveN); s.I(ref Score); s.I(ref Combo); s.I(ref BestCombo); s.F(ref ComboT); s.B(ref Lost); s.B(ref Won); s.F(ref TimeLeft); s.Y(ref Winner); s.Y(ref RoundN); for (int i = 0; i < 3; i++) s.Y(ref RoundW[i]); int q = _queue.Count; s.I(ref q); if (s.Read) NetQ = q;
            int mn = MapN; string m = Map; V3 at = MapAt; double ck = W.Clock; s.I(ref mn); s.S(ref m); s.F(ref at); s.F(ref ck); if (s.Read) { string z; if (mn != MapN) { if (!Def.Maps.TryGetValue(m, out z)) throw new InvalidDataException(); MapN = mn; Map = m; W.Morph(World.Parse(z), false, at.X, at.Y); Over.Clear(); } if (W.Moving && Math.Abs(W.Clock - ck) > 0.1) W.Clock = ck; }
            int n = s.N(Over.Count, 300); if (s.Read) { var now = new Dictionary<int, double[]>(); for (int i = 0; i < n; i++) { int k = s.R.ReadInt32(); double a = s.R.ReadSingle(), b = s.R.ReadSingle(); if (k < 0 || !World.In(k / 100, k % 100)) throw new InvalidDataException(); now[k] = new[] { a, b }; if (!Over.ContainsKey(k)) W.Raise(k / 100, k % 100, b); } foreach (var o in Over) if (!now.ContainsKey(o.Key)) W.Raise(o.Key / 100, o.Key % 100, o.Value[0]); Over.Clear(); foreach (var o in now) Over[o.Key] = o.Value; } else foreach (var o in Over) { s.W.Write(o.Key); s.W.Write((float)o.Value[0]); s.W.Write((float)o.Value[1]); }
            n = s.N(Foes.Count, 200); var old = s.Read ? Foes.ToDictionary(u => u.Id) : null; if (s.Read) Foes.Clear(); for (int i = 0; i < n; i++)
            {
                var u = s.Read ? new Unit() : Foes[i]; s.I(ref u.Id); int k = (int)u.Kind, st = (int)u.S; s.Y(ref k); s.Y(ref st); if (s.Read) { if (k < 0 || k > 6 || st < 0 || st > 4) throw new InvalidDataException(); u.Kind = (Foe)k; u.S = (St)st; u.Def = Def.Foes[k]; } s.F(ref u.P); s.F(ref u.V); s.F(ref u.Aim); s.F(ref u.Yaw); s.F(ref u.Hp); s.F(ref u.Max); s.F(ref u.T); s.F(ref u.Hurt); s.F(ref u.Walk); s.F(ref u.Open); s.F(ref u.Kick); s.Y(ref u.Gun); s.Y(ref u.Phase); s.B(ref u.Safe); s.B(ref u.Boss); s.F(ref u.Size); s.F(ref u.SlowT); s.F(ref u.MarkT);
                if (s.Read) { u.Net = u.P; u.NetYaw = u.Yaw; Unit v; if (old.TryGetValue(u.Id, out v)) { if ((v.P - u.P).Len < 3) u.P = v.P; u.Yaw = v.Yaw; u.Walk = v.Walk; u.Hurt = Math.Max(u.Hurt, v.Hurt); } Foes.Add(u); }
            }
            n = s.N(Shots.Count, 2000); if (s.Read) Shots.Clear(); for (int i = 0; i < n; i++) { var u = s.Read ? new Shot() : Shots[i]; s.F(ref u.P); s.F(ref u.V); s.F(ref u.Size); s.U(ref u.Color); s.Y(ref u.Who); if (s.Read) { u.Old = u.P; Shots.Add(u); } }
            n = s.N(Bombs.Count, 200); if (s.Read) Bombs.Clear(); for (int i = 0; i < n; i++) { var u = s.Read ? new Bomb() : Bombs[i]; s.F(ref u.P); s.F(ref u.V); s.F(ref u.T); s.F(ref u.Spin); s.B(ref u.Mine); s.Y(ref u.Who); if (s.Read) Bombs.Add(u); }
            n = s.N(Drops.Count, 200); if (s.Read) Drops.Clear(); for (int i = 0; i < n; i++) { var u = s.Read ? new Drop() : Drops[i]; s.F(ref u.P); s.F(ref u.T); s.Y(ref u.Kind); if (s.Read) { if (u.Kind < 0 || u.Kind > 2) throw new InvalidDataException(); Drops.Add(u); } }
            n = s.N(Zones.Count, 200); if (s.Read) Zones.Clear(); for (int i = 0; i < n; i++) { var z = s.Read ? new Zone() : Zones[i]; s.I(ref z.Id); s.Y(ref z.Kind); s.Y(ref z.Who); s.F(ref z.P); s.F(ref z.D); s.F(ref z.R); s.F(ref z.T); s.F(ref z.Delay); if (s.Read) { if (z.Kind < 0 || z.Kind > (int)ZK.Wall || z.Who < 0 || z.Who >= Heroes.Count) throw new InvalidDataException(); Zones.Add(z); } }
            n = s.N(Pets.Count, 100); if (s.Read) Pets.Clear(); for (int i = 0; i < n; i++) { var z = s.Read ? new Pet() : Pets[i]; s.Y(ref z.Kind); s.Y(ref z.Who); s.F(ref z.P); s.F(ref z.V); s.F(ref z.Yaw); s.F(ref z.T); s.F(ref z.Kick); if (s.Read) { if (z.Who < 0 || z.Who >= Heroes.Count) throw new InvalidDataException(); Pets.Add(z); } }
            bool say = Now != null; s.B(ref say); if (say) { var w = s.Read ? new Say() : Now; s.S(ref w.Ko); s.S(ref w.En); s.F(ref w.T); s.F(ref w.Max); s.Y(ref w.Who); Now = w; } else if (s.Read) Now = null;
        }
        /// <summary>소리 · 효과 알림을 쓰거나 읽음. 참가자는 자기가 이미 낸 것을 거름</summary>
        public void SyncCues(Ser s, List<Ev> list)
        {
            int n = s.N(list.Count, 5000); for (int i = 0; i < n; i++) { var e = s.Read ? new Ev() : list[i]; s.S(ref e.Name); s.F(ref e.P); s.F(ref e.D); s.F(ref e.Val); s.I(ref e.I); s.Y(ref e.Who); s.B(ref e.Mine); if (s.Read && !(e.Mine && e.Who == Local) && Cues.Count < 2000) Cues.Add(e); }
        }
    }
}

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
        public string Name = ""; public bool Gone, Far; public V3 Vis; public double VisYaw, VisPitch;      // Gone 나감 · Far 다른 컴퓨터에서 조작
        public V3 P, V, Safe, DashV; public double Yaw, Pitch, Hp = 100, HpMax = 100, HurtT = 99, KickP, KickY, AimK, Spread, StepUp, Bob, DashT, DashCd, MeleeT, NadeT, SwapT, FireT, ReloadT, ReloadMax, RushT, Air, Hover, Buf, JumpBuf, Coyote, Moved, Taken;
        public int DashN = 1, DashMax = 1, Jumps, Cur, Last, Nades = 2, NadeMax = 4, NextGun = -1, Kills, Heads, Fired, Hit, ShotN; public bool OnGround, Reloading, Dead, Guard;
        public bool[] Own = new bool[5]; public int[] Mag = new int[5], Res = new int[5], Used = new int[5]; public Dictionary<string, int> Augs = new Dictionary<string, int>(); public Aug[] Offer; public Habit Me = new Habit();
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
        public readonly List<Hero> Heroes = new List<Hero> { new Hero() }; public int Local; int _cur; readonly Cmd[] _solo = new Cmd[1]; public bool Remote; bool _mute, _acting; public int NetQ, MapN, WantPick = -1; public V3 MapAt; public readonly List<Claim> Claims = new List<Claim>();
        public bool Multi => Heroes.Count > 1; bool Far => Heroes[_cur].Far; public int Here => Math.Max(1, Heroes.Count(h => !h.Gone));
        static void Sw<T>(ref T a, ref T b) { T t = a; a = b; b = t; }
        void Trade(Hero h)
        {
            Sw(ref P, ref h.P); Sw(ref V, ref h.V); Sw(ref Safe, ref h.Safe); Sw(ref _dashV, ref h.DashV); Sw(ref Yaw, ref h.Yaw); Sw(ref Pitch, ref h.Pitch); Sw(ref Hp, ref h.Hp); Sw(ref HpMax, ref h.HpMax); Sw(ref HurtT, ref h.HurtT); Sw(ref KickP, ref h.KickP); Sw(ref KickY, ref h.KickY); Sw(ref AimK, ref h.AimK); Sw(ref Spread, ref h.Spread); Sw(ref StepUp, ref h.StepUp); Sw(ref Bob, ref h.Bob); Sw(ref DashT, ref h.DashT); Sw(ref DashCd, ref h.DashCd); Sw(ref MeleeT, ref h.MeleeT); Sw(ref NadeT, ref h.NadeT); Sw(ref SwapT, ref h.SwapT); Sw(ref FireT, ref h.FireT); Sw(ref ReloadT, ref h.ReloadT); Sw(ref ReloadMax, ref h.ReloadMax); Sw(ref RushT, ref h.RushT); Sw(ref Air, ref h.Air); Sw(ref Hover, ref h.Hover); Sw(ref _buf, ref h.Buf); Sw(ref _jumpBuf, ref h.JumpBuf); Sw(ref _coyote, ref h.Coyote); Sw(ref _moved, ref h.Moved); Sw(ref Taken, ref h.Taken);
            Sw(ref DashN, ref h.DashN); Sw(ref DashMax, ref h.DashMax); Sw(ref Jumps, ref h.Jumps); Sw(ref Cur, ref h.Cur); Sw(ref Last, ref h.Last); Sw(ref Nades, ref h.Nades); Sw(ref NadeMax, ref h.NadeMax); Sw(ref NextGun, ref h.NextGun); Sw(ref Kills, ref h.Kills); Sw(ref Heads, ref h.Heads); Sw(ref Fired, ref h.Fired); Sw(ref Hit, ref h.Hit); Sw(ref ShotN, ref h.ShotN); Sw(ref OnGround, ref h.OnGround); Sw(ref Reloading, ref h.Reloading); Sw(ref Dead, ref h.Dead); Sw(ref Guard, ref h.Guard); Sw(ref Own, ref h.Own); Sw(ref Mag, ref h.Mag); Sw(ref Res, ref h.Res); Sw(ref UsedByGun, ref h.Used); Sw(ref Augs, ref h.Augs); Sw(ref Offer, ref h.Offer); Sw(ref Me, ref h.Me);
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
        public void Leave(int i) { if (i < 0 || i >= Heroes.Count || Heroes[i].Gone) return; Heroes[i].Gone = true; if (!AnyAlive && !Lost) { Lost = true; Phase = "lost"; PhaseT = 0; } }
        /// <summary>몇 번째 총알인지로 정해지는 0~1 값 (방장과 참가자가 같은 반동을 계산하게)</summary>
        static double Fix(int n, int k) { uint h = unchecked((uint)n * 2654435761u + (uint)k * 0x9E3779B9u); h ^= h >> 15; h = unchecked(h * 0x85EBCA6Bu); h ^= h >> 13; h = unchecked(h * 0xC2B2AE35u); h ^= h >> 16; return h / 4294967296.0; }

        void Wound(Unit u, double dm, bool head, V3 d, bool knife, bool first)
        {
            if (Remote) { Claims.Add(new Claim { Id = u.Id, Dmg = dm, Head = head, Knife = knife, First = first, D = d }); u.Hurt = 1; return; } if (Far) return; if (knife) Stagger(u, d); Damage(u, dm, head, d);
        }
        static void Stagger(Unit b, V3 f) { b.S = b.Kind == Foe.Echo || b.S == St2.Spawn ? b.S : St2.Stun; b.T = b.S == St2.Stun ? 0.5 : b.T; b.V = b.V + new V3(f.X, f.Y, 0) * 5; }
        /// <summary>(방장) 참가자가 맞힌 것을 반영</summary>
        public void Accept(int who, Claim c)
        {
            if (Lost || who < 0 || who >= Heroes.Count || DeadAt(who) || !(c.Dmg >= 0)) return; Use(who); if (c.First) { Hit++; Me.Hits++; } var u = Foes.Find(x => x.Id == c.Id); if (u != null && u.Hp > 0) { if (c.Knife) Stagger(u, c.D); Damage(u, Math.Min(c.Dmg, 500), c.Head, c.D); } Use(Local);
        }
        public void PickFor(int who, int i) { if (who < 0 || who >= Heroes.Count) return; Use(who); Pick(i); Use(Local); }

        // ── 참가자 ──
        /// <summary>내 움직임은 바로, 나머지는 방장이 마지막으로 알려 준 대로 이어 감</summary>
        public void Guess(Cmd c)
        {
            Time += Dt; PhaseT += Dt; W.Tick(Dt); if (!Dead) Player(c); else { V.Z -= 20 * Dt; double g = W.Ground(P.X, P.Y, 0.3, P.Z + 0.5); P.Z = Math.Max(g > World.Void ? g : -30, P.Z + V.Z * Dt); }
            foreach (var u in Foes) { u.Net = u.Net + u.V * Dt; u.P = new V3(Mth.Damp(u.P.X, u.Net.X, 22, Dt), Mth.Damp(u.P.Y, u.Net.Y, 22, Dt), Mth.Damp(u.P.Z, u.Net.Z, 26, Dt)); u.Yaw += Mth.Wrap(u.NetYaw - u.Yaw) * (1 - Math.Exp(-22 * Dt)); u.Walk += u.V.Flat * Dt; u.Hurt = Math.Max(0, u.Hurt - Dt * 6); u.Kick = Math.Max(0, u.Kick - Dt * 8); u.Open -= Dt; if (u.S == St2.Spawn || u.S == St2.Wind) u.T = Math.Max(0, u.T - Dt); }
            for (int i = 0; i < Heroes.Count; i++) { if (i == Local) continue; var h = Heroes[i]; h.P = h.P + h.V * Dt; h.Bob += h.OnGround ? h.V.Flat * Dt : 0; Show(h, Dt); }
            foreach (var s in Shots) { s.Old = s.P; double sp = s.V.Len * Dt; V3 n; if (W.Ray(s.P, s.V.Norm, sp, out n) < sp) s.Dead = true; s.P = s.P + s.V * Dt; } Shots.RemoveAll(s => s.Dead); foreach (var b in Bombs) { b.T -= Dt; b.Spin += Dt * 9; b.V.Z -= 20 * Dt; b.P = b.P + b.V * Dt; double g = W.At(b.P.X, b.P.Y) + 0.12; if (b.P.Z < g && b.P.Z > g - 0.8) { b.P.Z = g; b.V.Z = 0; } } foreach (var d in Drops) d.T += Dt;
            if (Combo > 0 && (ComboT -= Dt) <= 0) Combo = 0; if (Now != null && (Now.T += Dt) > Now.Max) Now = null;
        }
        static void Show(Hero h, double dt) { V3 d = h.P - h.Vis; if (d.Len > 4) { h.Vis = h.P; h.VisYaw = h.Yaw; h.VisPitch = h.Pitch; return; } double k = 1 - Math.Exp(-20 * dt); h.Vis = h.Vis + d * k; h.VisYaw += Mth.Wrap(h.Yaw - h.VisYaw) * k; h.VisPitch += (h.Pitch - h.VisPitch) * k; }
        /// <summary>아직 방장이 처리하지 않은 내 입력을 다시 계산</summary>
        public void Replay(IEnumerable<Cmd> cs) { _mute = true; try { foreach (var c in cs) if (!Dead) Player(c); } finally { _mute = _acting = false; } }
        /// <summary>남의 화면에 보일 자리 (방장은 실제 자리, 참가자는 부드럽게 이은 자리)</summary>
        public V3 Seen(int i) => Remote ? Heroes[i].Vis : Heroes[i].P;

        static void One(Ser s, Hero h)
        {
            s.B(ref h.Gone); s.D(ref h.P); s.D(ref h.V); s.D(ref h.Safe); s.D(ref h.DashV); s.D(ref h.Yaw); s.D(ref h.Pitch); s.D(ref h.Hp); s.D(ref h.HpMax); s.D(ref h.HurtT); s.D(ref h.KickP); s.D(ref h.KickY); s.D(ref h.AimK); s.D(ref h.Spread); s.D(ref h.StepUp); s.D(ref h.Bob); s.D(ref h.DashT); s.D(ref h.DashCd); s.D(ref h.MeleeT); s.D(ref h.NadeT); s.D(ref h.SwapT); s.D(ref h.FireT); s.D(ref h.ReloadT); s.D(ref h.ReloadMax); s.D(ref h.RushT); s.D(ref h.Air); s.D(ref h.Hover); s.D(ref h.Buf); s.D(ref h.JumpBuf); s.D(ref h.Coyote); s.F(ref h.Moved); s.F(ref h.Taken);
            s.Y(ref h.DashN); s.Y(ref h.DashMax); s.Y(ref h.Jumps); s.Y(ref h.Cur); s.Y(ref h.Last); s.Y(ref h.Nades); s.Y(ref h.NadeMax); s.Y(ref h.NextGun); s.I(ref h.Kills); s.I(ref h.Heads); s.I(ref h.Fired); s.I(ref h.Hit); s.I(ref h.ShotN); s.B(ref h.OnGround); s.B(ref h.Reloading); s.B(ref h.Dead); s.B(ref h.Guard);
            for (int i = 0; i < 5; i++) { s.B(ref h.Own[i]); s.I(ref h.Mag[i]); s.I(ref h.Res[i]); s.F(ref h.Me.Gun[i]); } s.F(ref h.Me.Dash); s.F(ref h.Me.Jump); s.F(ref h.Me.Nade); s.F(ref h.Me.Secs); s.F(ref h.Me.Shots); s.F(ref h.Me.Hits); if (s.Read && (h.Cur < 0 || h.Cur > 4 || h.NextGun < -1 || h.NextGun > 4)) throw new InvalidDataException();
            for (int i = 0; i < Def.Augs.Length; i++) { int n; h.Augs.TryGetValue(Def.Augs[i].Id, out n); s.Y(ref n); if (s.Read) { if (n > 0) h.Augs[Def.Augs[i].Id] = n; else h.Augs.Remove(Def.Augs[i].Id); } }
            int o = s.N(h.Offer == null ? 0 : h.Offer.Length, 3); if (s.Read) { var a = new Aug[o]; for (int i = 0; i < o; i++) a[i] = Def.Augs[s.R.ReadByte()]; h.Offer = o == 0 ? null : h.Offer != null && h.Offer.SequenceEqual(a) ? h.Offer : a; } else for (int i = 0; i < o; i++) s.W.Write((byte)Array.IndexOf(Def.Augs, h.Offer[i]));
        }
        /// <summary>보이는 모든 상태를 쓰거나 읽음</summary>
        public void Sync(Ser s)
        {
            int park = _cur; Trade(Heroes[_cur]); try { int hn = s.N(Heroes.Count, 8); if (hn != Heroes.Count) throw new InvalidDataException(); foreach (var h in Heroes) One(s, h); } finally { Trade(Heroes[park]); }
            s.D(ref Time); s.D(ref PhaseT); s.S(ref Phase); s.I(ref WaveN); s.I(ref Score); s.I(ref Combo); s.I(ref BestCombo); s.F(ref ComboT); s.B(ref Lost); int q = _queue.Count; s.I(ref q); if (s.Read) NetQ = q;
            int mn = MapN; string m = Map; V3 at = MapAt; double ck = W.Clock; s.I(ref mn); s.S(ref m); s.F(ref at); s.F(ref ck); if (s.Read) { string z; if (mn != MapN) { if (!Def.Maps.TryGetValue(m, out z)) throw new InvalidDataException(); MapN = mn; Map = m; W.Morph(World.Parse(z), false, at.X, at.Y); } if (W.Moving && Math.Abs(W.Clock - ck) > 0.1) W.Clock = ck; }
            int n = s.N(Foes.Count, 200); var old = s.Read ? Foes.ToDictionary(u => u.Id) : null; if (s.Read) Foes.Clear(); for (int i = 0; i < n; i++)
            {
                var u = s.Read ? new Unit() : Foes[i]; s.I(ref u.Id); int k = (int)u.Kind, st = (int)u.S; s.Y(ref k); s.Y(ref st); if (s.Read) { if (k < 0 || k > 6 || st < 0 || st > 4) throw new InvalidDataException(); u.Kind = (Foe)k; u.S = (St)st; u.Def = Def.Foes[k]; } s.F(ref u.P); s.F(ref u.V); s.F(ref u.Aim); s.F(ref u.Yaw); s.F(ref u.Hp); s.F(ref u.Max); s.F(ref u.T); s.F(ref u.Hurt); s.F(ref u.Walk); s.F(ref u.Open); s.F(ref u.Kick); s.Y(ref u.Gun); s.Y(ref u.Phase); s.B(ref u.Safe);
                if (s.Read) { u.Net = u.P; u.NetYaw = u.Yaw; Unit v; if (old.TryGetValue(u.Id, out v)) { if ((v.P - u.P).Len < 3) u.P = v.P; u.Yaw = v.Yaw; u.Walk = v.Walk; u.Hurt = Math.Max(u.Hurt, v.Hurt); } Foes.Add(u); }
            }
            n = s.N(Shots.Count, 2000); if (s.Read) Shots.Clear(); for (int i = 0; i < n; i++) { var u = s.Read ? new Shot() : Shots[i]; s.F(ref u.P); s.F(ref u.V); s.F(ref u.Size); s.U(ref u.Color); if (s.Read) { u.Old = u.P; Shots.Add(u); } }
            n = s.N(Bombs.Count, 200); if (s.Read) Bombs.Clear(); for (int i = 0; i < n; i++) { var u = s.Read ? new Bomb() : Bombs[i]; s.F(ref u.P); s.F(ref u.V); s.F(ref u.T); s.F(ref u.Spin); s.B(ref u.Mine); s.Y(ref u.Who); if (s.Read) Bombs.Add(u); }
            n = s.N(Drops.Count, 200); if (s.Read) Drops.Clear(); for (int i = 0; i < n; i++) { var u = s.Read ? new Drop() : Drops[i]; s.F(ref u.P); s.F(ref u.T); s.Y(ref u.Kind); if (s.Read) { if (u.Kind < 0 || u.Kind > 2) throw new InvalidDataException(); Drops.Add(u); } }
            bool say = Now != null; s.B(ref say); if (say) { var w = s.Read ? new Say() : Now; s.S(ref w.Ko); s.S(ref w.En); s.F(ref w.T); s.F(ref w.Max); s.Y(ref w.Who); Now = w; } else if (s.Read) Now = null;
        }
        /// <summary>소리 · 효과 알림을 쓰거나 읽음. 참가자는 자기가 이미 낸 것을 거름</summary>
        public void SyncCues(Ser s, List<Ev> list)
        {
            int n = s.N(list.Count, 5000); for (int i = 0; i < n; i++) { var e = s.Read ? new Ev() : list[i]; s.S(ref e.Name); s.F(ref e.P); s.F(ref e.D); s.F(ref e.Val); s.I(ref e.I); s.Y(ref e.Who); s.B(ref e.Mine); if (s.Read && !(e.Mine && e.Who == Local) && Cues.Count < 2000) Cues.Add(e); }
        }
    }
}

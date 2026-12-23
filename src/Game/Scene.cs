// 게임 장면 그리기: 전장 · 봇 · 손에 든 총 · 빛과 조각. 모든 모양은 코드로 만든 것.
using System;
using System.Collections.Generic;
using System.Linq;

namespace NowPlay
{
    internal sealed class Scene
    {
        sealed class Theme { public uint Floor, Low, High, Wall, Accent, Lo, Hi, SunC, AmbU, AmbD; public double SunI, AmbI, Fog; public V3 Sun; }
        static readonly Theme[] Th =
        {
            new Theme { Floor = 0xAEB8C8, Low = 0xD9DFE8, High = 0xC4CCD8, Wall = 0x8C97AB, Accent = 0x3F7BFF, Lo = 0x5A6C92, Hi = 0x1B2A55, SunC = 0xFFF2DC, AmbU = 0xA9B9DC, AmbD = 0x6E7690, SunI = 1.15, AmbI = 0.62, Fog = 0.006, Sun = new V3(-0.45, -0.35, 0.82) },
            new Theme { Floor = 0xC2A47C, Low = 0xE2C79E, High = 0xD3B488, Wall = 0x9C7B5A, Accent = 0xFFB347, Lo = 0xB0714A, Hi = 0x2A2348, SunC = 0xFFD9A0, AmbU = 0xB09AB8, AmbD = 0x7A5B50, SunI = 1.35, AmbI = 0.55, Fog = 0.007, Sun = new V3(0.6, -0.25, 0.62) },
            new Theme { Floor = 0x8F87A6, Low = 0xB9AECF, High = 0xA398BC, Wall = 0x675E82, Accent = 0xFF5C93, Lo = 0x7A3A63, Hi = 0x180F33, SunC = 0xFFC6CF, AmbU = 0x9A86C8, AmbD = 0x5A3F66, SunI = 0.95, AmbI = 0.66, Fog = 0.008, Sun = new V3(-0.3, 0.6, 0.7) },
            new Theme { Floor = 0x86A39F, Low = 0xB4CEC8, High = 0x9CB9B3, Wall = 0x5C7A78, Accent = 0x3FE8A8, Lo = 0x2F6A66, Hi = 0x0C1F33, SunC = 0xE6FFF0, AmbU = 0x86B8C0, AmbD = 0x3C5E60, SunI = 1.0, AmbI = 0.62, Fog = 0.008, Sun = new V3(0.35, 0.5, 0.75) },
            new Theme { Floor = 0x6C7AA8, Low = 0x98A8D8, High = 0x7F8FC2, Wall = 0x44528A, Accent = 0x7DF5E6, Lo = 0x24408F, Hi = 0x070B1E, SunC = 0xCFE4FF, AmbU = 0x7C92D8, AmbD = 0x364888, SunI = 0.95, AmbI = 0.68, Fog = 0.008, Sun = new V3(-0.5, 0.2, 0.8) },
        };
        readonly Gfx _x; public readonly Batch Ground = new Batch(60000), Dyn = new Batch(120000), Glass = new Batch(6000), View = new Batch(8000); int _ver = -1, _look = -1; World _w; readonly Look _k = new Look(); public bool Calm; Theme T0;
        struct Pt { public V3 P, V; public double L, Max, S, G; public uint C; public int Kind; } readonly List<Pt> _pt = new List<Pt>(); struct Chunk { public V3 P, V; public double L, S, A, B, Va; public uint C; public double Glow; } readonly List<Chunk> _ch = new List<Chunk>(); struct Ln { public V3 A, B; public double L, Max, W; public uint C; } readonly List<Ln> _ln = new List<Ln>(); struct Fl { public V3 P; public double L, Max, R, I; public uint C; } readonly List<Fl> _fl = new List<Fl>(); readonly Random _r = new Random(3);
        // 총 움직임
        public double Kick, Sway, SwayP, Slide, Muzzle, Shake, Throw; double _lastYaw, _lastPitch, _bob, _t; public V3 MuzzleAt;
        public Scene(Gfx x) { _x = x; } public uint Accent => T0?.Accent ?? 0x7DF5E6;
        public void Reset() { _pt.Clear(); _ch.Clear(); _ln.Clear(); _fl.Clear(); _ver = -1; Kick = Shake = Muzzle = Slide = 0; } public void Lost() { foreach (var b in new[] { Ground, Dyn, Glass, View }) _x.Drop(b); _ver = -1; }
        double R(double a, double b) => a + (b - a) * _r.NextDouble(); V3 Rv() => new V3(R(-1, 1), R(-1, 1), R(-1, 1));

        // ── 소식 → 효과 ──
        public void Puff(V3 p, int n, double sp, uint c, double size, double life, double g = 9, V3 dir = default(V3)) { if (Calm) n = (n + 1) / 2; for (int i = 0; i < n && _pt.Count < 900; i++) { double l = life * R(0.5, 1.1); _pt.Add(new Pt { P = p, V = Rv() * sp + dir * (sp * R(0.4, 1.3)), L = l, Max = l, S = size * R(0.6, 1.2), C = c, G = g }); } }
        public void Flash(V3 p, double r, uint c, double i, double life) { _fl.Add(new Fl { P = p, R = r, C = c, I = Calm ? i * 0.45 : i, L = life, Max = life }); }
        void Debris(V3 p, uint c, int n, V3 dir, double sp) { for (int i = 0; i < n && _ch.Count < 260; i++) _ch.Add(new Chunk { P = p + Rv() * 0.3, V = Rv() * sp + dir * sp * 0.9 + new V3(0, 0, R(1, 4)), L = R(0.7, 1.5), S = R(0.07, 0.22), A = R(0, 6), B = R(0, 6), Va = R(-9, 9), C = i % 4 == 0 ? c : i % 2 == 0 ? 0xD4DAE4u : 0x4A5262u, Glow = i % 4 == 0 ? 0.7 : 0 }); }
        V3 _muzO;
        /// <summary>멀티 플레이: 동료가 낸 효과 (내 손 · 내 화면 흔들림은 건드리지 않음)</summary>
        public void Other(Ev e, Game g)
        {
            switch (e.Name) { case "shot": _muzO = e.P + e.D * 0.6 + new V3(0, 0, -0.25); Flash(_muzO, 7, 0xFFC070, 1.5, 0.06); break; case "trace": if (e.Val < 6) _ln.Add(new Ln { A = _muzO, B = e.P, L = 0.07, Max = 0.07, W = e.I == 4 ? 0.035 : 0.018, C = 0xFFE2A8 }); break; case "hurt": case "land": case "throw": break; default: On(e, g, true); break; }
        }
        public void On(Ev e, Game g, bool first)
        {
            switch (e.Name)
            {
                case "shot": Kick = Math.Min(1.4, Kick + (e.I == 2 ? 1.2 : e.I == 4 ? 1.0 : e.I == 0 ? 0.7 : 0.42)); Muzzle = 1; Slide = 1; Shake += e.I == 2 ? 0.32 : e.I == 4 ? 0.22 : 0.06; if (!first) MuzzleAt = e.P + e.D * 0.6 + new V3(0, 0, -0.25); Flash(MuzzleAt, 7, 0xFFC070, 1.5, 0.06); break;
                case "trace": if (e.Val < 6) _ln.Add(new Ln { A = MuzzleAt, B = e.P, L = 0.07, Max = 0.07, W = e.I == 4 ? 0.035 : 0.018, C = 0xFFE2A8 }); break;
                case "spark": if (e.Val < 4) { Puff(e.P, 5, 3, 0xFFD090, 0.05, 0.35, 9, e.D); _pt.Add(new Pt { P = e.P + e.D * 0.02, L = 0.25, Max = 0.25, S = 0.14, C = 0xFFE0B0 }); } break;
                case "hit": case "bit": Puff(e.P, 4, 2.5, 0xFFF0D0, 0.05, 0.25, 9, -e.D); break; case "hithead": Puff(e.P, 10, 4, 0xFFFFFF, 0.06, 0.35, 9, -e.D); break; case "block": Puff(e.P, 8, 4, 0xB49CFF, 0.06, 0.3, 9, -e.D); Flash(e.P, 3, 0x9A7BFF, 1, 0.1); break;
                case "kill": { uint c = Def.Foes[e.I].Color; Debris(e.P, c, e.I == 0 ? 8 : e.I == 6 ? 60 : 16, e.D, 3.4); Puff(e.P, 14, 4, c, 0.08, 0.6, 4); Flash(e.P, 6, c, 1.6, 0.18); _pt.Add(new Pt { P = e.P, L = 0.3, Max = 0.3, S = 1.6, C = c, Kind = 1 }); break; }
                case "foeshot": Flash(e.P, 5, Def.Foes[e.I].Color, 1.1, 0.06); _pt.Add(new Pt { P = e.P, L = 0.07, Max = 0.07, S = 0.4, C = Def.Foes[e.I].Color }); break; case "zap": Puff(e.P, 5, 2.5, 0xFFB070, 0.05, 0.3, 6, e.D); break;
                case "snipe": _ln.Add(new Ln { A = e.P, B = e.P + e.D * e.Val, L = 0.3, Max = 0.3, W = 0.05, C = 0xFFD23A }); Flash(e.P, 9, 0xFFD23A, 2, 0.12); Puff(e.P + e.D * e.Val, 14, 4, 0xFFD23A, 0.07, 0.4); break;
                case "boom": Puff(e.P + new V3(0, 0, 0.3), 46, 8, 0xFFA040, 0.16, 0.6, 5); Puff(e.P, 20, 5, 0xFFE8B0, 0.22, 0.3, 0); Flash(e.P + new V3(0, 0, 0.8), e.Val * 2.4, 0xFFA050, 3.2, 0.3); _pt.Add(new Pt { P = e.P + new V3(0, 0, 0.2), L = 0.35, Max = 0.35, S = e.Val, C = 0xFFB060, Kind = 3 }); Shake += Math.Max(0, 0.9 - (e.P - g.P).Len * 0.05); break;
                case "arc": _ln.Add(new Ln { A = e.D, B = e.P, L = 0.18, Max = 0.18, W = 0.06, C = 0x8FD8FF }); break;
                case "spawn": case "warp": Flash(e.P + new V3(0, 0, 1), 6, e.Name == "warp" ? T0.Accent : Def.Foes[e.I].Color, 1.4, 0.6); _ln.Add(new Ln { A = e.P, B = e.P + new V3(0, 0, 7), L = 0.8, Max = 0.8, W = 0.45, C = e.Name == "warp" ? T0.Accent : Def.Foes[e.I].Color }); break;
                case "echodash": case "dash": Puff(e.P + new V3(0, 0, 0.8), 14, 2, 0x7DF5E6, 0.07, 0.4, 0, -e.D * 2); break; case "echoshift": Flash(e.P, 20, 0x4FF0DE, 3, 0.8); Puff(e.P, 60, 9, 0x4FF0DE, 0.1, 1, 0); Shake += 0.6; break; case "node": Puff(e.P + new V3(0, 0, 1.6), 50, 6, T0.Accent, 0.1, 1, 2); Flash(e.P + new V3(0, 0, 2), 14, T0.Accent, 3, 0.7); break;
                case "pick": Puff(e.P, 8, 2, DropC[e.I], 0.06, 0.4, 0); break; case "morph": Shake += 0.5; break; case "hurt": Shake += Math.Min(0.7, e.Val * 0.02); break; case "land": Shake += Math.Min(0.2, e.Val * 0.012); break; case "throw": Throw = e.Val == 0 ? 1 : Throw; break;
            }
        }
        public void Tick(double dt, bool calmShake)
        {
            _t += dt; for (int i = _pt.Count - 1; i >= 0; i--) { var p = _pt[i]; p.L -= dt; if (p.L <= 0) { _pt.RemoveAt(i); continue; } p.V.Z -= p.G * dt; p.P = p.P + p.V * dt; _pt[i] = p; } for (int i = _ln.Count - 1; i >= 0; i--) { var p = _ln[i]; p.L -= dt; if (p.L <= 0) _ln.RemoveAt(i); else _ln[i] = p; } for (int i = _fl.Count - 1; i >= 0; i--) { var p = _fl[i]; p.L -= dt; if (p.L <= 0) _fl.RemoveAt(i); else _fl[i] = p; }
            for (int i = _ch.Count - 1; i >= 0; i--) { var p = _ch[i]; p.L -= dt; if (p.L <= 0) { _ch.RemoveAt(i); continue; } p.V.Z -= 16 * dt; p.P = p.P + p.V * dt; p.A += p.Va * dt; p.B += p.Va * 0.7 * dt; double z = _w == null ? -99 : _w.At(p.P.X, p.P.Y) + p.S * 0.5; if (p.P.Z < z && p.P.Z > z - 0.6) { p.P.Z = z; p.V = new V3(p.V.X * 0.6, p.V.Y * 0.6, -p.V.Z * 0.35); p.Va *= 0.5; } _ch[i] = p; }
            Kick = Mth.Damp(Kick, 0, 13, dt); Muzzle = Math.Max(0, Muzzle - dt * 22); Slide = Math.Max(0, Slide - dt * 11); Shake = Math.Min(1, Mth.Damp(Shake, 0, 7, dt)); if (calmShake) Shake = 0; Throw = Math.Max(0, Throw - dt * 2.4);
        }
        /// <summary>폭발 · 피격으로 화면이 흔들리는 정도</summary>
        public void ShakeCam(Cam c) { if (Shake < 0.01) return; double s = Shake * Shake * 0.05; c.Yaw += Math.Sin(_t * 71) * s; c.Pitch += Math.Sin(_t * 83 + 1) * s; c.Roll += Math.Sin(_t * 59 + 2) * s * 0.8; }

        // ── 전장 ──
        void Build(World w, int look)
        {
            if (w == _w && _ver == w.Version && look == _look) return; _w = w; _ver = w.Version; _look = look; var t = T0; var b = Ground; b.Clear(); const int N = World.N; Func<int, int, double> z = (i, j) => World.In(i, j) ? w.Z[i, j] : World.Void;
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++)
                {
                    double h = w.Z[i, j]; if (h <= World.Void + 0.5) continue; double x0 = (i - N / 2) * 2, y0 = (j - N / 2) * 2, x1 = x0 + 2, y1 = y0 + 2, to = w.To[i, j] <= World.Void ? h : w.To[i, j]; uint c = to >= 2.7 ? t.Wall : to >= 1.2 ? t.High : to >= 0.8 ? t.Low : t.Floor; bool wall = to >= 2.7; double wn = w.Warn[i, j]; double glow = 0; if (wn > 0) { c = 0xFF3B30; glow = Calm ? 0.12 : 0.10 + 0.10 * Math.Sin(wn * 9); }
                    b.Col(c, 0.32, glow, 0); Func<int, int, double> ao = (a, d) => { int n = 0; if (z(i + a, j) > h + 0.3) n++; if (z(i, j + d) > h + 0.3) n++; if (z(i + a, j + d) > h + 0.3) n++; return 1 - 0.19 * n; };
                    b.QuadAo(new V3(x0, y0, h), new V3(x1, y0, h), new V3(x1, y1, h), new V3(x0, y1, h), new V3(0, 0, 1), ao(-1, -1), ao(1, -1), ao(1, 1), ao(-1, 1));
                    for (int s = 0; s < 4; s++)
                    {
                        int di = s == 0 ? 1 : s == 1 ? -1 : 0, dj = s == 2 ? 1 : s == 3 ? -1 : 0; double nz = z(i + di, j + dj); if (nz >= h - 0.01) continue; bool vd = nz <= h - 13; double lo = vd ? h - 13 : nz; V3 n = new V3(di, dj, 0), p, q; if (s == 0) { p = new V3(x1, y0, 0); q = new V3(x1, y1, 0); } else if (s == 1) { p = new V3(x0, y1, 0); q = new V3(x0, y0, 0); } else if (s == 2) { p = new V3(x1, y1, 0); q = new V3(x0, y1, 0); } else { p = new V3(x0, y0, 0); q = new V3(x1, y0, 0); }
                        V3 Z(V3 v, double k) => new V3(v.X, v.Y, k); b.Col(c, 0.28, glow, 0); double k0 = vd ? 0.35 : 0.62; b.QuadAo(Z(p, lo), Z(q, lo), Z(q, h), Z(p, h), n, k0, k0, 1, 1); double d = h - nz; if (d < 0.7) continue;
                        // 가장자리 빛줄
                        V3 o = n * 0.012; double e0 = wall ? h - 0.42 : h - 0.10, e1 = wall ? h - 0.34 : h - 0.045; b.Col(wn > 0 ? 0xFF5040 : t.Accent, 0.2, wall ? 0.75 : vd && to < 0.6 ? 0.9 : 0.5, 1); b.QuadN(Z(p, e0) + o, Z(q, e0) + o, Z(q, e1) + o, Z(p, e1) + o, n);
                    }
                }
            b.Dirty = true;
        }

        // ── 봇 · 사람 ──
        static readonly uint[] DropC = { 0xFFC84A, 0x5CF08A, 0xFF8A4A };
        /// <summary>두 발로 걷는 몸. look: 몸 색 · 어두운 부분 · 빛</summary>
        void Man(Batch b, V3 p, double yaw, double pitch, double walk, double speed, uint body, uint dark, uint light, double glow, double hurt, double wide, double aim, double kick, int gun, double crouch = 0)
        {
            Func<uint, uint> h = c => hurt <= 0 ? c : Mix(c, 0xFFFFFF, hurt * 0.75); double s = Math.Sin(walk * 2.6) * Math.Min(1, speed / 4), cs = Math.Abs(Math.Cos(walk * 2.6)) * Math.Min(1, speed / 4) * 0.05; b.Push().Move(p).Yaw(yaw).Move(0, 0, cs - crouch * 0.25);
            for (int k = -1; k <= 1; k += 2) { b.Push().Move(k * 0.13 * wide, 0, 0.86).Pitch(k * s * 0.75); b.Col(h(dark), 0.4).Box(0, 0, -0.20, 0.17 * wide, 0.20, 0.42, 0.03); b.Move(0, 0, -0.40).Pitch(-Math.Max(0, -k * s) * 0.9 - 0.05); b.Col(h(body), 0.45).Box(0, 0.01, -0.18, 0.18 * wide, 0.21, 0.36, 0.035); b.Col(light, 0.3, glow * 0.4).Box(0, 0.115, -0.10, 0.06, 0.012, 0.10); b.Col(h(dark), 0.3).Box(0, 0.05, -0.42, 0.18 * wide, 0.32, 0.10, 0.03); b.Pop(); }
            b.Move(0, 0, 0.88).Pitch(-0.05 * Math.Min(1, speed / 4)); b.Col(h(dark), 0.35).Box(0, 0, 0.04, 0.34 * wide, 0.22, 0.16, 0.03); b.Col(h(body), 0.5).Box(0, 0, 0.36, 0.50 * wide, 0.29, 0.50, 0.07); b.Col(h(dark), 0.4).Box(0, 0.135, 0.42, 0.26 * wide, 0.05, 0.24, 0.02); b.Col(light, 0.2, glow).Box(0, 0.168, 0.46, 0.16 * wide, 0.012, 0.045); b.Col(h(dark), 0.3).Box(0, -0.19, 0.38, 0.30 * wide, 0.12, 0.38, 0.04); b.Col(light, 0.2, glow * 0.5).Box(0, -0.255, 0.42, 0.04, 0.012, 0.26);
            b.Push().Move(0, 0.01, 0.76).Pitch(pitch * 0.8); b.Col(h(dark), 0.3).Box(0, 0, -0.06, 0.13, 0.13, 0.12, 0.02); b.Col(h(body), 0.55).Box(0, 0, 0.12, 0.27, 0.30, 0.28, 0.06); b.Col(0x101622, 0.9).Box(0, 0.135, 0.13, 0.22, 0.06, 0.12, 0.02); b.Col(light, 0.2, 0.8 + glow * 2.2).Box(0, 0.168, 0.13, 0.18, 0.012, 0.045); b.Pop();
            for (int k = -1; k <= 1; k += 2)
            {
                b.Push().Move(k * 0.31 * wide, 0, 0.54); b.Col(h(body), 0.5).Box(k * 0.02, 0, 0.02, 0.17, 0.22, 0.17, 0.05); if (gun >= 0) { b.Pitch(-0.15 + (1.25 + pitch) * aim + kick * 0.08).Yaw(k < 0 ? 0.42 * aim : -0.16 * aim); } else b.Pitch(-k * s * 0.8 + 0.15 + 1.5 * aim * (k > 0 ? 1 : 0.6)); b.Col(h(dark), 0.35).Box(0, 0, -0.15, 0.12, 0.14, 0.26, 0.03); b.Move(0, 0, -0.27).Pitch(gun >= 0 ? 0.35 : 0.3); b.Col(h(body), 0.45).Box(0, 0, -0.14, 0.13, 0.15, 0.26, 0.035);
                if (gun < 0) { b.Col(light, 0.3, 0.5 + glow).Box(0, 0.03, -0.38, 0.03, 0.05, 0.28); } b.Pop();
            }
            if (gun >= 0) { b.Push().Move(0.16, 0.36, 0.42).Pitch(pitch).Move(0, -kick * 0.08, 0).Scale(0.95); GunModel(b, gun, 0, 0, light, body); b.Pop(); } b.Pop();
        }
        static uint Mix(uint a, uint b, double k) { k = Mth.Clamp(k, 0, 1); Func<int, uint> f = s => (uint)((a >> s & 255) * (1 - k) + (b >> s & 255) * k); return f(16) << 16 | f(8) << 8 | f(0); }
        void Foe1(Unit u, double al)
        {
            var b = Dyn; uint c = u.Def.Color; double wind = u.S == St.Wind ? 1 : u.S == St.Act ? 0.7 : 0, sp = new V3(u.V.X, u.V.Y, 0).Len; b.Id(); if (u.S == St.Spawn) { double k = Mth.Ease(1 - Mth.Clamp(u.T / (u.Kind == Foe.Echo ? 2 : 0.9), 0, 1)); b.Push().Move(u.P).Scale(0.3 + 0.7 * k, 0.3 + 0.7 * k, 0.05 + 0.95 * k).Move(-u.P); }
            switch (u.Kind)
            {
                case Foe.Target: b.Push().Move(u.P).Yaw(u.Yaw); b.Col(0x39435A, 0.4).Box(0, 0, 0.38, 0.08, 0.08, 0.76); b.Box(0, 0, 0.04, 0.5, 0.5, 0.08, 0.02); b.Move(0, 0, 1.25).Pitch(-Math.PI / 2); b.Col(0xE8ECF4, 0.4).Lathe(0, 0, 0, new[] { 0, -0.04, 0.5, -0.04, 0.5, 0.04, 0.34, 0.045 }, 28); b.Col(c, 0.3, 0.45).Lathe(0, 0, 0, new[] { 0.34, 0.046, 0.18, 0.047 }, 28); b.Col(0xE8ECF4, 0.4).Lathe(0, 0, 0, new[] { 0.18, 0.048, 0.10, 0.049 }, 20); b.Col(0xFF4A3A, 0.3, 0.7).Lathe(0, 0, 0, new[] { 0.10, 0.05, 0, 0.05 }, 16); b.Pop(); break;
                case Foe.Runner: Man(b, u.P, u.Yaw, 0, u.Walk, sp, 0xC9CED8, 0x3A4152, c, wind, u.Hurt, 0.88, wind, 0, -1, 0.5); break;
                case Foe.Gunner: Man(b, u.P, u.Yaw, Pitch(u), u.Walk, sp, 0xD9DDE6, 0x3E4658, c, wind, u.Hurt, 1, 1, u.Kick, 3); break;
                case Foe.Sniper: Man(b, u.P, u.Yaw, Pitch(u), u.Walk, sp, 0xA8AFBF, 0x2C3342, c, wind, u.Hurt, 0.95, 1, u.Kick, 4); break;
                case Foe.Shield: Man(b, u.P, u.Yaw, Pitch(u), u.Walk, sp, 0xBFC4D4, 0x343A52, c, wind, u.Hurt, 1.25, 1, u.Kick, 0); { double o = Mth.Clamp(u.Open * 3, 0, 1); b.Push().Move(u.P).Yaw(u.Yaw).Move(-0.75 * o, 0.62 - 0.35 * o, 0.9 - 0.25 * o).Yaw(-1.1 * o); b.Col(0x4B5170, 0.6).Box(0, 0, 0, 1.12, 0.07, 1.42, 0.05); b.Col(c, 0.3, 0.55).Box(0, 0.04, 0.0, 0.06, 0.012, 1.1); b.Box(0, 0.04, 0.45, 0.8, 0.012, 0.05); b.Box(0, 0.04, -0.45, 0.8, 0.012, 0.05); b.Col(0x101622, 0.9).Box(0, 0.035, 0.24, 0.62, 0.02, 0.14); b.Pop(); } break;
                case Foe.Drone: { b.Push().Move(u.P + new V3(0, 0, 0.35)).Yaw(u.Yaw).Roll(new V3(u.V.X, u.V.Y, 0).Dot(new V3(Math.Cos(u.Yaw), -Math.Sin(u.Yaw), 0)) * 0.06); uint bd = Mix(0xD0D5E0, 0xFFFFFF, u.Hurt); b.Col(bd, 0.6).Box(0, 0, 0, 0.46, 0.52, 0.26, 0.09); b.Col(0x2A3040, 0.5).Box(0, 0, -0.17, 0.18, 0.40, 0.12, 0.03); b.Col(0x101622, 0.9).Box(0, 0.25, 0.02, 0.26, 0.06, 0.14, 0.03); b.Col(c, 0.2, 0.9 + 2 * wind).Box(0, 0.285, 0.02, 0.14, 0.012, 0.06); for (int i = 0; i < 4; i++) { double a = Math.PI / 4 + i * Math.PI / 2, x = Math.Cos(a) * 0.5, y = Math.Sin(a) * 0.46; b.Col(0x4A5268, 0.4).Box(x * 0.65, y * 0.65, 0.02, 0.09, 0.09, 0.05); b.Col(bd, 0.5).Lathe(x, y, 0, new[] { 0.19, -0.03, 0.21, 0, 0.19, 0.05, 0.17, 0.05, 0.17, -0.03 }, 14); b.Col(c, 0.2, 0.4).Push().Move(x, y, 0.02).Yaw(_t * 30 + i).Box(0, 0, 0, 0.33, 0.03, 0.012); b.Pop(); } b.Pop(); _x.Light(u.P + new V3(0, 0, 0.1), 3.5, c, 0.5 + wind); break; }
                case Foe.Echo: { bool safe = u.Safe; Man(b, u.P, u.Yaw, Pitch(u), u.Walk, sp, safe ? 0x4FF0DEu : 0xF2F5FAu, 0x1F3C9E, c, wind + (safe ? 2 : 0.3), u.Hurt * 0.6, 1.05, 1, u.Kick, u.Gun); _x.Light(u.Mid, 6, c, 0.9 + wind); if (safe) for (int i = 0; i < 3; i++) { double a = _t * 2 + i * 2.1; _x.Spark(u.Mid + new V3(Math.Cos(a) * 1.1, Math.Sin(a) * 1.1, Math.Sin(a * 1.7) * 0.6), 0.3, c, 1); } break; }
            }
            if (u.S == St.Spawn) b.Pop(); if (wind > 0 && u.S == St.Wind) { V3 e = u.Kind == Foe.Drone ? u.P + new V3(Math.Sin(u.Yaw) * 0.3, Math.Cos(u.Yaw) * 0.3, 0.37) : u.P + new V3(Math.Sin(u.Yaw) * 0.2, Math.Cos(u.Yaw) * 0.2, 1.76); _x.Spark(e, 0.55, c, 1.6); _x.Light(e, 4, c, 1.2); }
            if (u.Kind == Foe.Sniper && u.S == St.Wind) { V3 m = u.Muzzle, d = (u.Aim - m).Norm, n; double t = _w.Ray(m, d, 90, out n); double hot = u.T < 0.38 ? 2.6 : 0.9; _x.Beam(m, m + d * t, hot > 1 ? 0.035 : 0.018, 0xFF4030, hot); _x.Spark(m + d * t, 0.16, 0xFF5040, hot); }
        }
        double Pitch(Unit u) { V3 q = _pEye - u.Eye; return Mth.Clamp(Math.Atan2(q.Z, q.Flat), -0.8, 0.8); } V3 _pEye;

        // ── 총 모양 ── (앞이 +Y, 손잡이가 원점 근처)
        void GunModel(Batch b, int k, double rl, double slide, uint light, uint skin)
        {
            const uint D = 0x23293A, M = 0x3B445C, S0 = 0x8A94AC; double sl = slide; b.Push(); switch (k)
            {
                case 0: b.Col(D, 0.45).Push().Move(0, -0.02, -0.07).Pitch(-0.22).Box(0, 0, 0, 0.046, 0.085, 0.17, 0.012); b.Col(light, 0.3, 0.35).Box(0.024, 0, 0.0, 0.004, 0.04, 0.08); b.Pop(); b.Col(M, 0.5).Box(0, 0.08, 0.025, 0.044, 0.26, 0.04, 0.008); b.Push().Move(0, -0.045 * sl, 0); b.Col(0xC6CEDC, 0.7).Box(0, 0.075, 0.066, 0.05, 0.30, 0.052, 0.012); b.Col(D, 0.5).Box(0, 0.0, 0.066, 0.052, 0.05, 0.03); b.Col(light, 0.3, 0.6).Box(0, 0.19, 0.095, 0.008, 0.02, 0.014); b.Pop(); b.Col(D, 0.6).Rod(0, 0.20, 0.066, 0.013, 0.045, 8); break;
                case 1: b.Col(M, 0.5).Box(0, 0.05, 0.04, 0.065, 0.40, 0.085, 0.014); b.Col(D, 0.45).Push().Move(0, -0.03, -0.06).Pitch(-0.2).Box(0, 0, 0, 0.045, 0.07, 0.15, 0.012); b.Pop(); b.Push().Move(0, 0.12, -0.10 - 0.25 * rl).Pitch(0.08); b.Col(0x596480, 0.5).Box(0, 0, 0, 0.036, 0.06, 0.22, 0.008); b.Pop(); b.Col(0xC6CEDC, 0.6).Box(0, 0.10, 0.09, 0.05, 0.26, 0.02, 0.006); b.Col(D, 0.6).Rod(0, 0.25, 0.045, 0.016, 0.12, 8); b.Col(D, 0.4).Box(0, -0.22, 0.03, 0.03, 0.17, 0.05, 0.01); b.Col(light, 0.3, 0.7).Box(0.034, 0.12, 0.05, 0.003, 0.16, 0.01); Dot(b, 0.02, 0.10, light); break;
                case 2: b.Col(M, 0.5).Box(0, 0.02, 0.035, 0.066, 0.30, 0.10, 0.014); b.Col(D, 0.6).Rod(0, 0.16, 0.062, 0.020, 0.52, 10); b.Col(D, 0.6).Rod(0, 0.16, 0.018, 0.018, 0.44, 10); b.Push().Move(0, -0.11 * sl - (rl > 0 ? 0.05 : 0), 0); b.Col(0xA6682F, 0.4).Box(0, 0.36, 0.016, 0.062, 0.17, 0.052, 0.018); b.Pop(); b.Col(0xA6682F, 0.4).Push().Move(0, -0.24, 0.0).Pitch(-0.12).Box(0, 0, 0, 0.045, 0.30, 0.10, 0.02); b.Pop(); b.Col(0xFFB347, 0.3, 0.6).Box(0.035, 0.0, 0.05, 0.003, 0.10, 0.012); b.Col(0xFFE0A0, 0.3, 0.9).Box(0, 0.66, 0.09, 0.008, 0.012, 0.012); break;
                case 3: b.Col(M, 0.5).Box(0, 0.05, 0.04, 0.062, 0.40, 0.09, 0.012); b.Col(D, 0.45).Push().Move(0, -0.04, -0.06).Pitch(-0.25).Box(0, 0, 0, 0.044, 0.07, 0.15, 0.012); b.Pop(); b.Push().Move(0, 0.10 + 0.04 * rl, -0.075 - 0.28 * rl).Pitch(0.22 + 0.3 * rl); b.Col(0x596480, 0.5).Box(0, 0, 0, 0.036, 0.085, 0.19, 0.010); b.Pop(); b.Col(0xC6CEDC, 0.55).Box(0, 0.36, 0.042, 0.056, 0.26, 0.066, 0.014); b.Col(D, 0.6).Rod(0, 0.48, 0.045, 0.013, 0.20, 8); b.Rod(0, 0.63, 0.045, 0.02, 0.06, 8); b.Col(M, 0.5).Box(0, -0.24, 0.02, 0.05, 0.20, 0.09, 0.016); b.Col(light, 0.3, 0.8).Box(0.03, 0.36, 0.05, 0.003, 0.18, 0.010); b.Box(-0.03, 0.36, 0.05, 0.003, 0.18, 0.010); b.Push().Move(0, -0.06 * sl, 0).Col(S0, 0.6).Box(0.036, 0.05, 0.07, 0.02, 0.03, 0.014); b.Pop(); Dot(b, 0.06, 0.105, light); break;
                default: b.Col(M, 0.5).Box(0, 0.05, 0.04, 0.062, 0.46, 0.085, 0.012); b.Col(D, 0.45).Push().Move(0, -0.06, -0.06).Pitch(-0.25).Box(0, 0, 0, 0.044, 0.07, 0.15, 0.012); b.Pop(); b.Push().Move(0, 0.10, -0.05 - 0.26 * rl); b.Col(0x596480, 0.5).Box(0, 0, 0, 0.036, 0.09, 0.13, 0.010); b.Pop(); b.Col(0xC6CEDC, 0.55).Box(0, 0.40, 0.038, 0.050, 0.28, 0.056, 0.014); b.Col(D, 0.6).Rod(0, 0.52, 0.045, 0.014, 0.36, 8); b.Rod(0, 0.84, 0.045, 0.022, 0.08, 8); b.Col(M, 0.5).Box(0, -0.28, 0.02, 0.046, 0.24, 0.10, 0.018); b.Col(D, 0.7).Rod(0, -0.06, 0.135, 0.030, 0.28, 12); b.Rod(0, 0.17, 0.135, 0.038, 0.07, 12); b.Col(light, 0.2, 1).Rod(0, 0.241, 0.135, 0.028, 0.002, 12); b.Col(D, 0.5).Box(0, 0.06, 0.095, 0.03, 0.10, 0.03); b.Col(light, 0.3, 0.7).Box(0.026, 0.40, 0.045, 0.003, 0.2, 0.010); break;
            } b.Pop();
        }
        void Dot(Batch b, double y, double z, uint light) { b.Col(0x23293A, 0.5); b.Box(0, y, z + 0.004, 0.05, 0.07, 0.012); b.Box(-0.026, y, z + 0.035, 0.004, 0.016, 0.06); b.Box(0.026, y, z + 0.035, 0.004, 0.016, 0.06); b.Box(0, y, z + 0.066, 0.056, 0.016, 0.004); b.Col(light, 0.3, 0.5).Box(0, y - 0.036, z + 0.004, 0.02, 0.002, 0.004); }
        static readonly double[] SightZ = { 0.104, 0.137, 0.102, 0.142, 0.137 }, TipY = { 0.27, 0.40, 0.72, 0.72, 0.95 };
        void Hands(Game g, Cam c, double dt)
        {
            var b = View; b.Clear(); int k = g.Cur; double dy = Mth.Wrap(c.Yaw - _lastYaw), dp = c.Pitch - _lastPitch; _lastYaw = c.Yaw; _lastPitch = c.Pitch; if (dt > 0) { Sway = Mth.Damp(Sway, Mth.Clamp(dy / dt * 0.012, -0.09, 0.09), 9, dt); SwayP = Mth.Damp(SwayP, Mth.Clamp(dp / dt * 0.012, -0.07, 0.07), 9, dt); } double a = Mth.Ease(g.AimK), sp = g.OnGround ? g.Speed01 : 0.2; _bob += sp * dt * 8.6; if (k == 4 && a > 0.75 || g.Dead) return;
            double rl = 0, tilt = 0; if (g.Reloading) { double t = 1 - g.ReloadT / g.ReloadMax; if (g.G.Shells) { tilt = 0.55; rl = 0; } else { tilt = Math.Sin(Mth.Clamp(t * 1.12, 0, 1) * Math.PI) * 0.62; rl = t < 0.22 ? 0 : t < 0.42 ? (t - 0.22) / 0.2 : t < 0.62 ? 1 : t < 0.8 ? 1 - (t - 0.62) / 0.18 : 0; } } double sw = g.SwapT > 0 ? 1 - Math.Abs(g.SwapT - 0.18) / 0.18 : 0; sw = Mth.Clamp(sw, 0, 1); double ml = g.MeleeT > 0 ? Math.Sin((1 - g.MeleeT / 0.32) * Math.PI) : 0;
            double bx = Math.Sin(_bob * 0.5) * 0.010 * sp * (1 - a * 0.85), bz = -Math.Abs(Math.Cos(_bob * 0.5)) * 0.010 * sp * (1 - a * 0.85) + Math.Sin(_t * 1.6) * 0.002; double hx = 0.20, hy = 0.50, hz = -0.225; if (k == 0) { hx = 0.17; hy = 0.60; hz = -0.20; }
            double x = Mth.Lerp(hx, 0, a) + bx - Sway * (1 - a * 0.7), y = Mth.Lerp(hy, k == 0 ? 0.55 : 0.40, a) - Kick * 0.055, z = Mth.Lerp(hz, -SightZ[k], a) + bz - SwayP * (1 - a * 0.7) - sw * 0.30 + (g.OnGround ? 0 : 0.012); z -= ml * 0.06;
            b.Id().Move(c.P).Yaw(c.Yaw).Pitch(c.Pitch).Roll(c.Roll); b.Push().Move(x, y, z); b.Pitch(Kick * (0.10 - 0.055 * a) - sw * 0.7 - tilt * 0.35 + ml * 0.2).Yaw(-ml * 1.1 - Sway * 0.7).Roll(-tilt * 0.75 + bx * 2 + ml * 0.5); GunModel(b, k, rl, k == 2 ? Math.Max(0, 1 - Math.Abs(Mth.Clamp(1 - g.FireT / 0.83, 0, 1) - 0.5) * 3.2) : Slide, 0x7DF5E6, 0xE8ECF4); MuzzleAt = Warp(c, b.At(0, TipY[k], 0.05));
            // 손
            b.Push().Move(0.0, -0.03, -0.075).Pitch(-0.22); b.Col(0x1F3C9E, 0.35).Box(0, -0.035, 0, 0.068, 0.05, 0.12, 0.012); for (int i = 0; i < 3; i++) b.Col(0x2B4FC4, 0.35).Box(-0.012, 0.045, 0.036 - i * 0.030, 0.066, 0.028, 0.026, 0.008); b.Pop(); b.Push().Move(0.012, -0.085, -0.085).Yaw(0.16).Pitch(0.42); b.Col(0x1F3C9E, 0.35).Box(0, -0.03, 0, 0.066, 0.07, 0.07, 0.012); b.Col(0xDDE3EE, 0.45).Box(0, -0.21, 0, 0.088, 0.30, 0.088, 0.018); b.Col(0x7DF5E6, 0.3, 0.7).Box(0, -0.10, 0.045, 0.05, 0.02, 0.004); b.Pop(); double ly = k == 0 ? 0.0 : k == 1 ? 0.24 : k == 2 ? 0.36 : 0.34; b.Push().Move(-0.02, ly + (k == 2 ? -0.11 * Slide : 0), k == 0 ? -0.10 : -0.045).Move(-0.05 * rl, -0.22 * rl, -0.20 * rl); if (Throw <= 0.05) { for (int i = 0; i < 4 && k > 0; i++) b.Col(0x2B4FC4, 0.35).Box(0.045, -0.042 + i * 0.028, 0.045, 0.018, 0.024, 0.05, 0.007); b.Col(0x1F3C9E, 0.35).Box(0.0, 0, -0.012, 0.078, 0.115, 0.036, 0.012); b.Yaw(0.55).Pitch(0.38); b.Box(0, -0.075, -0.012, 0.064, 0.07, 0.062, 0.012); b.Col(0xDDE3EE, 0.45).Box(0, -0.25, -0.014, 0.086, 0.30, 0.086, 0.018); b.Col(0x7DF5E6, 0.3, 0.7).Box(0, -0.14, 0.031, 0.05, 0.02, 0.004); } b.Pop(); b.Pop();
            if (Throw > 0.05) { double t = 1 - Throw; b.Push().Move(-0.28, 0.25 + 0.35 * Math.Sin(t * 3.1), -0.28 + 0.28 * Math.Sin(t * 3.1)).Pitch(1.1 - t * 1.6); b.Col(0x1F3C9E, 0.4).Box(0, 0.06, 0, 0.08, 0.11, 0.09, 0.02); b.Col(0xDDE3EE, 0.45).Box(0, -0.16, 0, 0.10, 0.32, 0.10, 0.03); b.Pop(); }
            if (ml > 0.02) { b.Push().Move(-0.34 + 0.5 * (1 - g.MeleeT / 0.32), 0.50 + 0.12 * ml, -0.14).Yaw(-0.9 + 1.5 * (1 - g.MeleeT / 0.32)).Pitch(0.1); b.Col(0x1F3C9E, 0.4).Box(0, -0.05, 0, 0.07, 0.10, 0.08, 0.02); b.Col(0xDDE3EE, 0.45).Box(0, -0.24, -0.01, 0.09, 0.28, 0.09, 0.03); b.Col(0x23293A, 0.5).Box(0, 0.03, 0, 0.03, 0.07, 0.05, 0.008); b.Col(0xE6F2FF, 0.95, 0.15).Box(0, 0.19, 0.0, 0.010, 0.26, 0.045, 0.004); b.Col(0x7DF5E6, 0.3, 1.2).Box(0, 0.19, -0.022, 0.012, 0.25, 0.005); b.Pop(); }
            if (Muzzle > 0) { _x.Spark(MuzzleAt, (k == 2 ? 0.34 : 0.22) * (Calm ? 0.6 : 1), 0xFFC878, Muzzle * (Calm ? 1 : 2.4)); }
        }
        /// <summary>손 그림(좁은 시야각)의 점을 세계 그림에서 같은 화면 자리로</summary>
        V3 Warp(Cam c, V3 p) { V3 q = p - c.P; double f = q.Dot(c.F), r = q.Dot(c.R), u = q.Dot(c.U), k = Math.Tan(c.Fov * Math.PI / 360) / Math.Tan(55 * Math.PI / 360); return c.P + c.F * f + c.R * (r * k) + c.U * (u * k); }

        // ── 한 프레임 ──
        public void Draw(Game g, Cam c, double dt, double al, int w, int h, float shift, bool first, V3 pp)
        {
            T0 = Th[g.St.Look % Th.Length]; Build(g.W, g.St.Look % Th.Length); if (g.W.Warn.Cast<double>().Any(v => v > 0)) _ver = -1; _pEye = pp + new V3(0, 0, Game.EyeH); _x.Begin(c, w, h, shift); Dyn.Clear(); Glass.Clear(); View.Clear(); var b = Dyn;
            _k.Sun = T0.Sun; _k.SunC = T0.SunC; _k.SunI = T0.SunI; _k.AmbU = T0.AmbU; _k.AmbD = T0.AmbD; _k.AmbI = T0.AmbI; _k.Fog = Mix(T0.Lo, T0.Hi, 0.35); _k.FogD = T0.Fog; _k.Range = first ? 56 : 78; _k.SetExt(0, T0.Lo, 1); _k.SetExt(1, T0.Hi, 1); _k.SetExt(2, T0.Accent, 1);
            foreach (var u in g.Foes) Foe1(u, al); if (!first && !g.Dead) { Man(b, pp, g.Yaw, g.Pitch, g.Bob * 0.8, g.Speed01 * 6, 0xF4F6FA, 0x2647C0, 0x7DF5E6, 0.4 + Muzzle, 0, 1, 1, Kick, g.Cur); _x.Light(pp + new V3(0, 0, 1.4), 5, 0x7DF5E6, 0.5); }
            for (int i = 0; i < g.Heroes.Count; i++) { var m = g.Heroes[i]; if (i == g.Local || m.Gone || m.Dead) continue; V3 q = g.Seen(i); uint tc = Hud.Team[i % 4]; b.Id(); Man(b, q, g.Remote ? m.VisYaw : m.Yaw, Mth.Clamp(g.Remote ? m.VisPitch : m.Pitch, -0.8, 0.8), m.Bob * 0.8, m.V.Flat, 0xF4F6FA, 0x2647C0, tc, 0.6, m.HurtT < 0.15 ? 0.6 : 0, 1, 1, Mth.Clamp(m.KickP * 20, 0, 1), m.Cur); _x.Light(q + new V3(0, 0, 1.4), 4, tc, 0.5); }
            foreach (var s in g.Shots) { V3 p = V3.Lerp(s.Old, s.P, al); double z = Math.Abs(s.Size); _x.Beam(p - s.V.Norm * (0.5 + s.V.Len * 0.012), p, z * 0.8, s.Color, 2.2); _x.Spark(p, z * 3.4, s.Color, 1.8); _x.Light(p, 4, s.Color, 0.9); }
            foreach (var q in g.Bombs) { V3 p = q.P; b.Push().Move(p).Yaw(q.Spin).Pitch(q.Spin * 0.7); b.Col(q.Mine ? 0x3B445Cu : 0x1F3C9Eu, 0.5).Ball(0, 0, 0, 0.11, 10); b.Col(q.Mine ? 0xFF8A4A : 0x4FF0DEu, 0.3, 1).Lathe(0, 0, 0, new[] { 0.112, -0.02, 0.112, 0.02 }, 10); b.Pop(); bool bl = q.T % 0.25 < 0.12; _x.Spark(p, 0.4, q.Mine ? 0xFF8A4A : 0x4FF0DEu, bl ? 1.6 : 0.5); if (!q.Mine) _x.Flat(new V3(p.X, p.Y, g.W.At(p.X, p.Y) + 0.05), 4.2, 0xFF5040, 0.8); }
            foreach (var d in g.Drops) { uint col = DropC[d.Kind]; double bob = Math.Sin(_t * 3 + d.P.X) * 0.06; if (d.T > 34 && d.T % 0.4 < 0.15) continue; b.Push().Move(d.P + new V3(0, 0, bob)).Yaw(_t * 1.6); b.Col(0x2B3347, 0.5).Box(0, 0, 0, 0.34, 0.24, 0.24, 0.04); b.Col(col, 0.3, 0.9); if (d.Kind == 1) { b.Box(0, 0, 0, 0.07, 0.25, 0.17); b.Box(0, 0, 0, 0.17, 0.25, 0.07); } else if (d.Kind == 0) for (int i = -1; i <= 1; i++) b.Box(i * 0.08, 0, 0, 0.04, 0.25, 0.15); else b.Lathe(0, 0, 0.12, new[] { 0.09, 0, 0.09, 0.03, 0, 0.03 }, 10); b.Pop(); _x.Light(d.P, 2.6, col, 0.8); _x.Spark(d.P, 0.5, col, 0.35); }
            foreach (var n in g.Nodes) { uint col = n.Done ? 0x7A8496 : n.Fight ? 0xFF5A4D : T0.Accent; b.Push().Move(n.P); b.Col(0x39435A, 0.5).Lathe(0, 0, 0, new[] { 0.9, 0, 0.9, 0.12, 0.42, 0.2, 0.34, 1.1, 0.5, 1.2, 0, 1.2 }, 8); b.Col(col, 0.3, n.Done ? 0.1 : 0.8).Lathe(0, 0, 0.6, new[] { 0.40, -0.06, 0.40, 0.06 }, 8); if (!n.Done) { b.Move(0, 0, 1.75 + Math.Sin(_t * 2) * 0.06).Yaw(_t).Col(col, 0.4, 0.9).Box(0, 0, 0, 0.36, 0.36, 0.36, 0.05); } b.Pop(); if (!n.Done) { _x.Light(n.P + new V3(0, 0, 1.8), 9, col, 1.3); _x.Flat(n.P + new V3(0, 0, 0.06), 4.7, col, n.On ? 1.4 : 0.7); Glass.Col(col, 0.4, n.On ? 1.0 : 0.5, 0.7).Lathe(n.P.X, n.P.Y, n.P.Z, new[] { 3.9, 0.02, 3.9, 0.9 }, 40); } }
            if (g.Ending || g.Won && g.St.Goal == Goal.Boss) { double z = g.W.At(0, 0); if (z > -5) { Glass.Col(0x7DF5E6, 1.5, 1.6, 1).Lathe(0, 0, z, new[] { 2.1, 0, 2.1, 30 }, 40); _x.Light(new V3(0, 0, z + 2), 16, 0x9FFFF4, 2.6); _x.Flat(new V3(0, 0, z + 0.05), 2.6, 0x9FFFF4, 2); } }
            if (g.St.Goal == Goal.Zone && g.ZoneR < 29 && !g.Won) Glass.Col(0xFF4F7A, 0.6, 0.7, 0.8).Lathe(0, 0, -3, new[] { g.ZoneR, 0, g.ZoneR, 9 }, 72);
            foreach (var p in _ch) { double s = p.S * Math.Min(1, p.L * 3); b.Push().Move(p.P).Yaw(p.A).Pitch(p.B); b.Col(p.C, 0.4, p.Glow).Box(0, 0, 0, s, s * 0.8, s * 0.7); b.Pop(); } foreach (var p in _pt) { double k = p.L / p.Max; if (p.Kind == 0) _x.Spark(p.P, p.S * (0.6 + k), p.C, 2.2 * k); else if (p.Kind == 1) _x.Spark(p.P, p.S * (1.2 - k), p.C, k * (Calm ? 0.6 : 1.4), 1); else _x.Flat(p.P, p.S * (1.15 - k * 0.8), p.C, k * (Calm ? 0.8 : 2)); }
            foreach (var p in _ln) _x.Beam(p.A, p.B, p.W * (0.5 + p.L / p.Max * 0.5), p.C, 2.4 * p.L / p.Max); foreach (var p in _fl) _x.Light(p.P, p.R, p.C, p.I * p.L / p.Max);
            if (first) Hands(g, c, dt); _x.Draw(_k, first ? c.P + new V3(c.F.X, c.F.Y, 0) * 16 : new V3(0, 0, 0), Ground, Dyn, Glass, View);
        }
    }
}

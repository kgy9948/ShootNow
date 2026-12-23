// 1인칭 손 동작: 왼손은 총 기준의 목표 자리를 부드럽게 따라가고(탄창 · 탄 · 노리쇠 · 펌프), 팔뚝은 손목에서 팔꿈치로 이어 그린다
using System;
using System.Collections.Generic;

namespace NowPlay
{
    internal sealed partial class Scene
    {
        /// <summary>한 순간의 자세. L 왼손 목표 · R 오른손이 손잡이에서 벗어난 만큼 · Hold 왼손에 든 것 (0 없음 1 산탄 2 탄창 3 로켓 4 화살 5 스피드로더)</summary>
        struct Pose { public V3 L, R; public int Lp, Hold; public double Open, Slide, Roll, Nose, Pump; public bool Rp; }
        V3 _lh, _magO; bool _lhOn; int _lhGun = -1; public double Cast; uint _castC = 0x7DF5E6; readonly List<KeyValuePair<V3, int>> _wr = new List<KeyValuePair<V3, int>>();
        static V3 At3(double t, params object[] k) { V3 a = (V3)k[1]; double ta = Convert.ToDouble(k[0]); if (t <= ta) return a; for (int i = 2; i < k.Length; i += 2) { double tb = Convert.ToDouble(k[i]); V3 b = (V3)k[i + 1]; if (t <= tb) return V3.Lerp(a, b, Mth.Ease((t - ta) / Math.Max(1e-6, tb - ta))); a = b; ta = tb; } return a; }
        static double Env(double t, double a, double b, double c, double d) => t <= a || t >= d ? 0 : t < b ? Mth.Ease((t - a) / (b - a)) : t <= c ? 1 : 1 - Mth.Ease((t - c) / (d - c));
        static bool Pis(Gun g) => g.Kind == 1 || g.Kind == 2; static bool Pumps(Gun g) => g.Shells && g.Cat == 2 && !g.Lever; static bool Bolt(Gun g) => g.Cat == 5 && g.Rpm < 60 && !g.Shells;
        static V3 Rest(Gun g) => Pis(g) ? new V3(-0.018, 0.005, -0.085) : g.Kind == 7 ? new V3(-0.006, 0.155, -0.040) : g.Kind == 5 ? new V3(-0.006, 0.05 + g.L / 2 - 0.02, 0.045 - g.R - 0.030) : g.Kind == 6 ? new V3(-0.006, 0.24, -0.030) : g.Kind == 4 ? new V3(-0.075, 0.12, 0.10) : new V3(-0.006, 0.05 + g.L / 2 + (g.Kind == 3 ? 0.10 : Math.Min(0.13, g.H * 0.45)), g.M == 4 ? -0.036 : -0.022);
        /// <summary>탄창을 잡는 자리</summary>
        static V3 Well(Gun g, int att) { if (g.Kind == 1) return new V3(-0.004, -0.062, -0.170); if (g.Kind == 5) return new V3(-0.02, 0.11, -0.09); double my = g.Kind == 7 ? -0.17 : 0.11; bool drum = Key(att, 4) == "drum" || g.M == 3; return drum ? new V3(-0.02, my, -0.150) : g.M == 7 ? new V3(-0.045, 0.02, 0.185) : g.M == 6 ? new V3(-0.075, my, -0.110) : new V3(-0.004, my + (g.M == 2 ? 0.035 : 0.008), -0.150); }

        Pose Act(Game g, Gun gn, int att)
        {
            var p = new Pose { L = Rest(gn), Lp = Pis(gn) ? 1 : 0 }; double cyc = g.FireT > 0 && g.G.FireIs(gn.Fire) ? Mth.Clamp(1 - g.FireT / (60 / gn.Rpm), 0, 1) : 1; p.Slide = Slide; if (Pis(gn) && gn.Kind == 1 && g.Mag[g.Cur] == 0) p.Slide = 1; if (!g.Reloading)
            {
                if (Pumps(gn) && cyc < 1) { p.Pump = Env(cyc, 0.16, 0.40, 0.50, 0.78); p.L.Y -= 0.145 * p.Pump; p.Slide = p.Pump; p.Nose = 0.07 * p.Pump; p.Roll = -0.20 * p.Pump; }
                if (gn.Lever && cyc < 1) { double k = Env(cyc, 0.14, 0.42, 0.52, 0.80); p.R = new V3(0, 0.045 * k, -0.085 * k); p.Slide = k; p.Nose = 0.17 * k; p.Roll = 0.24 * k; }
                if (Bolt(gn) && cyc < 1) { V3 kn = new V3(0.052, 0.060, 0.135), bk = new V3(0.052, -0.055, 0.135); p.R = At3(cyc, 0.10, default(V3), 0.26, kn, 0.40, bk, 0.50, bk, 0.62, kn, 0.80, default(V3)); p.Rp = cyc > 0.16 && cyc < 0.74; p.Slide = cyc < 0.26 ? 0 : cyc < 0.40 ? Mth.Ease((cyc - 0.26) / 0.14) * 1.9 : cyc < 0.50 ? 1.9 : cyc < 0.62 ? 1.9 * (1 - Mth.Ease((cyc - 0.50) / 0.12)) : 0; p.Roll = 0.16 * Env(cyc, 0.12, 0.28, 0.60, 0.82); p.Nose = 0.05 * Env(cyc, 0.12, 0.30, 0.60, 0.82); }
                if (gn.Kind == 6 && g.Mag[g.Cur] == 0) p.Open = 1; if (Throw > 0.02) { double q = 1 - Throw; p.L = At3(q, 0.0, new V3(-0.20, 0.02, -0.02), 0.30, new V3(-0.17, 0.46, 0.17), 0.52, new V3(-0.15, 0.50, 0.04), 1.0, Rest(gn)); p.Lp = q < 0.7 ? 4 : p.Lp; p.Roll += 0.12 * Env(q, 0, 0.1, 0.5, 1); }
                else if (Cast > 0.02) { double q = 1 - Cast; p.L = At3(q, 0.0, new V3(-0.17, 0.12, -0.04), 0.22, new V3(-0.16, 0.42, 0.10), 0.55, new V3(-0.16, 0.44, 0.10), 1.0, Rest(gn)); p.Lp = q < 0.75 ? 4 : p.Lp; p.Roll += 0.10 * Env(q, 0, 0.15, 0.6, 1); } return p;
            }
            double t = Mth.Clamp(1 - g.ReloadT / Math.Max(0.01, g.ReloadMax), 0, 1); V3 pouch = new V3(-0.13, 0.0, -0.36), rest = Rest(gn);
            if (gn.Shells) { V3 port = gn.Lever ? new V3(0.050, 0.09, 0.030) : new V3(-0.004, 0.13, -0.075), push = gn.Lever ? new V3(0.040, 0.15, 0.036) : new V3(-0.004, 0.17, -0.035); p.L = At3(t, 0.0, new V3(-0.09, 0.0, -0.24), 0.12, new V3(-0.10, 0.0, -0.28), 0.52, port, 0.70, push, 0.80, push, 1.0, new V3(-0.09, 0.0, -0.24)); p.Lp = 3; p.Hold = t > 0.10 && t < 0.72 ? 1 : 0; p.Roll = gn.Lever ? -0.32 : 0.42; p.Nose = 0.16 + 0.03 * Env(t, 0.55, 0.70, 0.75, 0.95); return p; }
            if (gn.Kind == 3) { V3 br = new V3(-0.01, 0.05 + gn.L / 2 - 0.07, 0.085); p.Open = Env(t, 0.05, 0.22, 0.72, 0.86); p.L = At3(t, 0.0, rest, 0.10, rest, 0.22, rest + new V3(0, -0.02, -0.10), 0.36, pouch, 0.58, br + new V3(0, -0.05, 0.03), 0.68, br, 0.80, rest + new V3(0, 0, -0.09), 0.88, rest, 1.0, rest); p.Lp = t > 0.28 && t < 0.72 ? 3 : 0; p.Hold = t > 0.36 && t < 0.68 ? 1 : 0; p.Nose = 0.10 * p.Open; p.Roll = -0.12 * p.Open; return p; }
            if (gn.Kind == 2) { V3 cy = new V3(-0.075, 0.02, 0.04); p.Open = Env(t, 0.08, 0.20, 0.76, 0.86); p.L = At3(t, 0.0, rest, 0.12, new V3(-0.055, 0.05, 0.03), 0.22, new V3(-0.085, 0.05, 0.03), 0.42, pouch, 0.62, cy + new V3(-0.01, -0.09, 0.0), 0.70, cy, 0.78, new V3(-0.09, 0.05, 0.03), 0.86, new V3(-0.045, 0.05, 0.03), 1.0, rest); p.Lp = t > 0.06 && t < 0.92 ? 3 : 1; p.Hold = t > 0.42 && t < 0.70 ? 5 : 0; p.Nose = t < 0.40 ? 0.55 * Env(t, 0.10, 0.24, 0.30, 0.42) : -0.12 * Env(t, 0.44, 0.58, 0.72, 0.88); p.Roll = -0.35 * p.Open; return p; }
            if (gn.Kind == 6) { V3 st = new V3(-0.004, 0.05 + gn.L / 2 + 0.02, 0.085), cocked = new V3(-0.004, 0.02, 0.085); p.Open = t < 0.16 ? 1 : t < 0.42 ? 1 - Mth.Ease((t - 0.16) / 0.26) : 0; p.L = At3(t, 0.0, rest, 0.16, st, 0.42, cocked, 0.56, pouch, 0.78, new V3(-0.01, 0.10, 0.100), 0.86, new V3(-0.01, 0.15, 0.085), 1.0, rest); p.Lp = t > 0.08 && t < 0.92 ? 3 : 0; p.Hold = t > 0.56 && t < 0.86 ? 4 : 0; p.Nose = -0.10 * Env(t, 0.04, 0.2, 0.8, 0.95); p.Roll = 0.10 * Env(t, 0.05, 0.2, 0.8, 0.95); return p; }
            if (gn.Kind == 5 && gn.M != 3) { double tip = TipOf(gn, att); V3 mz = new V3(-0.01, tip + 0.02, 0.045); p.L = At3(t, 0.0, rest, 0.10, rest + new V3(-0.05, 0, -0.10), 0.30, pouch, 0.56, mz + new V3(-0.01, 0.10, -0.02), 0.72, mz + new V3(0, -0.05, 0), 0.80, mz + new V3(-0.06, 0, -0.05), 1.0, rest); p.Lp = t > 0.08 && t < 0.90 ? 3 : 0; p.Hold = t > 0.28 && t < 0.73 ? 3 : 0; p.Nose = 0.34 * Env(t, 0.08, 0.34, 0.72, 0.92); p.Roll = 0.28 * Env(t, 0.08, 0.34, 0.72, 0.92); return p; }
            // 탄창을 갈아 끼우는 총
            {
                V3 w = Well(gn, att), chg = gn.Kind == 1 ? new V3(-0.010, -0.050, 0.098) : gn.Kind == 5 ? w : new V3(-0.050, 0.055, 0.080), up = gn.M == 7 && gn.Kind != 1 ? new V3(-0.10, -0.02, 0.10) : new V3(-0.02, -0.02, -0.10); bool rack = gn.Kind != 5; p.L = rack ? At3(t, 0.0, rest, 0.13, w, 0.18, w, 0.32, w + up, 0.42, pouch, 0.60, w + up * 0.55, 0.68, w, 0.72, w, 0.82, chg, 0.87, chg + new V3(0, -0.085, 0), 0.91, chg + new V3(-0.02, 0.01, 0), 1.0, rest) : At3(t, 0.0, rest, 0.15, w, 0.20, w, 0.36, w + up, 0.46, pouch, 0.68, w + up * 0.55, 0.78, w, 0.84, w, 1.0, rest);
                p.Lp = t > 0.08 && t < (rack ? 0.74 : 0.90) ? 2 : t > 0.74 && t < 0.93 && rack ? 3 : p.Lp; p.Hold = t > (rack ? 0.17 : 0.19) && t < (rack ? 0.70 : 0.80) ? 2 : 0; double ch = rack ? Env(t, 0.82, 0.87, 0.875, 0.90) : 0; p.Slide = gn.Kind == 1 ? t > 0.90 ? 0 : g.Mag[g.Cur] == 0 ? 1 : ch : ch * 1.5; double seat = Env(t, rack ? 0.64 : 0.74, rack ? 0.68 : 0.78, rack ? 0.685 : 0.785, rack ? 0.75 : 0.84); p.Roll = (gn.M == 7 ? -0.18 : gn.Kind == 1 ? 0.34 : 0.46) * Env(t, 0.03, 0.18, 0.66, 0.84) - 0.14 * Env(t, 0.76, 0.83, 0.90, 0.98); p.Nose = (gn.Kind == 1 ? 0.24 : 0.12) * Env(t, 0.03, 0.20, 0.62, 0.80) + 0.055 * seat; return p;
            }
        }

        /// <summary>총을 든 손 전부 (총 좌표가 올라가 있는 상태에서 부름)</summary>
        void GunHands(Batch b, Game g, Gun gn, int att, Pose p, double dt, bool leftBusy)
        {
            uint gl = 0x1F3C9E, fg = 0x2B4FC4; V3 r = p.R; b.Push().Move(0.0 + r.X, -0.03 + r.Y, -0.075 + r.Z); if (p.Rp) { b.Col(gl, 0.35).Box(0.012, -0.02, -0.004, 0.056, 0.070, 0.060, 0.014); for (int i = 0; i < 3; i++) b.Col(fg, 0.35).Box(-0.004, 0.016, 0.022 - i * 0.022, 0.050, 0.044, 0.020, 0.007); } else { b.Pitch(-0.22); b.Col(gl, 0.35).Box(0, -0.035, 0, 0.068, 0.05, 0.12, 0.012); for (int i = 0; i < 3; i++) b.Col(fg, 0.35).Box(-0.012, 0.045 + (i == 0 ? 0.008 : 0), 0.036 - i * 0.030, 0.066, 0.028, 0.026, 0.008); b.Col(fg, 0.35).Box(-0.036, -0.004, 0.050, 0.018, 0.060, 0.022, 0.007); } _wr.Add(new KeyValuePair<V3, int>(b.At(0.006, -0.062, -0.030), 1)); b.Pop();
            if (_lhGun != g.Cur || !_lhOn) { _lh = p.L; _lhGun = g.Cur; _lhOn = true; } double k = dt <= 0 ? 0 : 1 - Math.Exp(-30 * dt); if (p.Pump > 0) _lh = p.L; else _lh = _lh + (p.L - _lh) * k; if (leftBusy) { _lh = p.L; return; } b.Push().Move(_lh); V3 wr;
            switch (p.Lp)
            {
                case 0: b.Col(gl, 0.35).Box(0, 0, -0.012, 0.078, 0.112, 0.034, 0.012); for (int i = 0; i < 4; i++) b.Col(fg, 0.35).Box(0.043, -0.042 + i * 0.028, 0.026, 0.018, 0.024, 0.056, 0.007); b.Col(fg, 0.35).Box(-0.042, 0.020, 0.024, 0.018, 0.034, 0.056, 0.007); wr = b.At(-0.010, -0.066, -0.026); break;
                case 1: b.Col(gl, 0.35).Box(-0.026, -0.006, 0, 0.032, 0.080, 0.094, 0.013); for (int i = 0; i < 4; i++) b.Col(fg, 0.35).Box(0.006, 0.046, 0.034 - i * 0.024, 0.064, 0.024, 0.021, 0.007); b.Col(fg, 0.35).Box(-0.030, 0.034, 0.054, 0.020, 0.070, 0.020, 0.007); wr = b.At(-0.024, -0.050, -0.040); break;
                case 2: b.Col(gl, 0.35).Box(-0.038, -0.004, -0.004, 0.028, 0.082, 0.078, 0.012); for (int i = 0; i < 4; i++) b.Col(fg, 0.35).Box(-0.004, 0.048, 0.030 - i * 0.021, 0.066, 0.022, 0.019, 0.006); b.Col(fg, 0.35).Box(0.004, -0.046, 0.014, 0.060, 0.022, 0.026, 0.007); wr = b.At(-0.040, -0.040, -0.044); break;
                case 3: b.Col(gl, 0.35).Box(-0.016, -0.034, -0.012, 0.062, 0.062, 0.058, 0.014); for (int i = 0; i < 3; i++) { b.Col(fg, 0.35).Push().Move(-0.034 + i * 0.022, 0.010, 0.010).Pitch(-0.35).Box(0, 0.012, 0, 0.019, 0.056, 0.020, 0.006); b.Pop(); } b.Col(fg, 0.35).Box(-0.010, 0.004, -0.030, 0.022, 0.052, 0.020, 0.006); wr = b.At(-0.018, -0.070, -0.030); break;
                default: b.Pitch(0.95).Roll(0.12); b.Col(gl, 0.35).Box(0, 0, 0, 0.082, 0.084, 0.032, 0.012); for (int i = 0; i < 4; i++) { b.Col(fg, 0.35).Push().Move(-0.032 + i * 0.0215, 0.040, 0).Yaw((i - 1.5) * 0.13).Box(0, 0.032, 0, 0.018, 0.066, 0.020, 0.006); b.Pop(); } { b.Col(fg, 0.35).Push().Move(0.042, -0.012, 0).Yaw(0.9).Box(0, 0.026, 0, 0.018, 0.054, 0.020, 0.006); b.Pop(); } if (Cast > 0.2 && Throw < 0.02) _x.Spark(b.At(0, 0.02, 0.05), 0.13 * Env(1 - Cast, 0, 0.2, 0.45, 0.8), _castC, 0.8); wr = b.At(0, -0.052, 0); break;
            }
            // 손에 든 것
            switch (p.Hold) { case 1: for (int q = gn.Kind == 3 ? -1 : 0; q <= (gn.Kind == 3 ? 1 : 0); q += 2) { b.Col(gn.Cat == 2 ? 0xD8433Bu : 0xD8B46Au, 0.5).Rod(q * 0.020, 0.010, 0.030, 0.0105, 0.058, 8); b.Col(0xD8B46A, 0.8).Rod(q * 0.020, -0.002, 0.030, 0.0115, 0.014, 8); } break; case 3: b.Col(0x596480, 0.6).Rod(0, -0.26, 0.055, 0.040, 0.30, 12); b.Col(gn.Glow, 0.3, 0.6).Rod(0, -0.02, 0.055, 0.0415, 0.02, 12); b.Col(0xFF8A4A, 0.4).Rod(0, 0.04, 0.055, 0.046, 0.10, 12); b.Rod(0, 0.14, 0.055, 0.046, 0.11, 12, 0.006); break; case 4: b.Col(0xE6F2FF, 0.8).Rod(0, -0.12, 0.026, 0.006, 0.34, 6); b.Col(0xFF5C93, 0.3, 0.7).Box(0, -0.10, 0.026, 0.03, 0.05, 0.004); break; case 5: b.Col(0x3B445C, 0.5).Rod(0, 0.000, 0.026, 0.026, 0.016, 8); for (int i = 0; i < 6; i++) b.Col(0xD8B46A, 0.8).Rod(Math.Cos(i * 1.047) * 0.017, 0.014, 0.026 + Math.Sin(i * 1.047) * 0.017, 0.006, 0.030, 6); break; }
            _wr.Add(new KeyValuePair<V3, int>(wr, -1)); b.Pop();
        }
        /// <summary>손목에서 화면 아래 팔꿈치까지 팔뚝을 이어 그림</summary>
        void Forearms(Batch b, Cam c)
        {
            V3 F = c.F, R0 = new V3(Math.Cos(c.Yaw), -Math.Sin(c.Yaw), 0), U0 = V3.Cross(R0, F); foreach (var w in _wr) { V3 q = w.Key - c.P, v = new V3(q.Dot(R0), q.Dot(F), q.Dot(U0)); double s = w.Value; V3 el = new V3(s > 0 ? 0.33 + (v.X - 0.18) * 0.35 : -0.27 + (v.X + 0.05) * 0.35, Math.Min(0.10, v.Y - 0.24), Math.Min(-0.44, v.Z - 0.16)), d = el - v; double l = Math.Max(0.1, d.Len); b.Id().Move(c.P).Yaw(c.Yaw).Pitch(c.Pitch).Move(v).Yaw(Math.Atan2(d.X, d.Y)).Pitch(Math.Atan2(d.Z, d.Flat)); b.Col(0x1F3C9E, 0.35).Box(0, 0.030, 0, 0.066, 0.085, 0.062, 0.014); b.Col(0x7DF5E6, 0.3, 0.22).Box(0, 0.080, 0, 0.090, 0.010, 0.086, 0.018); b.Col(0xDDE3EE, 0.45).Box(0, 0.085 + (l - 0.02) / 2, 0, 0.088, l - 0.02, 0.084, 0.020); }
            _wr.Clear();
        }
    }
}

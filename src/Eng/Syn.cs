// 소리 만들기 도구 (녹음 · 외부 음원 없음): 소음 · 울림 · 두드림 · 톱니파 · 섞기
using System;
using System.Collections.Generic;

namespace NowPlay
{
    internal static class Syn
    {
        public const int SR = 48000; public const double TAU = Math.PI * 2; public static float[] Buf(double sec) => new float[Math.Max(1, (int)(sec * SR))]; public static double Hz(double midi) => 440 * Math.Pow(2, (midi - 69) / 12.0);
        public static float[] Fade(float[] o, int n = 600) { n = Math.Min(n, o.Length); for (int i = 0; i < n; i++) o[o.Length - 1 - i] *= i / (float)n; return o; }
        public static float[] Norm(float[] o, double to = 0.9) { double x1 = 0, y1 = 0; for (int i = 0; i < o.Length; i++) { double x = o[i], y = x - x1 + 0.9985 * y1; x1 = x; y1 = y; o[i] = (float)y; } float m = 1e-6f; foreach (float f in o) m = Math.Max(m, Math.Abs(f)); for (int i = 0; i < o.Length; i++) o[i] = (float)(o[i] / m * to); return Fade(o); }
        /// <summary>걸러 낸 소음: lo · hi = 아래 · 위 자르는 곳(Hz)</summary>
        public static float[] Noise(double sec, double lo, double hi, double decay, int seed, double attack = 0.001) { var o = Buf(sec); var r = new Random(seed); double a = 0, b = 0, ka = 1 - Math.Exp(-TAU * hi / SR), kb = 1 - Math.Exp(-TAU * lo / SR); for (int i = 0; i < o.Length; i++) { double t = i / (double)SR, n = r.NextDouble() * 2 - 1; a += (n - a) * ka; b += (a - b) * kb; o[i] = (float)((a - b) * Math.Min(1, t / attack) * Math.Exp(-t * decay)); } return Norm(o); }
        /// <summary>f0 에서 f1 로 미끄러지는 음. shape 0 사인 · 1 네모 · 2 톱니</summary>
        public static float[] Tone(double f0, double f1, double sec, double decay, int shape = 0, double attack = 0.003, double slide = 0) { var o = Buf(sec); double ph = 0; if (slide <= 0) slide = sec; for (int i = 0; i < o.Length; i++) { double t = i / (double)SR, k = Math.Min(1, t / slide); ph += f0 * Math.Pow(f1 / f0, k) / SR; ph -= Math.Floor(ph); double v = shape == 0 ? Math.Sin(TAU * ph) : shape == 1 ? Math.Tanh(6 * Math.Sin(TAU * ph)) * 0.6 : (2 * ph - 1) * 0.6; o[i] = (float)(v * Math.Min(1, t / attack) * Math.Exp(-t * decay)); } return Fade(o); }
        public static float[] Drum(double f0, double f1, double sec, double noise, int seed) { var o = Buf(sec); var r = new Random(seed); double ph = 0, lp = 0; for (int i = 0; i < o.Length; i++) { double t = i / (double)SR; ph += TAU * (f1 + (f0 - f1) * Math.Exp(-t * 36)) / SR; lp += (r.NextDouble() * 2 - 1 - lp) * 0.4; o[i] = (float)(Math.Sin(ph) * Math.Exp(-t * 4.5 / sec) + lp * noise * Math.Exp(-t * 60)); } return Fade(o); }
        public static float[] Bell(double f, double sec, double decay, params double[] ratio) { var o = Buf(sec); if (ratio.Length == 0) ratio = new[] { 1, 2.0, 3.01, 4.2 }; for (int k = 0; k < ratio.Length; k++) { double w = TAU * f * ratio[k] / SR, dc = decay * (1 + k * 0.6), a = 1.0 / (1 + k * 0.9); for (int i = 0; i < o.Length; i++) o[i] += (float)(Math.Sin(w * i) * a * Math.Exp(-i / (double)SR * dc)); } return Norm(o, 0.8); }
        public static float[] Mix(double sec, params object[] p) { var o = Buf(sec); for (int k = 0; k < p.Length; k += 3) { var s = (float[])p[k]; int at = (int)(Convert.ToDouble(p[k + 1]) * SR); float g = (float)Convert.ToDouble(p[k + 2]); for (int i = 0; i < s.Length && at + i < o.Length; i++) o[at + i] += s[i] * g; } return Fade(o); }
        public static float[] Sat(float[] o, double k) { for (int i = 0; i < o.Length; i++) o[i] = (float)Math.Tanh(o[i] * k); return Norm(o); } public static float[] Lvl(float[] o, double g) { for (int i = 0; i < o.Length; i++) o[i] *= (float)g; return o; }
        /// <summary>짧은 방 울림</summary>
        public static float[] Room(float[] s, double wet, double size, double tail) { var o = new float[s.Length + (int)(tail * SR)]; Array.Copy(s, o, s.Length); foreach (var d in new[] { 0.0297, 0.0371, 0.0411, 0.0437 }) { int n = (int)(d * size * SR); double g = Math.Pow(0.001, d * size / Math.Max(0.05, tail)); var c = new float[o.Length]; double lp = 0; for (int i = 0; i < o.Length; i++) { double x = i < s.Length ? s[i] : 0; if (i >= n) { lp += (c[i - n] - lp) * 0.45; x += lp * g; } c[i] = (float)x; if (i >= n) o[i] += (float)(c[i - n] * wet * 0.25); } } return Fade(o, 3000); }
        /// <summary>톱니파 여러 개 + 여닫는 저역 거르개 (한 음)</summary>
        public static float[] Saw(double f, double sec, double cut0, double cut1, double decay, double det = 0.006, double attack = 0.004, double hold = -1) { var o = Buf(sec); double[] ph = { 0.1, 0.45, 0.8 }; double a = 0, b = 0; if (hold < 0) hold = sec; for (int i = 0; i < o.Length; i++) { double t = i / (double)SR, v = 0; for (int k = 0; k < 3; k++) { ph[k] += f * (1 + (k - 1) * det) / SR; ph[k] -= Math.Floor(ph[k]); v += 2 * ph[k] - 1; } double c = 1 - Math.Exp(-TAU * (cut1 + (cut0 - cut1) * Math.Exp(-t * decay)) / SR); a += (v / 3 - a) * c; b += (a - b) * c; o[i] = (float)(b * Math.Min(1, t / attack) * (t > hold ? Math.Exp(-(t - hold) * 14) : 1)); } return Fade(o); }
        /// <summary>곡 판: 끝이 처음으로 이어지는 스테레오에 음을 얹음</summary>
        public sealed class Tape
        {
            public readonly float[] L, R; public readonly int N; readonly Dictionary<string, float[]> _c = new Dictionary<string, float[]>(); public Tape(double sec) { N = (int)(sec * SR); L = new float[N]; R = new float[N]; } public float[] Get(string k, Func<float[]> f) { float[] v; if (!_c.TryGetValue(k, out v)) _c[k] = v = f(); return v; }
            public void Add(float[] w, double at, double g, double pan = 0) { int p = (int)(at * SR) % N; if (p < 0) p += N; float gl = (float)(g * Math.Cos((pan + 1) * Math.PI / 4)), gr = (float)(g * Math.Sin((pan + 1) * Math.PI / 4)); for (int i = 0; i < w.Length; i++) { L[p] += w[i] * gl; R[p] += w[i] * gr; if (++p >= N) p = 0; } }
            /// <summary>kick 시각마다 잠깐 줄임</summary>
            public void Duck(double from, double depth, double rel) { int p = (int)(from * SR) % N, n = (int)(rel * SR); for (int i = 0; i < n; i++) { float k = (float)(1 - depth * (1 - i / (double)n)); L[p] *= k; R[p] *= k; if (++p >= N) p = 0; } }
            public void Echo(double sec, double g) { int a = (int)(sec * SR); var l = (float[])L.Clone(); var r = (float[])R.Clone(); for (int i = 0; i < N; i++) { int j = ((i - a) % N + N) % N, q = ((i - 2 * a) % N + N) % N; L[i] += (float)(r[j] * g + l[q] * g * g); R[i] += (float)(l[j] * g + r[q] * g * g); } }
            public short[] Done(double drive = 1.3) { float m = 0.01f; for (int i = 0; i < N; i++) m = Math.Max(m, Math.Max(Math.Abs(L[i]), Math.Abs(R[i]))); var o = new short[N * 2]; double k = drive / m; for (int i = 0; i < N; i++) { o[i * 2] = (short)(Math.Tanh(L[i] * k) * 27000); o[i * 2 + 1] = (short)(Math.Tanh(R[i] * k) * 27000); } return o; }
        }
    }
}

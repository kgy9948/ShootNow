// 셈 도구: 벡터 · 행렬 · 난수. 좌표는 X 오른쪽 · Y 앞 · Z 위 (미터)
using System;

namespace NowPlay
{
    internal struct V3
    {
        public double X, Y, Z; public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); public static V3 operator -(V3 a, V3 b) => new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); public static V3 operator *(V3 a, double k) => new V3(a.X * k, a.Y * k, a.Z * k); public static V3 operator -(V3 a) => new V3(-a.X, -a.Y, -a.Z);
        public static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); public double Dot(V3 b) => X * b.X + Y * b.Y + Z * b.Z; public double Len => Math.Sqrt(X * X + Y * Y + Z * Z); public double Flat => Math.Sqrt(X * X + Y * Y);
        public V3 Norm { get { double l = Len; return l > 1e-9 ? this * (1 / l) : new V3(0, 0, 1); } }
        public static V3 Lerp(V3 a, V3 b, double t) => a + (b - a) * t;
        /// <summary>yaw 0 = +Y(앞), 오른쪽으로 돌면 커짐 · pitch 위가 +</summary>
        public static V3 Dir(double yaw, double pitch) => new V3(Math.Sin(yaw) * Math.Cos(pitch), Math.Cos(yaw) * Math.Cos(pitch), Math.Sin(pitch));
    }
    internal static class Mth
    {
        public static double Clamp(double v, double a, double b) => v < a ? a : v > b ? b : v; public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double Wrap(double a) { a %= Math.PI * 2; if (a > Math.PI) a -= Math.PI * 2; else if (a < -Math.PI) a += Math.PI * 2; return a; }
        public static double Turn(double a, double to, double max) { double d = Wrap(to - a); return a + Clamp(d, -max, max); }
        public static double Ease(double t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); } public static double Damp(double a, double to, double rate, double dt) => to + (a - to) * Math.Exp(-rate * dt);
    }
    /// <summary>같은 씨앗이면 어디서나 같은 결과를 내는 난수</summary>
    internal sealed class Rng { ulong _s; public Rng(ulong s) { _s = s * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL; Next(); Next(); } ulong Next() { ulong z = _s += 0x9E3779B97F4A7C15UL; z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9UL; z = (z ^ z >> 27) * 0x94D049BB133111EBUL; return z ^ z >> 31; } public double D() => (Next() >> 11) / 9007199254740992.0; public double Range(double a, double b) => a + (b - a) * D(); public int Int(int n) => (int)(D() * n); public bool Hit(double p) => D() < p; }
    /// <summary>4×4 행렬 (행 벡터 방식)</summary>
    internal static class Mx
    {
        public static float[] Mul(float[] a, float[] b) { var r = new float[16]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { float s = 0; for (int k = 0; k < 4; k++) s += a[i * 4 + k] * b[k * 4 + j]; r[i * 4 + j] = s; } return r; }
        public static float[] Look(V3 e, V3 f, V3 up) { V3 z = -f.Norm, x = V3.Cross(up, z).Norm, y = V3.Cross(z, x); return new[] { (float)x.X, (float)y.X, (float)z.X, 0, (float)x.Y, (float)y.Y, (float)z.Y, 0, (float)x.Z, (float)y.Z, (float)z.Z, 0, (float)-x.Dot(e), (float)-y.Dot(e), (float)-z.Dot(e), 1 }; }
        public static float[] Persp(double tanX, double tanY, double n, double f) => new[] { (float)(1 / tanX), 0, 0, 0, 0, (float)(1 / tanY), 0, 0, 0, 0, (float)(f / (n - f)), -1, 0, 0, (float)(n * f / (n - f)), 0 };
        public static float[] Ortho(double w, double h, double n, double f) => new[] { (float)(2 / w), 0, 0, 0, 0, (float)(2 / h), 0, 0, 0, 0, (float)(1 / (n - f)), 0, 0, 0, (float)(n / (n - f)), 1 };
    }
}

// 3D 그리기: 모아 그리기(Batch) · 그림자 · 점광원 · 번짐. 도형은 매 프레임 CPU 에서 모아 한 번에 보냄.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NowPlay
{
    /// <summary>삼각형 모음. 지금 변환(M)을 거쳐 쌓임</summary>
    internal sealed class Batch
    {
        public const int Stride = 12; public float[] V; public int N; public Batch(int verts = 3000) { V = new float[Stride * verts]; } public int Count => N / Stride; internal IntPtr Buf; internal int Cap; public bool Dirty = true;
        float _r = 1, _g = 1, _b = 1, _a = 1, _gl = 0.3f, _em; double xx = 1, xy, xz, yx, yy = 1, yz, zx, zy, zz = 1, ox, oy, oz; readonly Stack<double[]> _st = new Stack<double[]>();
        public void Clear() { N = 0; Dirty = true; Id(); _st.Clear(); }
        public Batch Col(uint c, double gloss = 0.3, double glow = 0, double a = 1) { _r = Lin(c >> 16); _g = Lin(c >> 8); _b = Lin(c); _a = (float)a; _gl = (float)gloss; _em = (float)glow; return this; }
        public Batch Dim(double k) { _r *= (float)k; _g *= (float)k; _b *= (float)k; return this; }
        public static float Lin(uint c) { float f = (c & 255) / 255f; return f * f; }
        public Batch Id() { xx = yy = zz = 1; xy = xz = yx = yz = zx = zy = ox = oy = oz = 0; return this; }
        public Batch Push() { _st.Push(new[] { xx, xy, xz, yx, yy, yz, zx, zy, zz, ox, oy, oz }); return this; }
        public Batch Pop() { var m = _st.Pop(); xx = m[0]; xy = m[1]; xz = m[2]; yx = m[3]; yy = m[4]; yz = m[5]; zx = m[6]; zy = m[7]; zz = m[8]; ox = m[9]; oy = m[10]; oz = m[11]; return this; }
        public Batch Move(double x, double y, double z) { ox += xx * x + yx * y + zx * z; oy += xy * x + yy * y + zy * z; oz += xz * x + yz * y + zz * z; return this; } public Batch Move(V3 p) => Move(p.X, p.Y, p.Z);
        /// <summary>위에서 볼 때 오른쪽(시계)으로 a</summary>
        public Batch Yaw(double a) { double c = Math.Cos(a), s = Math.Sin(a), ax = xx * c - yx * s, ay = xy * c - yy * s, az = xz * c - yz * s, bx = xx * s + yx * c, by = xy * s + yy * c, bz = xz * s + yz * c; xx = ax; xy = ay; xz = az; yx = bx; yy = by; yz = bz; return this; }
        /// <summary>앞(+Y)이 위로 a</summary>
        public Batch Pitch(double a) { double c = Math.Cos(a), s = Math.Sin(a), bx = yx * c + zx * s, by = yy * c + zy * s, bz = yz * c + zz * s, cx = zx * c - yx * s, cy = zy * c - yy * s, cz = zz * c - yz * s; yx = bx; yy = by; yz = bz; zx = cx; zy = cy; zz = cz; return this; }
        /// <summary>오른쪽이 아래로 a</summary>
        public Batch Roll(double a) { double c = Math.Cos(a), s = Math.Sin(a), ax = xx * c - zx * s, ay = xy * c - zy * s, az = xz * c - zz * s, cx = zx * c + xx * s, cy = zy * c + xy * s, cz = zz * c + xz * s; xx = ax; xy = ay; xz = az; zx = cx; zy = cy; zz = cz; return this; }
        public Batch Scale(double k) => Scale(k, k, k); public Batch Scale(double x, double y, double z) { xx *= x; xy *= x; xz *= x; yx *= y; yy *= y; yz *= y; zx *= z; zy *= z; zz *= z; return this; }
        public V3 At(double x, double y, double z) => new V3(ox + xx * x + yx * y + zx * z, oy + xy * x + yy * y + zy * z, oz + xz * x + yz * y + zz * z);
        void P(double x, double y, double z, double nx, double ny, double nz)
        {
            if (N + Stride > V.Length) Array.Resize(ref V, V.Length * 2); var v = V; int i = N; v[i] = (float)(ox + xx * x + yx * y + zx * z); v[i + 1] = (float)(oy + xy * x + yy * y + zy * z); v[i + 2] = (float)(oz + xz * x + yz * y + zz * z); v[i + 3] = (float)(xx * nx + yx * ny + zx * nz); v[i + 4] = (float)(xy * nx + yy * ny + zy * nz); v[i + 5] = (float)(xz * nx + yz * ny + zz * nz); v[i + 6] = _r; v[i + 7] = _g; v[i + 8] = _b; v[i + 9] = _a; v[i + 10] = _gl; v[i + 11] = _em; N = i + Stride;
        }
        public void Tri(V3 a, V3 b, V3 c) { V3 n = V3.Cross(b - a, c - a).Norm; P(a.X, a.Y, a.Z, n.X, n.Y, n.Z); P(b.X, b.Y, b.Z, n.X, n.Y, n.Z); P(c.X, c.Y, c.Z, n.X, n.Y, n.Z); }
        public void Quad(V3 a, V3 b, V3 c, V3 d) { Tri(a, b, c); Tri(a, c, d); }
        public void QuadN(V3 a, V3 b, V3 c, V3 d, V3 n) { P(a.X, a.Y, a.Z, n.X, n.Y, n.Z); P(b.X, b.Y, b.Z, n.X, n.Y, n.Z); P(c.X, c.Y, c.Z, n.X, n.Y, n.Z); P(a.X, a.Y, a.Z, n.X, n.Y, n.Z); P(c.X, c.Y, c.Z, n.X, n.Y, n.Z); P(d.X, d.Y, d.Z, n.X, n.Y, n.Z); }
        /// <summary>꼭짓점마다 어둡기를 다르게 (구석 그늘)</summary>
        public void QuadAo(V3 a, V3 b, V3 c, V3 d, V3 n, double ka, double kb, double kc, double kd) { float r = _r, g = _g, l = _b; Action<V3, double> q = (p, k) => { _r = r * (float)k; _g = g * (float)k; _b = l * (float)k; P(p.X, p.Y, p.Z, n.X, n.Y, n.Z); }; if (ka + kc > kb + kd) { q(a, ka); q(b, kb); q(c, kc); q(a, ka); q(c, kc); q(d, kd); } else { q(b, kb); q(c, kc); q(d, kd); q(b, kb); q(d, kd); q(a, ka); } _r = r; _g = g; _b = l; }
        /// <summary>가운데 (x,y,z), 크기 (w,d,h), 모서리를 c 만큼 깎은 상자</summary>
        public void Box(double x, double y, double z, double w, double d, double h, double c = 0)
        {
            double a = w / 2, b = d / 2, e = h / 2; c = Math.Min(c, Math.Min(a, Math.Min(b, e)) * 0.98); double a1 = a - c, b1 = b - c, e1 = e - c;
            for (int s = -1; s <= 1; s += 2)
            {
                F(x, y, z, new V3(s * a, -b1, -e1), new V3(s * a, b1, -e1), new V3(s * a, b1, e1), new V3(s * a, -b1, e1), new V3(s, 0, 0)); F(x, y, z, new V3(-a1, s * b, -e1), new V3(a1, s * b, -e1), new V3(a1, s * b, e1), new V3(-a1, s * b, e1), new V3(0, s, 0)); F(x, y, z, new V3(-a1, -b1, s * e), new V3(a1, -b1, s * e), new V3(a1, b1, s * e), new V3(-a1, b1, s * e), new V3(0, 0, s));
                if (c <= 0) continue; const double q = 0.70710678;
                for (int t = -1; t <= 1; t += 2)
                {
                    F(x, y, z, new V3(s * a, t * b1, -e1), new V3(s * a1, t * b, -e1), new V3(s * a1, t * b, e1), new V3(s * a, t * b1, e1), new V3(s * q, t * q, 0)); F(x, y, z, new V3(s * a, -b1, t * e1), new V3(s * a1, -b1, t * e), new V3(s * a1, b1, t * e), new V3(s * a, b1, t * e1), new V3(s * q, 0, t * q)); F(x, y, z, new V3(-a1, s * b, t * e1), new V3(-a1, s * b1, t * e), new V3(a1, s * b1, t * e), new V3(a1, s * b, t * e1), new V3(0, s * q, t * q));
                    for (int u = -1; u <= 1; u += 2) { const double k = 0.57735; P(x + s * a, y + t * b1, z + u * e1, s * k, t * k, u * k); P(x + s * a1, y + t * b, z + u * e1, s * k, t * k, u * k); P(x + s * a1, y + t * b1, z + u * e, s * k, t * k, u * k); }
                }
            }
        }
        void F(double x, double y, double z, V3 a, V3 b, V3 c, V3 d, V3 n) { P(x + a.X, y + a.Y, z + a.Z, n.X, n.Y, n.Z); P(x + b.X, y + b.Y, z + b.Z, n.X, n.Y, n.Z); P(x + c.X, y + c.Y, z + c.Z, n.X, n.Y, n.Z); P(x + a.X, y + a.Y, z + a.Z, n.X, n.Y, n.Z); P(x + c.X, y + c.Y, z + c.Z, n.X, n.Y, n.Z); P(x + d.X, y + d.Y, z + d.Z, n.X, n.Y, n.Z); }
        /// <summary>(반지름, 높이) 줄을 z 축으로 돌림</summary>
        public void Lathe(double x, double y, double z, double[] rz, int seg = 16)
        {
            for (int i = 0; i + 3 < rz.Length; i += 2) { double r1 = rz[i], z1 = rz[i + 1], r2 = rz[i + 2], z2 = rz[i + 3]; double nr = z2 - z1, nz = r1 - r2, l = Math.Sqrt(nr * nr + nz * nz); if (l < 1e-9) continue; nr /= l; nz /= l; for (int k = 0; k < seg; k++) { double a = Math.PI * 2 * k / seg, b = Math.PI * 2 * (k + 1) / seg, ca = Math.Cos(a), sa = Math.Sin(a), cb = Math.Cos(b), sb = Math.Sin(b); P(x + ca * r1, y + sa * r1, z + z1, ca * nr, sa * nr, nz); P(x + cb * r1, y + sb * r1, z + z1, cb * nr, sb * nr, nz); P(x + cb * r2, y + sb * r2, z + z2, cb * nr, sb * nr, nz); P(x + ca * r1, y + sa * r1, z + z1, ca * nr, sa * nr, nz); P(x + cb * r2, y + sb * r2, z + z2, cb * nr, sb * nr, nz); P(x + ca * r2, y + sa * r2, z + z2, ca * nr, sa * nr, nz); } }
        }
        /// <summary>앞(+Y)으로 뻗는 원기둥</summary>
        public void Rod(double x, double y, double z, double r, double len, int seg = 10, double r2 = -1) { if (r2 < 0) r2 = r; Push(); Move(x, y, z); Pitch(-Math.PI / 2); Lathe(0, 0, 0, new[] { 0, 0, r, 0, r2, len, 0, len }, seg); Pop(); }
        public void Ball(double x, double y, double z, double r, int seg = 12) { int m = seg / 2; var p = new double[(m + 1) * 2]; for (int i = 0; i <= m; i++) { double t = Math.PI * i / m; p[i * 2] = Math.Sin(t) * r; p[i * 2 + 1] = -Math.Cos(t) * r; } Lathe(x, y, z, p, seg); }
        public void Add(Batch o) { while (N + o.N > V.Length) Array.Resize(ref V, V.Length * 2); Array.Copy(o.V, 0, V, N, o.N); N += o.N; Dirty = true; }
    }

    internal sealed class Cam { public V3 P; public double Yaw, Pitch, Roll, Fov = 75; public V3 F => V3.Dir(Yaw, Pitch); /// <summary>fov = 세로 각도(도)</summary>
        public V3 R { get { V3 r = new V3(Math.Cos(Yaw), -Math.Sin(Yaw), 0); return r * Math.Cos(Roll) - V3.Cross(r, F) * Math.Sin(Roll); } } public V3 U => V3.Cross(R, F); }
    /// <summary>한 장면의 빛과 색</summary>
    internal sealed class Look { public V3 Sun = new V3(-0.4, -0.3, 0.86); public uint SunC = 0xFFFFFF, AmbU = 0x8090B0, AmbD = 0x303848, Fog = 0x101828; public double SunI = 1, AmbI = 1, FogD = 0.012, Shadow = 1, Range = 60, Bloom = 0.42; public readonly float[] Ext = new float[16]; public void SetExt(int i, uint c, double w) { Ext[i * 4] = Batch.Lin(c >> 16); Ext[i * 4 + 1] = Batch.Lin(c >> 8); Ext[i * 4 + 2] = Batch.Lin(c); Ext[i * 4 + 3] = (float)w; } public float M1, M2, M3; }

    internal sealed class Gfx : IDisposable
    {
        readonly Dx _d; IntPtr _vsMesh, _psMesh, _psGlass, _vsShadow, _vsSpark, _psSpark, _vsFull, _psSky, _psDown, _psUp, _psFinal, _layMesh, _laySpark, _cbFrame, _cbObj, _bNone, _bAdd, _dOn, _dRead, _dOff, _rs, _rsShadow, _sLin, _sCmp, _vbSpark, _shTex, _shDsv, _shSrv, _ms, _msRtv, _dep, _depDsv, _hdr, _hdrSrv; readonly IntPtr[] _bt = new IntPtr[6], _bs = new IntPtr[6], _br = new IntPtr[6]; readonly int[] _bw = new int[6], _bh = new int[6]; int _w, _h; readonly float[] _f = new float[280], _o = new float[24];
        public readonly byte[] UiVs, UiPs; readonly byte[][] _code; readonly byte[] _src;
        const int SpStride = 11, SpCap = SpStride * 6 * 4000; readonly float[] _sp = new float[SpCap]; int _sn;
        struct Pl { public V3 P; public float R, Cr, Cg, Cb, I; } readonly List<Pl> _pl = new List<Pl>(); V3 _r, _u, _fw; V3 _eye; float[] _vp; double _tx, _ty;
        public double Time; public bool Calm; public float Bright = 1, Gray, Edge; public uint EdgeC;

        public Gfx(Dx d)
        {
            _d = d; _src = Res("shaders.hlsl").Concat(Res("scene.hlsl")).ToArray(); var jobs = new[] { "VsMesh:vs", "PsMesh:ps", "PsGlass:ps", "VsShadow:vs", "VsSpark:vs", "PsSpark:ps", "VsFull:vs", "PsSky:ps", "PsDown:ps", "PsUp:ps", "PsFinal:ps", "VsUi:vs", "PsUi:ps" };
            var o = Ready(jobs.Length); if (o == null) { o = new byte[jobs.Length][]; System.Threading.Tasks.Parallel.For(0, jobs.Length, i => { var p = jobs[i].Split(':'); o[i] = d.Compile(_src, p[0], p[1] + "_4_0"); }); } _code = o;
            _vsMesh = d.VS(o[0]); _psMesh = d.PS(o[1]); _psGlass = d.PS(o[2]); _vsShadow = d.VS(o[3]); _vsSpark = d.VS(o[4]); _psSpark = d.PS(o[5]); _vsFull = d.VS(o[6]); _psSky = d.PS(o[7]); _psDown = d.PS(o[8]); _psUp = d.PS(o[9]); _psFinal = d.PS(o[10]); UiVs = o[11]; UiPs = o[12];
            _layMesh = d.Layout(o[0], "POSITION", 3, "NORMAL", 3, "COLOR", 4, "TEXCOORD", 2); _laySpark = d.Layout(o[4], "POSITION", 3, "TEXCOORD", 2, "COLOR", 4, "TEXCOORD1", 2); _cbFrame = d.Buffer(1120, 4, true); _cbObj = d.Buffer(96, 4, true); _bNone = d.Blend(0); _bAdd = d.Blend(2); _dOn = d.Depth(true, true); _dRead = d.Depth(true, false); _dOff = d.Depth(false, false); _rs = d.Raster(0, 0); _rsShadow = d.Raster(500, 1.5f); _sLin = d.Sampler(0x15, 3); _sCmp = d.Sampler(0x94, 3); _vbSpark = d.Buffer(SpCap * 4, 1, true);
            _shTex = d.Texture(2048, 2048, 39, 0x40 | 8, 1, 1, null, 0); _shDsv = d.Dsv(_shTex, 40, false); _shSrv = d.Srv(_shTex, 41);
        }
        static byte[] Res(string n) { using (var s = typeof(Gfx).Assembly.GetManifestResourceStream(n)) { if (s == null) return null; var b = new byte[s.Length]; s.Read(b, 0, b.Length); return b; } }
        // 미리 번역해 넣어 둔 셰이더(shaders.bin). 소스와 맞지 않으면 쓰지 않고 그 자리에서 번역
        static uint Hash(byte[] b) { uint h = 2166136261; foreach (byte x in b) if (x != 13) h = (h ^ x) * 16777619; return h; }
        byte[][] Ready(int n) { var b = Res("shaders.bin"); if (b == null || b.Length < 8) return null; using (var r = new BinaryReader(new MemoryStream(b))) { if (r.ReadUInt32() != Hash(_src) || r.ReadInt32() != n) return null; var o = new byte[n][]; for (int i = 0; i < n; i++) o[i] = r.ReadBytes(r.ReadInt32()); return o; } }
        public void SaveCode(string f) { using (var w = new BinaryWriter(File.Create(f))) { w.Write(Hash(_src)); w.Write(_code.Length); foreach (var c in _code) { w.Write(c.Length); w.Write(c); } } }
        void Size(int w, int h)
        {
            if (w == _w && h == _h) return; _w = w; _h = h; Free(); _ms = _d.Texture(w, h, 10, 0x20, 1, 4, null, 0); _msRtv = _d.Rtv(_ms); _dep = _d.Texture(w, h, 39, 0x40, 1, 4, null, 0); _depDsv = _d.Dsv(_dep, 40, true); _hdr = _d.Texture(w, h, 10, 0x20 | 8, 1, 1, null, 0); _hdrSrv = _d.Srv(_hdr);
            for (int i = 0; i < 6; i++) { _bw[i] = Math.Max(1, w >> (i + 1)); _bh[i] = Math.Max(1, h >> (i + 1)); _bt[i] = _d.Texture(_bw[i], _bh[i], 10, 0x20 | 8, 1, 1, null, 0); _bs[i] = _d.Srv(_bt[i]); _br[i] = _d.Rtv(_bt[i]); }
        }
        void Free() { Dx.Rel(ref _msRtv); Dx.Rel(ref _ms); Dx.Rel(ref _depDsv); Dx.Rel(ref _dep); Dx.Rel(ref _hdrSrv); Dx.Rel(ref _hdr); for (int i = 0; i < 6; i++) { Dx.Rel(ref _bs[i]); Dx.Rel(ref _br[i]); Dx.Rel(ref _bt[i]); } }

        // ── 한 프레임: Begin → Light · Spark 를 쌓기 → Draw ──
        public void Begin(Cam c, int w, int h, float shiftX = 0) { Size(w, h); _pl.Clear(); _sn = 0; _r = c.R; _u = c.U; _fw = c.F; _eye = c.P; _ty = Math.Tan(c.Fov * Math.PI / 360); _tx = _ty * w / h; var p = Mx.Persp(_tx, _ty, 0.05, 400); p[8] = shiftX; _vp = Mx.Mul(Mx.Look(c.P, c.F, _u), p); }
        public void Light(V3 p, double r, uint c, double i) { if (i <= 0.01) return; V3 d = p - _eye; double dist = d.Len; if (dist > r + 70 || d.Dot(_fw) < -r) return; _pl.Add(new Pl { P = p, R = (float)r, Cr = Batch.Lin(c >> 16) * (float)i, Cg = Batch.Lin(c >> 8) * (float)i, Cb = Batch.Lin(c) * (float)i, I = (float)(i * r / (4 + dist)) }); }
        void Sv(V3 p, float u, float v, float r, float g, float b, float k, float e) { var s = _sp; int i = _sn; s[i] = (float)p.X; s[i + 1] = (float)p.Y; s[i + 2] = (float)p.Z; s[i + 3] = u; s[i + 4] = v; s[i + 5] = r; s[i + 6] = g; s[i + 7] = b; s[i + 8] = 1; s[i + 9] = k; s[i + 10] = e; _sn = i + SpStride; }
        void Sq(V3 c, V3 a, V3 b, uint col, float kind, double i) { if (_sn + SpStride * 6 > SpCap || i <= 0) return; float r = Batch.Lin(col >> 16), g = Batch.Lin(col >> 8), l = Batch.Lin(col), e = (float)i; V3 p0 = c - a - b, p1 = c + a - b, p2 = c + a + b, p3 = c - a + b; Sv(p0, -1, -1, r, g, l, kind, e); Sv(p1, 1, -1, r, g, l, kind, e); Sv(p2, 1, 1, r, g, l, kind, e); Sv(p0, -1, -1, r, g, l, kind, e); Sv(p2, 1, 1, r, g, l, kind, e); Sv(p3, -1, 1, r, g, l, kind, e); }
        /// <summary>빛나는 점 (kind 0) · 고리 (1)</summary>
        public void Spark(V3 p, double size, uint c, double i, int kind = 0) => Sq(p, _r * size, _u * size, c, kind, i);
        /// <summary>바닥에 누운 고리 · 네모</summary>
        public void Flat(V3 p, double size, uint c, double i, int kind = 1) => Sq(p, new V3(size, 0, 0), new V3(0, size, 0), c, kind, i);
        /// <summary>두 점을 잇는 빛줄기</summary>
        public void Beam(V3 a, V3 b, double w, uint c, double i) { V3 d = b - a, m = (a + b) * 0.5; if (d.Len < 1e-6) return; V3 s = V3.Cross(d, m - _eye).Norm * w; Sq(m, s, d * 0.5, c, 2, i); }
        public bool Project(V3 p, out float x, out float y) { float[] m = _vp; double w = p.X * m[3] + p.Y * m[7] + p.Z * m[11] + m[15]; x = y = 0; if (w < 0.05) return false; x = (float)((p.X * m[0] + p.Y * m[4] + p.Z * m[8] + m[12]) / w * 0.5 + 0.5) * _w; y = (float)(0.5 - (p.X * m[1] + p.Y * m[5] + p.Z * m[9] + m[13]) / w * 0.5) * _h; return true; }

        void Put(Batch b) { if (b == null || b.N == 0) return; if (b.Buf == IntPtr.Zero || b.Cap < b.N) { Dx.Rel(ref b.Buf); b.Cap = Math.Max(b.N * 3 / 2, b.V.Length); b.Buf = _d.Buffer(b.Cap * 4, 1, true); b.Dirty = true; } if (b.Dirty) { _d.Write(b.Buf, b.V, b.N); b.Dirty = false; } _d.Verts(b.Buf, Batch.Stride * 4); _d.Draw(b.Count); }
        void Post(float a, float b, float c, float d) { _o[16] = a; _o[17] = b; _o[18] = c; _o[19] = d; _d.Write(_cbObj, _o, 24); }
        void Frame(float[] vp, float[] lvp, Look k, V3 eye)
        {
            Buffer.BlockCopy(vp, 0, _f, 0, 64); Buffer.BlockCopy(lvp, 0, _f, 64, 64); int o = 32; Action<double, double, double, double> put = (a, b, c, d) => { _f[o++] = (float)a; _f[o++] = (float)b; _f[o++] = (float)c; _f[o++] = (float)d; }; Action<uint, double, double> col = (c, i, w) => put(Batch.Lin(c >> 16) * i, Batch.Lin(c >> 8) * i, Batch.Lin(c) * i, w); V3 s = k.Sun.Norm;
            put(eye.X, eye.Y, eye.Z, Time); put(s.X, s.Y, s.Z, k.Shadow); col(k.SunC, k.SunI * Bright, Calm ? 1 : 0); col(k.AmbU, k.AmbI * Bright, 0); col(k.AmbD, k.AmbI * Bright, 0); col(k.Fog, 1, k.FogD); V3 r = _r * _tx, u = _u * _ty; put(r.X, r.Y, r.Z, 0); put(u.X, u.Y, u.Z, 0); put(_fw.X, _fw.Y, _fw.Z, 0);
            int np = Math.Min(24, _pl.Count); put(np, k.M1, k.M2, k.M3); for (int i = 0; i < 24; i++) if (i < np) put(_pl[i].P.X, _pl[i].P.Y, _pl[i].P.Z, 1 / _pl[i].R); else put(0, 0, 0, 1); for (int i = 0; i < 24; i++) if (i < np) put(_pl[i].Cr, _pl[i].Cg, _pl[i].Cb, 0); else put(0, 0, 0, 0); Array.Copy(k.Ext, 0, _f, o, 16); _d.Write(_cbFrame, _f, 280);
        }
        /// <summary>still = 잘 안 바뀌는 땅, dyn = 매 프레임, glass = 빛나는 막, view = 손에 든 것(항상 맨 앞, 카메라 좌표계로 세계에 놓은 것)</summary>
        public void Draw(Look k, V3 focus, Batch still, Batch dyn, Batch glass, Batch view, double viewFov = 55)
        {
            int w = _w, h = _h; _pl.Sort((a, b) => b.I.CompareTo(a.I)); V3 s = k.Sun.Norm; V3 up = Math.Abs(s.Z) > 0.98 ? new V3(0, 1, 0) : new V3(0, 0, 1); V3 sr = V3.Cross(up, s).Norm, su = V3.Cross(s, sr); double tex = k.Range / 2048; double a = Math.Floor(focus.Dot(sr) / tex) * tex, b2 = Math.Floor(focus.Dot(su) / tex) * tex, c = focus.Dot(s); V3 fc = sr * a + su * b2 + s * c;
            var lvp = Mx.Mul(Mx.Look(fc + s * 90, -s, up), Mx.Ortho(k.Range, k.Range, 10, 200)); Frame(_vp, lvp, k, _eye); _d.Const(0, _cbFrame); _d.Const(1, _cbObj); _d.Samp(0, _sLin); _d.Samp(1, _sCmp);
            _d.Tex(1, IntPtr.Zero); _d.Target(IntPtr.Zero, _shDsv); _d.ClearDepth(_shDsv); _d.Viewport(0, 0, 2048, 2048); _d.State(_bNone, _dOn, _rsShadow); _d.Shader(_vsShadow, IntPtr.Zero, _layMesh); Put(still); Put(dyn);
            _d.Target(_msRtv, _depDsv); _d.Clear(_msRtv, 0, 0, 0, 1); _d.ClearDepth(_depDsv); _d.Viewport(0, 0, w, h); _d.State(_bNone, _dOn, _rs); _d.Tex(1, _shSrv); _d.Shader(_vsMesh, _psMesh, _layMesh); Put(still); Put(dyn);
            _d.State(_bNone, _dRead, _rs); _d.Shader(_vsFull, _psSky, IntPtr.Zero); _d.Draw(3);
            if (glass != null && glass.N > 0) { _d.State(_bAdd, _dRead, _rs); _d.Shader(_vsMesh, _psGlass, _layMesh); Put(glass); }
            if (_sn > 0) { _d.State(_bAdd, _dRead, _rs); _d.Shader(_vsSpark, _psSpark, _laySpark); _d.Write(_vbSpark, _sp, _sn); _d.Verts(_vbSpark, SpStride * 4); _d.Draw(_sn / SpStride); }
            if (view != null && view.N > 0) { double t = Math.Tan(viewFov * Math.PI / 360); Frame(Mx.Mul(Mx.Look(_eye, _fw, _u), Mx.Persp(t * w / h, t, 0.02, 20)), lvp, k, _eye); _d.ClearDepth(_depDsv); _d.State(_bNone, _dOn, _rs); _d.Shader(_vsMesh, _psMesh, _layMesh); Put(view); }
            _d.Resolve(_hdr, _ms, 10);
            _d.State(_bNone, _dOff, _rs); _d.Shader(_vsFull, _psDown, IntPtr.Zero); IntPtr src = _hdrSrv; int sw = w, shh = h; for (int i = 0; i < 6; i++) { _d.Tex(2, IntPtr.Zero); _d.Target(_br[i], IntPtr.Zero); _d.Viewport(0, 0, _bw[i], _bh[i]); Post(0.5f / sw, 0.5f / shh, i == 0 ? 0.95f : 0, 0); _d.Tex(2, src); _d.Draw(3); src = _bs[i]; sw = _bw[i]; shh = _bh[i]; }
            _d.State(_bAdd, _dOff, _rs); _d.Shader(_vsFull, _psUp, IntPtr.Zero); for (int i = 4; i >= 0; i--) { _d.Tex(2, IntPtr.Zero); _d.Target(_br[i], IntPtr.Zero); _d.Viewport(0, 0, _bw[i], _bh[i]); Post(1f / _bw[i + 1], 1f / _bh[i + 1], 0, 0.85f); _d.Tex(2, _bs[i + 1]); _d.Draw(3); }
            _d.State(_bNone, _dOff, _rs); _d.Tex(2, IntPtr.Zero); _d.Target(_d.BackRtv, IntPtr.Zero); _d.Viewport(0, 0, w, h); _o[20] = (EdgeC >> 16 & 255) / 255f; _o[21] = (EdgeC >> 8 & 255) / 255f; _o[22] = (EdgeC & 255) / 255f; Post((float)k.Bloom * (Calm ? 0.65f : 1), 1, Gray, Edge); _d.Shader(_vsFull, _psFinal, IntPtr.Zero); _d.Tex(2, _hdrSrv); _d.Tex(3, _bs[0]); _d.Draw(3); _d.Tex(2, IntPtr.Zero); _d.Tex(3, IntPtr.Zero);
        }
        public void Drop(Batch b) { if (b != null) { Dx.Rel(ref b.Buf); b.Cap = 0; b.Dirty = true; } }
        public void Dispose() { Free(); foreach (var f in GetType().GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)) if (f.FieldType == typeof(IntPtr)) { var p = (IntPtr)f.GetValue(this); Dx.Rel(ref p); f.SetValue(this, IntPtr.Zero); } }
    }
}

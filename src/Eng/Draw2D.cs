// 화면 위 2D: 글자(글리프 모음) · 둥근 상자 · 호 · 선을 한 번에 모아 그림
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace NowPlay
{
    internal sealed class Draw2D
    {
        const int Stride = 13, Atlas = 2048; readonly Dx _d; readonly IntPtr _vs, _ps, _lay, _vb, _cb, _blend, _depth, _raster, _samp; IntPtr _tex, _srv; float[] _v = new float[Stride * 6 * 1500]; int _n; const int Cap = Stride * 6 * 6000;
        struct Gl { public float U0, V0, U1, V1, W, H, Adv; public int Ox, Oy; }
        readonly Dictionary<long, Gl> _g = new Dictionary<long, Gl>(); int _ax = 1, _ay = 1, _row; readonly Bitmap _bmp = new Bitmap(256, 256, PixelFormat.Format32bppRgb); readonly Graphics _gr; readonly Dictionary<int, Font> _fonts = new Dictionary<int, Font>(); readonly byte[] _px = new byte[256 * 256 * 4];
        public int W, H; public float Alpha = 1; public static readonly FontFamily Face = MakeFace(); static FontFamily MakeFace() { foreach (var n in new[] { "Malgun Gothic", "Segoe UI", "Arial" }) try { return new FontFamily(n); } catch { } return FontFamily.GenericSansSerif; }

        public Draw2D(Dx d, byte[] vs, byte[] ps)
        {
            _d = d; _vs = d.VS(vs); _ps = d.PS(ps); _lay = d.Layout(vs, "POSITION", 2, "TEXCOORD", 2, "COLOR", 4, "TEXCOORD1", 4, "TEXCOORD2", 1); _vb = d.Buffer(Cap * 4, 1, true); _cb = d.Buffer(96, 4, true); _blend = d.Blend(1); _depth = d.Depth(false, false); _raster = d.Raster(0, 0); _samp = d.Sampler(0x15, 3);
            _tex = d.Texture(Atlas, Atlas, 61, 8, 1, 1, null, 0); _srv = d.Srv(_tex); _gr = Graphics.FromImage(_bmp); _gr.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }
        public void Begin(int w, int h) { W = w; H = h; _n = 0; }
        void Put(float x, float y, float u, float v, uint c, float a, float k0, float k1, float k2, float k3, float m) { if (_n + Stride > _v.Length) Array.Resize(ref _v, Math.Min(Cap, _v.Length * 2)); if (_n + Stride > _v.Length) return; _v[_n++] = x; _v[_n++] = y; _v[_n++] = u; _v[_n++] = v; _v[_n++] = (c >> 16 & 255) / 255f; _v[_n++] = (c >> 8 & 255) / 255f; _v[_n++] = (c & 255) / 255f; _v[_n++] = a * Alpha; _v[_n++] = k0; _v[_n++] = k1; _v[_n++] = k2; _v[_n++] = k3; _v[_n++] = m; }
        void Quad(float x0, float y0, float x1, float y1, float u0, float v0, float u1, float v1, uint c, float a, float k0, float k1, float k2, float k3, float m) { Put(x0, y0, u0, v0, c, a, k0, k1, k2, k3, m); Put(x1, y0, u1, v0, c, a, k0, k1, k2, k3, m); Put(x1, y1, u1, v1, c, a, k0, k1, k2, k3, m); Put(x0, y0, u0, v0, c, a, k0, k1, k2, k3, m); Put(x1, y1, u1, v1, c, a, k0, k1, k2, k3, m); Put(x0, y1, u0, v1, c, a, k0, k1, k2, k3, m); }
        public void Box(float x, float y, float w, float h, uint c, float a = 1, float r = 0, float line = 0) { float hw = w / 2, hh = h / 2; r = Math.Min(r, Math.Min(hw, hh)); Quad(x - 1, y - 1, x + w + 1, y + h + 1, -hw - 1, -hh - 1, hw + 1, hh + 1, c, a, hw, hh, r, line, 1); }
        public void Dot(float cx, float cy, float r, uint c, float a = 1) { float e = 1 + 1.5f / r; Quad(cx - r * e, cy - r * e, cx + r * e, cy + r * e, -e, -e, e, e, c, a, 0, 0, 0, 0, 3); }
        /// <summary>호: a0 부터 sweep 만큼 (라디안, 0 = 위, 시계 방향). inner = 안쪽 반지름 비율</summary>
        public void Arc(float cx, float cy, float r, float inner, float a0, float sweep, uint c, float a = 1) { float e = 1 + 1.5f / r; Quad(cx - r * e, cy - r * e, cx + r * e, cy + r * e, -e, -e, e, e, c, a, inner, a0, sweep, 0, 2); }
        public void Line(float x0, float y0, float x1, float y1, float w, uint c, float a = 1) { float dx = x1 - x0, dy = y1 - y0, l = (float)Math.Sqrt(dx * dx + dy * dy); if (l < 0.01f) return; float nx = -dy / l * w / 2, ny = dx / l * w / 2; Put(x0 + nx, y0 + ny, 0, 0, c, a, w, l, w / 2, 0, 5); Put(x1 + nx, y1 + ny, 0, 0, c, a, w, l, w / 2, 0, 5); Put(x1 - nx, y1 - ny, 0, 0, c, a, w, l, w / 2, 0, 5); Put(x0 + nx, y0 + ny, 0, 0, c, a, w, l, w / 2, 0, 5); Put(x1 - nx, y1 - ny, 0, 0, c, a, w, l, w / 2, 0, 5); Put(x0 - nx, y0 - ny, 0, 0, c, a, w, l, w / 2, 0, 5); }
        /// <summary>위에서 아래로 색이 옅어지는 상자</summary>
        public void Fade(float x, float y, float w, float h, uint c, float aL, float aR) { Put(x, y, 0, 0, c, aL, 0, 0, 0, 0, 5); Put(x + w, y, 0, 0, c, aR, 0, 0, 0, 0, 5); Put(x + w, y + h, 0, 0, c, aR, 0, 0, 0, 0, 5); Put(x, y, 0, 0, c, aL, 0, 0, 0, 0, 5); Put(x + w, y + h, 0, 0, c, aR, 0, 0, 0, 0, 5); Put(x, y + h, 0, 0, c, aL, 0, 0, 0, 0, 5); }

        Font F(int px, bool bold) { int k = px * 2 + (bold ? 1 : 0); Font f; if (!_fonts.TryGetValue(k, out f)) _fonts[k] = f = new Font(Face, px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); return f; }
        Gl Get(char ch, int px, bool bold)
        {
            long k = ((long)ch << 16) | (long)(px * 2 + (bold ? 1 : 0)); Gl g; if (_g.TryGetValue(k, out g)) return g; var f = F(px, bold); var sf = StringFormat.GenericTypographic; float adv = ch == ' ' ? px * 0.30f : _gr.MeasureString(ch.ToString(), f, 999, sf).Width; int w = Math.Min(254, (int)Math.Ceiling(adv) + 6 + px / 4), h = Math.Min(254, (int)Math.Ceiling(px * 1.45)); g = new Gl { Adv = adv, W = w, H = h, Ox = -3, Oy = 0 };
            if (ch != ' ')
            {
                if (_ax + w + 1 > Atlas) { _ax = 1; _ay += _row + 1; _row = 0; } if (_ay + h + 1 > Atlas) { _g.Clear(); _ax = _ay = 1; _row = 0; }      // 가득 차면 처음부터 다시 (크기를 여러 번 바꿨을 때)
                _gr.Clear(Color.Black); _gr.DrawString(ch.ToString(), f, Brushes.White, 3, 0, sf); var bd = _bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb); var o = new byte[w * h]; for (int y = 0; y < h; y++) { Marshal.Copy(bd.Scan0 + y * bd.Stride, _px, 0, w * 4); for (int x = 0; x < w; x++) o[y * w + x] = _px[x * 4 + 1]; } _bmp.UnlockBits(bd);
                _d.UpdateRect(_tex, _ax, _ay, w, h, o, w); g.U0 = _ax / (float)Atlas; g.V0 = _ay / (float)Atlas; g.U1 = (_ax + w) / (float)Atlas; g.V1 = (_ay + h) / (float)Atlas; _ax += w + 1; _row = Math.Max(_row, h);
            }
            _g[k] = g; return g;
        }
        public float Width(string s, float px, bool bold = false) { int p = Math.Max(6, (int)Math.Round(px)); float w = 0; foreach (char c in s) w += Get(c, p, bold).Adv; return w; }
        /// <summary>align: 0 왼쪽 · 0.5 가운데 · 1 오른쪽. y = 글자 칸 위</summary>
        public float Text(string s, float x, float y, float px, uint c, bool bold = false, float align = 0, float a = 1)
        {
            if (string.IsNullOrEmpty(s)) return 0; int p = Math.Max(6, (int)Math.Round(px)); float w = Width(s, px, bold); x = (float)Math.Round(x - w * align); y = (float)Math.Round(y); foreach (char ch in s) { var g = Get(ch, p, bold); if (ch != ' ') { float gx = (float)Math.Round(x + g.Ox); Quad(gx, y, gx + g.W, y + g.H, g.U0, g.V0, g.U1, g.V1, c, a, 0, 0, 0, 0, 0); } x += g.Adv; } return w;
        }
        /// <summary>칸 너비에 맞게 줄을 바꿔 씀. 쓴 높이를 돌려줌</summary>
        public float Wrap(string s, float x, float y, float w, float px, uint c, bool bold = false, float align = 0, float line = 1.45f, bool draw = true)
        {
            float y0 = y; foreach (var para in s.Split('\n')) { string cur = ""; foreach (var word in para.Split(' ')) { string t = cur.Length == 0 ? word : cur + " " + word; if (cur.Length > 0 && Width(t, px, bold) > w) { if (draw) Text(cur, x + w * align, y, px, c, bold, align); y += px * line; cur = word; } else cur = t; } if (draw) Text(cur, x + w * align, y, px, c, bold, align); y += px * line; } return y - y0;
        }
        /// <summary>너비에 들어가게 글자를 줄여 씀</summary>
        public void Fit(string s, float x, float y, float w, float px, uint c, bool bold = false, float align = 0, float a = 1) { while (px > 9 && Width(s, px, bold) > w) px -= 1; Text(s, x, y, px, c, bold, align, a); }

        readonly float[] _o = new float[24];
        public void Flush() { if (_n == 0) return; _o[16] = 1f / W; _o[17] = 1f / H; _d.Write(_cb, _o, 24); _d.Const(1, _cb); _d.Target(_d.BackRtv, IntPtr.Zero); _d.Viewport(0, 0, W, H); _d.State(_blend, _depth, _raster); _d.Shader(_vs, _ps, _lay); _d.Samp(0, _samp); _d.Tex(4, _srv); _d.Write(_vb, _v, _n); _d.Verts(_vb, Stride * 4); _d.Draw(_n / Stride); _n = 0; }
    }
}

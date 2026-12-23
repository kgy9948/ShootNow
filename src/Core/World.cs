// 전장: 칸마다 높이가 있는 땅. 웨이브 사이에 칸이 솟고 꺼져 모양이 바뀐다. 충돌 · 광선 · 길 찾기.
using System;
using System.Collections.Generic;

namespace NowPlay
{
    internal sealed class World
    {
        public const int N = 30; public const double Cell = 2, Void = -40, Step = 0.56;
        public readonly double[,] Z = new double[N, N], To = new double[N, N]; readonly double[,] _from = new double[N, N], _at = new double[N, N]; double _t = 99, _end; public double Clock { get => _t; set => _t = value; } public int Version; public bool Moving => _t < _end; public readonly double[,] Warn = new double[N, N];
        public World() { for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) Z[i, j] = To[i, j] = Void; }
        public static double Pos(int i) => (i - N / 2 + 0.5) * Cell; public static int Ix(double x) => (int)Math.Floor(x / Cell) + N / 2; public static bool In(int i, int j) => i >= 0 && j >= 0 && i < N && j < N;
        public double At(double x, double y) { int i = Ix(x), j = Ix(y); return In(i, j) ? Z[i, j] : Void; } public double ToAt(double x, double y) { int i = Ix(x), j = Ix(y); return In(i, j) ? To[i, j] : Void; }

        // ── 모양 바꾸기 ──
        /// <summary>글로 쓴 모양: "f대칭 x y w h z" 채우기 · "s대칭 x y w h z0 z1 방향(n s e w)" 계단 · 대칭 1 없음 2 점대칭 4 네 방향</summary>
        public static double[,] Parse(string map)
        {
            var z = new double[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) z[i, j] = Void;
            foreach (var op in map.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var a = op.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) continue; int sym = a[0][1] - '0', x = int.Parse(a[1]), y = int.Parse(a[2]), w = int.Parse(a[3]), h = int.Parse(a[4]); Func<string, double> num = q => double.Parse(q, System.Globalization.CultureInfo.InvariantCulture);
                for (int i = x; i < x + w; i++) for (int j = y; j < y + h; j++)
                    {
                        double v = num(a[5]); if (a[0][0] == 's') { double z1 = num(a[6]); char d = a[7][0]; int n = d == 'n' || d == 's' ? h : w, k = d == 'n' ? j - y : d == 's' ? y + h - 1 - j : d == 'e' ? i - x : x + w - 1 - i; v = n > 1 ? v + (z1 - v) * k / (n - 1) : v; }
                        Set(z, i, j, v); if (sym == 2) Set(z, N - 1 - i, N - 1 - j, v); if (sym == 4) { Set(z, N - 1 - i, j, v); Set(z, i, N - 1 - j, v); Set(z, N - 1 - i, N - 1 - j, v); }
                    }
            }
            return z;
        }
        static void Set(double[,] z, int i, int j, double v) { if (In(i, j)) z[i, j] = v; }
        /// <summary>새 모양으로 (instant = 바로). 가운데에서 바깥으로 물결처럼</summary>
        public void Morph(double[,] z, bool instant, double cx = 0, double cy = 0)
        {
            Version++; _t = 0; _end = 0; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { Warn[i, j] = 0; _from[i, j] = Z[i, j]; To[i, j] = z[i, j]; if (instant) Z[i, j] = z[i, j]; double d = Math.Sqrt((Pos(i) - cx) * (Pos(i) - cx) + (Pos(j) - cy) * (Pos(j) - cy)); _at[i, j] = d * 0.035 + ((i * 7 + j * 13) % 5) * 0.03; if (!instant && _from[i, j] != To[i, j]) _end = Math.Max(_end, _at[i, j] + 0.95); }
        }
        /// <summary>칸 하나를 아래로 떨어뜨림 (자기장)</summary>
        public void Fall(int i, int j) { if (To[i, j] <= Void) return; if (!Moving) { _t = 0; _end = 0; for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) { _from[a, b] = Z[a, b]; _at[a, b] = 0; } } To[i, j] = Void; _from[i, j] = Z[i, j]; _at[i, j] = _t; _end = Math.Max(_end, _t + 0.95); }
        /// <summary>칸 하나의 높이를 바꿈 (스킬로 세우는 벽)</summary>
        public void Raise(int i, int j, double z) { if (!In(i, j)) return; if (!Moving) { _t = 0; _end = 0; for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) { _from[a, b] = Z[a, b]; _at[a, b] = 0; } } To[i, j] = z; _from[i, j] = Z[i, j]; _at[i, j] = _t - 0.55; _end = Math.Max(_end, _t + 0.36); }
        public void Tick(double dt)
        {
            if (!Moving) return; _t += dt; Version++; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { if (Z[i, j] == To[i, j]) continue; double k = Mth.Clamp((_t - _at[i, j]) / 0.9, 0, 1); double a = _from[i, j], b = To[i, j]; if (b <= Void) Z[i, j] = k >= 1 ? Void : a - 26 * k * k; else if (a <= Void) { double s = -14; Z[i, j] = k <= 0 ? Void : s + (b - s) * (1 - (1 - k) * (1 - k) * (1 - k)); } else Z[i, j] = a + (b - a) * Mth.Ease(k); if (k >= 1) Z[i, j] = b; }
        }

        // ── 부딪힘 ──
        /// <summary>반지름 r 인 몸이 디딜 수 있는 가장 높은 바닥 (top 보다 높은 칸은 벽)</summary>
        public double Ground(double x, double y, double r, double top)
        {
            double g = Void; int i0 = Ix(x - r), i1 = Ix(x + r), j0 = Ix(y - r), j1 = Ix(y + r); for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++) { if (!In(i, j)) continue; double z = Z[i, j]; if (z > top || z <= g) continue; double cx = Mth.Clamp(x, (i - N / 2) * Cell, (i - N / 2 + 1) * Cell) - x, cy = Mth.Clamp(y, (j - N / 2) * Cell, (j - N / 2 + 1) * Cell) - y; if (cx * cx + cy * cy < r * r) g = z; } return g;
        }
        /// <summary>벽(발 + step 보다 높은 칸) 밖으로 밀어냄. 부딪혔으면 true</summary>
        public bool Push(ref double x, ref double y, double r, double foot, double step)
        {
            bool hit = false; for (int it = 0; it < 3; it++)
            {
                double best = 0, bx = 0, by = 0; int i0 = Ix(x - r), i1 = Ix(x + r), j0 = Ix(y - r), j1 = Ix(y + r);
                for (int i = i0; i <= i1; i++) for (int j = j0; j <= j1; j++)
                    {
                        if (!In(i, j) || Z[i, j] <= foot + step) continue; double x0 = (i - N / 2) * Cell, y0 = (j - N / 2) * Cell, cx = Mth.Clamp(x, x0, x0 + Cell), cy = Mth.Clamp(y, y0, y0 + Cell), dx = x - cx, dy = y - cy, d2 = dx * dx + dy * dy; if (d2 >= r * r) continue; double pen, px, py;
                        if (d2 > 1e-12) { double d = Math.Sqrt(d2); pen = r - d; px = dx / d; py = dy / d; }
                        else { double l = x - x0, q = x0 + Cell - x, b = y - y0, t = y0 + Cell - y, m = Math.Min(Math.Min(l, q), Math.Min(b, t)); pen = m + r; px = m == l ? -1 : m == q ? 1 : 0; py = px != 0 ? 0 : m == b ? -1 : 1; }
                        if (pen > best) { best = pen; bx = px; by = py; }
                    }
                if (best <= 1e-6) break; x += bx * (best + 1e-5); y += by * (best + 1e-5); hit = true;
            } return hit;
        }
        /// <summary>광선이 땅 · 벽에 닿는 거리 (안 닿으면 max)</summary>
        public double Ray(V3 o, V3 d, double max, out V3 n)
        {
            n = new V3(0, 0, 1); int i = Ix(o.X), j = Ix(o.Y); double t = 0; int si = d.X > 0 ? 1 : -1, sj = d.Y > 0 ? 1 : -1; double inf = 1e18; double tx = Math.Abs(d.X) < 1e-12 ? inf : (((i - N / 2) + (si > 0 ? 1 : 0)) * Cell - o.X) / d.X, ty = Math.Abs(d.Y) < 1e-12 ? inf : (((j - N / 2) + (sj > 0 ? 1 : 0)) * Cell - o.Y) / d.Y, dx = Math.Abs(d.X) < 1e-12 ? inf : Cell / Math.Abs(d.X), dy = Math.Abs(d.Y) < 1e-12 ? inf : Cell / Math.Abs(d.Y); int side = 0;
            for (int k = 0; k < 200 && t < max; k++)
            {
                double te = Math.Min(max, Math.Min(tx, ty)), h = In(i, j) ? Z[i, j] : Void; double z0 = o.Z + d.Z * t, z1 = o.Z + d.Z * te;
                if (z0 < h - 1e-9) { if (k == 0) return 0; n = side == 1 ? new V3(-si, 0, 0) : new V3(0, -sj, 0); return t; } if (z1 < h) { n = new V3(0, 0, 1); return (h - o.Z) / d.Z; }
                t = te; if (tx < ty) { tx += dx; i += si; side = 1; } else { ty += dy; j += sj; side = 2; }
            } return max;
        }
        public bool Sees(V3 a, V3 b) { V3 d = b - a, n; double l = d.Len; return l < 1e-6 || Ray(a, d * (1 / l), l, out n) >= l - 0.02; }

        // ── 길: 목표 칸에서 거꾸로 퍼뜨린 거리 ──
        public readonly double[,] Dist = new double[N, N]; readonly Queue<int> _q = new Queue<int>(); readonly bool[,] _inq = new bool[N, N];
        /// <summary>a 칸에서 b 칸으로 가는 값 (못 가면 무한)</summary>
        static double Cost(double za, double zb) { if (zb <= Void + 1 || za <= Void + 1) return 1e9; double u = zb - za; return u <= Step ? u < -3.2 ? 1e9 : 1 : u <= 1.12 ? 2.2 : 1e9; }
        public void Flow(double x, double y) => Flow(x, y, Dist);
        public void Flow(double x, double y, double[,] dist) { _one[0] = new V3(x, y, 0); Flow(_one, 1, dist); } readonly V3[] _one = new V3[1];
        /// <summary>여러 자리 가운데 가장 가까운 곳까지의 거리</summary>
        public void Flow(V3[] from, int count, double[,] dist)
        {
            for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) dist[a, b] = 1e9; int i, j; _q.Clear(); for (int k = 0; k < count; k++) { i = Ix(from[k].X); j = Ix(from[k].Y); if (!In(i, j) || _inq[i, j]) continue; dist[i, j] = 0; _q.Enqueue(i * N + j); _inq[i, j] = true; } int guard = 0;
            while (_q.Count > 0 && guard++ < 40000) { int c = _q.Dequeue(); i = c / N; j = c % N; _inq[i, j] = false; double d0 = dist[i, j]; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { if (a == 0 && b == 0) continue; int p = i + a, q = j + b; if (!In(p, q)) continue; double c1 = Cost(To[p, q], To[i, j]); if (c1 > 1e8) continue; if (a != 0 && b != 0) { if (Cost(To[p, q], To[i, q]) > 1.5 || Cost(To[p, q], To[p, j]) > 1.5 || Cost(To[i, q], To[i, j]) > 1.5 || Cost(To[p, j], To[i, j]) > 1.5) continue; c1 *= 1.4142; } if (d0 + c1 < dist[p, q] - 1e-6) { dist[p, q] = d0 + c1; if (!_inq[p, q]) { _inq[p, q] = true; _q.Enqueue(p * N + q); } } } }
            _q.Clear(); Array.Clear(_inq, 0, _inq.Length);
        }
        /// <summary>목표로 가는 방향 (길이 없으면 0)</summary>
        public V3 Toward(double x, double y, double[,] dist)
        {
            int i = Ix(x), j = Ix(y); if (!In(i, j)) return default(V3); double best = dist[i, j]; if (best > 1e8) best = 1e18; int bi = -1, bj = -1; for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int p = i + a, q = j + b; if (a == 0 && b == 0 || !In(p, q) || dist[p, q] >= best) continue; if (Cost(To[i, j], To[p, q]) > 1e8) continue; if (a != 0 && b != 0 && (Cost(To[i, j], To[i, q]) > 1.5 || Cost(To[i, j], To[p, j]) > 1.5 || Cost(To[i, q], To[p, q]) > 1.5 || Cost(To[p, j], To[p, q]) > 1.5)) continue; best = dist[p, q]; bi = p; bj = q; }
            if (bi < 0) return default(V3); V3 d = new V3(Pos(bi) - x, Pos(bj) - y, 0); double l = d.Len; return l < 1e-6 ? d : d * (1 / l);
        }
    }
}

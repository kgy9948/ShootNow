// 시험용 자동 플레이어: 길을 찾아 움직이고, 보이는 봇을 사람처럼 조금 늦게 · 조금 빗나가게 쏨
using System;
using System.Linq;

namespace NowPlay
{
    internal sealed class Bot
    {
        readonly Game _g; readonly Rng _r; readonly double _skill; double _yaw, _pitch, _t, _side = 1, _sideT, _react, _dash; int _tgt; readonly double[,] _d = new double[World.N, World.N]; double _flow; V3 _err; public Bot(Game g, ulong seed, double skill = 0.7) { _g = g; _r = new Rng(seed); _skill = skill; _yaw = g.Yaw; }
        public Cmd Next()
        {
            var g = _g; var c = new Cmd(); _t += Game.Dt; if (g.Offer != null) g.Pick(_r.Int(g.Offer.Length)); V3 eye = g.Eye; Unit best = null; double bs = 1e9; foreach (var u in g.Foes) { if (u.S == St.Spawn || u.Safe) continue; double d = (u.Mid - eye).Len; if (!g.W.Sees(eye, u.Mid)) continue; double s = d + (u.Id == _tgt ? -4 : 0) + (u.Kind == Foe.Shield && u.Open <= 0 ? 12 : 0) - (u.Kind == Foe.Sniper ? 12 : 0); if (s < bs) { bs = s; best = u; } }
            V3 goal = default(V3); bool go = false; if ((_flow -= Game.Dt) <= 0) { _flow = 0.25; V3 to; if (g.Phase == "lesson") { to = g.Lesson < 2 ? new V3(0, World.Pos(15), 0) : new V3(0, World.Pos(15), 0); } else if (g.Ending) to = default(V3); else if (g.St.Goal == Goal.Nodes && g.Nodes.Any(n => !n.Done)) to = g.Nodes.Where(n => !n.Done).OrderBy(n => (n.P - g.P).Len).First().P; else if (g.St.Goal == Goal.Zone) to = new V3(Math.Sin(_t * 0.3) * 5, Math.Cos(_t * 0.3) * 5, 0); else { var f = g.Foes.OrderBy(u => (u.P - g.P).Len).FirstOrDefault(); to = f != null ? f.P : new V3(Math.Sin(_t * 0.2) * 8, Math.Cos(_t * 0.2) * 8, 0); } g.W.Flow(to.X, to.Y, _d); } goal = g.W.Toward(g.P.X, g.P.Y, _d); go = goal.Len > 0.1;
            if ((_sideT -= Game.Dt) <= 0) { _sideT = 0.5 + _r.D(); _side = _r.Hit(0.5) ? 1 : -1; } V3 mv = goal; double ty = _yaw, tp = 0; if (best != null)
            {
                if (best.Id != _tgt) { _tgt = best.Id; _react = 0.30 - 0.18 * _skill; } double d = (best.Mid - eye).Len; V3 at = best.Mid + new V3(best.V.X, best.V.Y, 0) * 0.02; if (_r.Hit(0.02)) _err = new V3(_r.D() - 0.5, _r.D() - 0.5, _r.D() - 0.5) * (1.1 - _skill); V3 q = at + _err * (0.4 + d * 0.05) - eye; ty = Math.Atan2(q.X, q.Y); tp = Math.Atan2(q.Z, q.Flat); double sp = (5 + 9 * _skill) * Game.Dt; _yaw = Mth.Turn(_yaw, ty, sp); _pitch = Mth.Turn(_pitch, tp, sp); _react -= Game.Dt; bool on = Math.Abs(Mth.Wrap(ty - _yaw)) < 0.05 + 0.35 / Math.Max(1, d) && Math.Abs(tp - _pitch) < 0.05 + 0.3 / Math.Max(1, d);
                int want = d < 7 && g.Own[2] && (g.Mag[2] > 0 || g.Res[2] > 0) ? 2 : d > 24 && g.Own[4] && g.Mag[4] + g.Res[4] > 0 ? 4 : g.Own[3] && g.Mag[3] + g.Res[3] > 0 ? 3 : g.Own[1] && g.Mag[1] + g.Res[1] > 0 ? 1 : 0; if (want != g.Cur && g.SwapT <= 0 && !g.Reloading && _r.Hit(0.05)) c.Down |= (B)((int)B.W1 << want); if (on && _react <= 0) { c.Held |= B.Fire; if (!g.G.Auto && _r.Hit(0.15)) c.Down |= B.Fire; } if (d > 9) c.Held |= B.Aim; if (d < 2.2 && _r.Hit(0.05)) c.Down |= B.Melee; if (best.Kind == Foe.Shield && d > 5 && d < 15 && _r.Hit(0.01) || g.Lesson == 5 && g.Phase == "lesson" && _r.Hit(0.01) || best.Kind == Foe.Echo && _r.Hit(0.003)) c.Down |= B.Nade;
                V3 s = new V3(Math.Cos(ty), -Math.Sin(ty), 0) * _side, f2 = new V3(Math.Sin(ty), Math.Cos(ty), 0); mv = g.St.Goal == Goal.Nodes && g.Nodes.Any(n => n.On) ? s * 0.3 + goal * 0.6 : d < 5 ? s - f2 : d > 18 ? goal + s * 0.5 : s + goal * 0.25;
            }
            else { if (go) ty = Math.Atan2(goal.X, goal.Y); _yaw = Mth.Turn(_yaw, ty, 5 * Game.Dt); _pitch = Mth.Turn(_pitch, 0, 3 * Game.Dt); if (g.Mag[g.Cur] < g.MagMax(g.Cur) / 2 && !g.Reloading) c.Down |= B.Reload; }
            // 낭떠러지 · 낮은 벽 · 자기장
            if (mv.Len > 0.1) { V3 m = mv.Norm; if (g.W.At(g.P.X + m.X * 1.3, g.P.Y + m.Y * 1.3) < g.P.Z - 4) mv = goal; double h = g.W.At(g.P.X + mv.Norm.X * 0.95, g.P.Y + mv.Norm.Y * 0.95); if (h > g.P.Z + 0.6 && h < g.P.Z + 1.2 && g.OnGround) c.Down |= B.Jump; else if (h > g.P.Z + 1.2) { mv = goal; _side = -_side; } } if (g.St.Goal == Goal.Zone && g.P.Flat > g.ZoneR - 3) mv = goal;
            if ((_dash -= Game.Dt) <= 0 && (g.Phase == "lesson" && g.Lesson == 4 || g.HurtT < 0.1 || g.Shots.Any(s => (s.P - eye).Len < 4 && _r.Hit(0.02 * _skill)))) { c.Down |= B.Dash; _dash = 1.5; }
            double l = mv.Len; if (l > 0.05) { mv = mv * (1 / Math.Max(1, l)); V3 f = new V3(Math.Sin(_yaw), Math.Cos(_yaw), 0), r = new V3(f.Y, -f.X, 0); c.Mx = mv.Dot(r); c.My = mv.Dot(f); } c.Yaw = _yaw; c.Pitch = _pitch; return c;
        }
    }
}

// 입력: 따로 도는 스레드가 약 1ms 마다 키 · 게임패드를 읽어 짧게 눌러도 놓치지 않는다. 마우스 움직임은 창이 Raw Input 으로 받아 넘긴다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using NowKit;

namespace NowPlay
{
    internal sealed class Act { public string Id, Ko, En; public int K0, K1, Pad; public Act(string id, string ko, string en, int k0, int k1, int pad) { Id = id; Ko = ko; En = en; K0 = k0; K1 = k1; Pad = pad; } public string Name => Tr.S(Ko, En); }
    internal static class Tr { public static bool En => I18n.En; public static string S(string ko, string en) => I18n.En ? en : ko; }

    internal sealed class Input : IDisposable
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk); [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms); [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);
        [DllImport("kernel32.dll")] static extern IntPtr CreateWaitableTimerExW(IntPtr sa, IntPtr name, uint flags, uint access); [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr h, ref long due, int period, IntPtr cb, IntPtr arg, bool resume); [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
        readonly IntPtr _tm = CreateWaitableTimerExW(IntPtr.Zero, IntPtr.Zero, 2, 0x1F0003); void Nap() { long due = -9000; if (_tm == IntPtr.Zero || !SetWaitableTimer(_tm, ref due, 0, IntPtr.Zero, IntPtr.Zero, false)) Thread.Sleep(1); else WaitForSingleObject(_tm, 50); }
        [StructLayout(LayoutKind.Sequential)] struct XPad { public uint Packet; public ushort Buttons; public byte Lt, Rt; public short Lx, Ly, Rx, Ry; } [DllImport("xinput1_4.dll")] static extern int XInputGetState(int i, out XPad s); [StructLayout(LayoutKind.Sequential)] struct XVib { public ushort L, R; } [DllImport("xinput1_4.dll")] static extern int XInputSetState(int i, ref XVib v);

        public readonly Act[] Acts; public readonly int[,] Keys; public readonly int[] Pad; volatile bool _on, _stop; readonly Thread _th; readonly IntPtr _hwnd; public static readonly Stopwatch Clock = Stopwatch.StartNew(); public static long NowUs => Clock.ElapsedTicks * 1000000 / Stopwatch.Frequency;
        volatile int _padBits; public int PadBits => _padBits; public volatile bool PadThere; int _padIx = -1; long _padNext; public volatile int Held; int _down; double _mx, _my, _wheel; readonly object _lk = new object(); public double Lx, Ly, Rx, Ry; public bool PadLast; public long Polls;

        public Input(IntPtr hwnd, Act[] acts) { _hwnd = hwnd; Acts = acts; Keys = new int[acts.Length, 2]; Pad = new int[acts.Length]; Load(); timeBeginPeriod(1); _th = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "input" }; _th.Start(); }
        public void Load() { for (int i = 0; i < Acts.Length; i++) { Keys[i, 0] = (int)Kit.GetNum("key." + Acts[i].Id + "0", Acts[i].K0); Keys[i, 1] = (int)Kit.GetNum("key." + Acts[i].Id + "1", Acts[i].K1); Pad[i] = (int)Kit.GetNum("pad." + Acts[i].Id, Acts[i].Pad); } }
        public void SetKey(int a, int slot, int vk) { for (int i = 0; i < Acts.Length; i++) for (int k = 0; k < 2; k++) if (vk != 0 && Keys[i, k] == vk) { Keys[i, k] = 0; Kit.Set("key." + Acts[i].Id + k, 0); } Keys[a, slot] = vk; Kit.Set("key." + Acts[a].Id + slot, vk); }
        public void SetPad(int a, int bits) { for (int i = 0; i < Acts.Length; i++) if ((Pad[i] & bits) != 0) { Pad[i] &= ~bits; Kit.Set("pad." + Acts[i].Id, Pad[i]); } Pad[a] = bits; Kit.Set("pad." + Acts[a].Id, bits); }
        public void Reset() { foreach (var a in Acts) { Kit.Set("key." + a.Id + "0", null); Kit.Set("key." + a.Id + "1", null); Kit.Set("pad." + a.Id, null); } Load(); }
        /// <summary>게임 입력 읽기 (메뉴에서는 끔)</summary>
        public bool Active { get => _on; set { lock (_lk) { _down = 0; _mx = _my = _wheel = 0; } Held = 0; _on = value; } }
        /// <summary>지난번 부른 뒤로 새로 눌린 것</summary>
        public int TakeDown() { lock (_lk) { int d = _down; _down = 0; return d; } }
        public void AddMouse(double x, double y) { lock (_lk) { _mx += x; _my += y; } if (x != 0 || y != 0) PadLast = false; } public void TakeMouse(out double x, out double y) { lock (_lk) { x = _mx; y = _my; _mx = _my = 0; } } public void AddWheel(double d) { lock (_lk) _wheel += d; } public int TakeWheel() { lock (_lk) { int n = (int)_wheel; _wheel -= n; return n; } }
        public void Rumble(double l, double r) { if (_padIx < 0) return; var v = new XVib { L = (ushort)(Mth.Clamp(l, 0, 1) * 65535), R = (ushort)(Mth.Clamp(r, 0, 1) * 65535) }; try { XInputSetState(_padIx, ref v); } catch { } }

        /// <summary>(시험용) 실제 키 대신 쓸 누른 키 목록</summary>
        public static volatile bool[] Fake; static bool Dn(int vk) { var f = Fake; return f != null ? f[vk & 255] : GetAsyncKeyState(vk) < 0; }
        void Loop()
        {
            int last = 0; while (!_stop)
            {
                long now = NowUs; bool fg = GetForegroundWindow() == _hwnd || Fake != null; Polls++; ReadPad(now);
                if (_on) { int b = 0; if (fg) for (int i = 0; i < Acts.Length; i++) { bool k = Keys[i, 0] != 0 && Dn(Keys[i, 0]) || Keys[i, 1] != 0 && Dn(Keys[i, 1]); if (k) PadLast = false; else if ((_padBits & Pad[i]) != 0) { k = true; PadLast = true; } if (k) b |= 1 << i; } int nw = b & ~last; if (nw != 0) lock (_lk) _down |= nw; last = b; Held = b; Nap(); } else { last = -1; Thread.Sleep(8); }
            }
        }
        static double Dz(short v, double dz = 0.18) { double x = v / 32767.0, a = Math.Abs(x); return a < dz ? 0 : Math.Sign(x) * Math.Min(1, (a - dz) / (0.98 - dz)); }
        void ReadPad(long now)
        {
            XPad s; if (_padIx < 0) { if (now < _padNext) return; _padNext = now + 2000000; try { for (int i = 0; i < 4; i++) if (XInputGetState(i, out s) == 0) { _padIx = i; break; } } catch (DllNotFoundException) { _padNext = long.MaxValue; } PadThere = _padIx >= 0; if (_padIx < 0) { _padBits = 0; return; } }
            if (XInputGetState(_padIx, out s) != 0) { _padIx = -1; PadThere = false; _padBits = 0; Lx = Ly = Rx = Ry = 0; return; } int b = s.Buttons; if (s.Lt > 60) b |= 0x10000; if (s.Rt > 60) b |= 0x20000; if (s.Lx < -22000) b |= 0x40000; if (s.Lx > 22000) b |= 0x80000; if (s.Ly > 22000) b |= 0x100000; if (s.Ly < -22000) b |= 0x200000; _padBits = b; Lx = Dz(s.Lx); Ly = Dz(s.Ly); Rx = Dz(s.Rx); Ry = Dz(s.Ry); if (Lx != 0 || Ly != 0 || Rx != 0 || Ry != 0) PadLast = true;
        }
        public static string KeyName(int vk)
        {
            switch (vk) { case 0: return "—"; case 1: return Tr.S("왼쪽 클릭", "Left click"); case 2: return Tr.S("오른쪽 클릭", "Right click"); case 4: return Tr.S("휠 클릭", "Middle click"); case 5: return Tr.S("마우스 4", "Mouse 4"); case 6: return Tr.S("마우스 5", "Mouse 5"); case 0x20: return Tr.S("스페이스", "Space"); case 0x25: return "←"; case 0x26: return "↑"; case 0x27: return "→"; case 0x28: return "↓"; case 0x0D: return "Enter"; case 0x10: case 0xA0: return "Shift"; case 0xA1: return "R Shift"; case 0x11: case 0xA2: return "Ctrl"; case 0xA3: return "R Ctrl"; case 0xA4: return "Alt"; case 0xA5: return "R Alt"; case 0xBF: return "/"; case 0xBE: return "."; case 0xBC: return ","; case 0xBA: return ";"; case 0xDE: return "'"; case 0xDB: return "["; case 0xDD: return "]"; case 0xDC: return "\\"; case 0xBD: return "-"; case 0xBB: return "="; case 0xC0: return "`"; case 0x09: return "Tab"; case 0x08: return "Backspace"; }
            if (vk >= 0x30 && vk <= 0x5A) return ((char)vk).ToString(); if (vk >= 0x60 && vk <= 0x69) return "Num " + (vk - 0x60); return ((System.Windows.Forms.Keys)vk).ToString();
        }
        static readonly KeyValuePair<int, string>[] PadN = { P(0x100, "LB"), P(0x10000, "LT"), P(0x200, "RB"), P(0x20000, "RT"), P(0x1000, "A"), P(0x2000, "B"), P(0x4000, "X"), P(0x8000, "Y"), P(0x20, "Back"), P(0x40, "LS"), P(0x80, "RS"), P(1, "↑"), P(2, "↓"), P(4, "←"), P(8, "→"), P(0x40000, "L ←"), P(0x80000, "L →"), P(0x100000, "L ↑"), P(0x200000, "L ↓") }; static KeyValuePair<int, string> P(int b, string n) => new KeyValuePair<int, string>(b, n);
        public static string PadName(int bits) { var l = new List<string>(); foreach (var k in PadN) if ((bits & k.Key) != 0) l.Add(k.Value); return l.Count == 0 ? "—" : string.Join(" · ", l); }
        public string Name(int a) { string s = Keys[a, 0] != 0 ? KeyName(Keys[a, 0]) : ""; if (Keys[a, 1] != 0) s += (s == "" ? "" : " / ") + KeyName(Keys[a, 1]); return s == "" ? "—" : s; }
        /// <summary>지금 쓰는 장치에 맞춘 이름 하나</summary>
        public string Hint(int a) => PadLast && Pad[a] != 0 ? PadName(Pad[a]) : Keys[a, 0] != 0 ? KeyName(Keys[a, 0]) : KeyName(Keys[a, 1]);
        public void Dispose() { Rumble(0, 0); _stop = true; _th.Join(200); timeEndPeriod(1); }
    }
}

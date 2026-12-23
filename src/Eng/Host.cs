// 게임 창의 공통 부분: 창 · 그래픽 · 소리 · 입력 · 설정 · 업데이트 · 화면 저장. 게임은 이것을 물려받아 Step / Draw 를 채운다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using NowKit;

namespace NowPlay
{
    internal sealed class Skin { public bool Dark; public uint Back, Panel, Panel2, Line, Text, Sub, Accent, OnAccent, Good, Bad; }

    internal abstract class Host : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int s); [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); [DllImport("avrt.dll", CharSet = CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristicsW(string n, ref int i); [DllImport("user32.dll")] static extern short GetKeyState(int vk);
        [StructLayout(LayoutKind.Sequential)] struct RawDev { public ushort Page, Usage; public uint Flags; public IntPtr Wnd; } [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(RawDev[] d, uint n, uint size); [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr h, uint cmd, byte[] data, ref uint size, uint hdr);
        protected Dx D; protected Gfx X; public Draw2D G; public Audio Snds; public Input In; protected Menu Ui; protected readonly bool Off; readonly int _offW, _offH; public static string DevTheme; public static bool Mute;
        public bool CalmFlash, CalmShake, VSync, ShowFps, Full; public Skin K; bool _wasFg = true, _capture, _curHidden, _updating; protected new bool Closing; string _fpsText = ""; double _cpuMs, _fpsT, _padRepeat; int _fpsN, _padPrev; Rectangle _normal; FormWindowState _normalSt; protected Point LastMouse; protected readonly List<double> Frames = new List<double>();
        protected abstract string App { get; } protected abstract Act[] Actions { get; } protected abstract Skin Dark { get; } protected abstract Skin Light { get; }
        protected abstract Menu MakeMenu(); protected abstract Dictionary<string, float[][]> Effects(); protected abstract short[] Music(int i); protected abstract int Songs { get; }
        /// <summary>처음 준비</summary>
        protected abstract void Init(); protected virtual void Applied() { }
        /// <summary>시간 dt 만큼 진행하고 그리기</summary>
        protected abstract void Frame(double dt); public abstract void Pause(); public abstract void Resume(); protected virtual void Leaving() { }
        /// <summary>게임 중(Page == "play")에 누른 키. 처리했으면 true</summary>
        protected virtual bool PlayKey(Keys k) => false;

        protected Host(bool off, int w, int h)
        {
            Off = off; _offW = w; _offH = h; Text = App; BackColor = Color.Black; ImeMode = ImeMode.Disable; KeyPreview = true; StartPosition = FormStartPosition.CenterScreen; try { Icon = Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { }
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true); var wa = Screen.FromPoint(Cursor.Position).WorkingArea; float d = DeviceDpi / 96f; ClientSize = new Size(Math.Min((int)(1360 * d), wa.Width - 40), Math.Min((int)(850 * d), wa.Height - 60)); MinimumSize = new Size(Math.Min((int)(860 * d), wa.Width - 40), Math.Min((int)(560 * d), wa.Height - 60)); Apply();
        }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.Style &= ~0x02000000; return c; } }
        protected void InitGfx() { D = Off ? new Dx(IntPtr.Zero, _offW, _offH) : new Dx(Handle, ClientSize.Width, ClientSize.Height); X = new Gfx(D); G = new Draw2D(D, X.UiVs, X.UiPs); if (Ui == null) Ui = MakeMenu(); else Ui.G = G; Apply(); }
        public void SaveShaders(string f) { InitGfx(); X.SaveCode(f); }
        protected void InitAll(bool audio)
        {
            InitGfx(); Snds = new Audio(audio && !Mute, Effects, Music, Songs); In = new Input(Off ? IntPtr.Zero : Handle, Actions); if (!Off) RegisterRawInputDevices(new[] { new RawDev { Page = 1, Usage = 2, Wnd = Handle } }, 1, (uint)Marshal.SizeOf(typeof(RawDev))); Init(); Apply(); if (!Kit.GetBool("setup.done", false)) Ui.Set("wizard");
            Updater.StateChanged += () => { if (IsHandleCreated && !Closing) BeginInvoke((Action)(() => { if (Updater.Pending != null) Toast(Tr.S("새 버전 v" + Updater.Pending.VerText + " 설치 준비 완료", "Update v" + Updater.Pending.VerText + " is ready")); })); };
        }
        public void Apply()
        {
            CalmFlash = Kit.GetBool("calm.flash", false); CalmShake = Kit.GetBool("calm.shake", false); VSync = Kit.GetBool("vsync", true); ShowFps = Kit.GetBool("fps", false); string th = DevTheme ?? Kit.Get("theme", "auto"); bool dark = th == "dark" || th != "light" && Kit.SystemDark; K = dark ? Dark : Light;
            if (X != null) { X.Calm = CalmFlash; X.Bright = (float)(Kit.GetNum("bright", 100) / 100); } if (Snds != null) { Snds.Sfx = (float)Kit.GetNum("vol.sfx", 0.8); Snds.Mus = (float)Kit.GetNum("vol.music", 0.5); } if (IsHandleCreated) { int v = dark ? 1 : 0; DwmSetWindowAttribute(Handle, 20, ref v, 4); } Applied();
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int v = K.Dark ? 1 : 0; DwmSetWindowAttribute(Handle, 20, ref v, 4); }
        public void SetTheme(string t) { Kit.Set("theme", t); Apply(); Kit.ApplyTheme(); } public void SetLang(string l) { Kit.Set("lang", l); I18n.Init(l); Apply(); }
        public void SetFull(bool f)
        {
            Kit.Set("full", f); if (f == Full || Off) return; Full = f; if (f) { _normalSt = WindowState; _normal = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; WindowState = FormWindowState.Normal; FormBorderStyle = FormBorderStyle.None; Bounds = Screen.FromControl(this).Bounds; } else { FormBorderStyle = FormBorderStyle.Sizable; Bounds = _normal.Width > 100 ? _normal : new Rectangle(100, 100, 1320, 860); WindowState = _normalSt; } if (_capture) Clip();
        }
        public string PlayerName { get { string n = Kit.Get("player", ""); return n == "" ? Tr.S("나", "Me") : n; } }
        public void Toast(string s) { Ui.Toast = s; Ui.ToastT = 2.6; } public void Snd(string n) => Snds?.Play(n, 0.8f);
        /// <summary>Theme = 창 색 준비 · Warm = 코드를 미리 번역해 게임 중 끊김을 막음</summary>
        public static System.Threading.Tasks.Task Theme, Warm;
        public void Dialog(Action a) { try { Theme?.Wait(); } catch { } bool act = In.Active; In.Active = false; Capture = false; ShowCur(true); NowKit.UI.T.DpiScale = NowKit.UI.T.FormScale(this); try { a(); } finally { ResetClock(); if (act && Ui.Page == "play") In.Active = true; } }
        public void AskName() => Dialog(() => { string n = Dialogs.Input(this, Tr.S("플레이어 이름 (16자까지)", "Player name (up to 16 characters)"), PlayerName, App); if (n == null) return; n = n.Trim(); if (n.Length > 16) n = n.Substring(0, 16); if (n == "") return; Kit.Set("player", n); Renamed(n); }); protected virtual void Renamed(string n) { }
        public void AskClear(Action clear) => Dialog(() => { if (Dialogs.Confirm(this, Tr.S("모든 기록과 통계를 삭제할까요? 되돌릴 수 없습니다.", "Erase all records and statistics? This cannot be undone."), Tr.S("삭제", "Erase"), Tr.S("취소", "Cancel"), true)) { clear(); Toast(Tr.S("삭제했습니다", "Erased")); } });
        protected ReleaseInfo DemoRel; public void CheckNow() => Dialog(() => { using (var k = new KitForm()) using (var u = new UpdateForm(k, DemoRel)) u.ShowDialog(this); if (Closing) _updating = true; });

        // ── 커서 · 마우스 ──
        void ShowCur(bool on) { if (on == !_curHidden) return; _curHidden = !on; if (on) Cursor.Show(); else Cursor.Hide(); } void Clip() { Cursor.Clip = RectangleToScreen(ClientRectangle); }
        /// <summary>커서를 숨기고 창 안에 가둠 (시점을 마우스로 돌릴 때)</summary>
        public new bool Capture { get => _capture; set { if (Off || value == _capture) return; if (value && Input.Fake == null && GetForegroundWindow() != Handle) return; _capture = value; ShowCur(!value); if (Input.Fake != null) return; if (value) Clip(); else Cursor.Clip = Rectangle.Empty; } }
        readonly byte[] _raw = new byte[64];
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0xFF && _capture && In != null) { uint n = 64, hdr = (uint)(8 + IntPtr.Size * 2); if (GetRawInputData(m.LParam, 0x10000003, _raw, ref n, hdr) != uint.MaxValue && BitConverter.ToInt32(_raw, 0) == 0) { int o = (int)hdr; if ((BitConverter.ToUInt16(_raw, o) & 1) == 0) In.AddMouse(BitConverter.ToInt32(_raw, o + 12), BitConverter.ToInt32(_raw, o + 16)); } }
            if (m.Msg == 0x231 || m.Msg == 0x232) ResetClock(); base.WndProc(ref m);
        }
        protected override void OnMouseWheel(MouseEventArgs e) { if (Ui == null) return; if (Ui.Page == "play") In.AddWheel(e.Delta / 120.0); else Ui.Wheel(e.Delta / 120.0); }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if ((k & Keys.Alt) != 0 && (k & Keys.KeyCode) == Keys.F4) { Close(); return true; } return OnKey(k, (m.LParam.ToInt64() & 0x40000000) != 0); } static bool Down(int vk) => GetKeyState(vk) < 0;
        bool OnKey(Keys kd, bool repeat)
        {
            Keys k = kd & Keys.KeyCode; if (Ui == null) return true; if (k == Keys.F11 || k == Keys.Enter && (kd & Keys.Alt) != 0) { if (!repeat) SetFull(!Full); return true; }
            if (Ui.Bind >= 0) { if (repeat) return true; if (k == Keys.Escape) Ui.Bind = -1; else if (Ui.BindSlot < 2) { int vk = (int)k; if (k == Keys.Delete) vk = 0; else if (k == Keys.ShiftKey) vk = Down(0xA1) ? 0xA1 : 0xA0; else if (k == Keys.ControlKey) vk = Down(0xA3) ? 0xA3 : 0xA2; else if (k == Keys.Menu) vk = Down(0xA5) ? 0xA5 : 0xA4; In.SetKey(Ui.Bind, Ui.BindSlot, vk); Ui.Bind = -1; Snd("ok"); } return true; }
            if (Ui.Page == "play") { if (repeat) return true; if (k == Keys.Escape) Pause(); else PlayKey(k); return true; }
            switch (k) { case Keys.Up: Ui.Nav(0, -1); break; case Keys.Down: case Keys.Tab: Ui.Nav(0, 1); break; case Keys.Left: Ui.Nav(-1, 0); break; case Keys.Right: Ui.Nav(1, 0); break; case Keys.Enter: case Keys.Space: if (!repeat) Ui.Ok(); break; case Keys.Escape: case Keys.Back: if (!repeat) Ui.Esc(); break; default: if (!repeat && k >= Keys.D1 && k <= Keys.D9) Ui.Digit(k - Keys.D0); break; } return true;
        }
        void PadMenu(double dt)
        {
            int b = In.PadBits, d = b & ~_padPrev; _padPrev = b; if (Ui.Bind >= 0 && Ui.BindSlot == 2) { int bit = d & 0x3F3FF & ~0x10; if (bit != 0) { In.SetPad(Ui.Bind, bit); Ui.Bind = -1; Snd("ok"); } return; }
            if ((d & 0x10) != 0) { if (Ui.Page == "play") Pause(); else if (Ui.Page == "pause") Resume(); else Ui.Ok(); return; } if (Ui.Page == "play") return; int dir = b & (0xF | 0x3C0000); if (dir == 0) _padRepeat = 0; bool go = (d & dir) != 0; if (go) _padRepeat = 0.4; else if (dir != 0 && (_padRepeat -= dt) <= 0) { go = true; _padRepeat = 0.12; }
            if (go) { if ((dir & (1 | 0x100000)) != 0) Ui.Nav(0, -1); else if ((dir & (2 | 0x200000)) != 0) Ui.Nav(0, 1); else if ((dir & (4 | 0x40000)) != 0) Ui.Nav(-1, 0); else Ui.Nav(1, 0); } if ((d & 0x1000) != 0) Ui.Ok(); if ((d & 0x2000) != 0) Ui.Esc();
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (e.Location != LastMouse) { LastMouse = e.Location; if (Ui != null && Ui.Page != "play") Ui.Mouse(e.X, e.Y, false); } }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Ui == null) return; if (Ui.Bind >= 0 && Ui.BindSlot < 2) { int vk = e.Button == MouseButtons.Left ? 1 : e.Button == MouseButtons.Right ? 2 : e.Button == MouseButtons.Middle ? 4 : e.Button == MouseButtons.XButton1 ? 5 : 6; In.SetKey(Ui.Bind, Ui.BindSlot, vk); Ui.Bind = -1; Snd("ok"); return; }
            if (e.Button == MouseButtons.Left && Ui.Page != "play") Ui.Click(e.X, e.Y);
        }
        protected override void OnPaint(PaintEventArgs e) { } protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnFormClosing(FormClosingEventArgs e) { Leaving(); Closing = true; base.OnFormClosing(e); }

        // ── 실행 ──
        protected long Last; protected void ResetClock() { Last = Input.NowUs; }
        protected void DrawFps() { if (ShowFps) { G.Box(8, 8, 330, 26, 0x000000, 0.65f, 6); G.Text(_fpsText, 16, 11, 14, 0xFFFFFF); } }
        void Tick(double dt)
        {
            if (!Off) { bool fg = GetForegroundWindow() == Handle || Input.Fake != null; if (fg != _wasFg) { _wasFg = fg; if (!fg) { if (Ui.Page == "play") Pause(); Capture = false; } } Snds.Muted = !fg && Kit.GetBool("mute.bg", true); PadMenu(dt); if (Ui.Page == "play" != _capture && WantCapture) Capture = Ui.Page == "play"; else if (_capture && Ui.Page != "play") Capture = false; }
            if (Ui.ToastT > 0) Ui.ToastT -= dt; X.Time += dt; Frame(dt);
        }
        protected virtual bool WantCapture => true;
        public void Run()
        {
            CreateHandle(); InitAll(true); if (Kit.GetBool("full", false) && Input.Fake == null) SetFull(true); Icon = Icon; ResetClock(); Tick(0.001); D.Present(false); Show(); if (Input.Fake == null) Activate();
            NowBoot.Load = () => Kit.GetBool("boot.anim", true); NowBoot.Save = v => Kit.Set("boot.anim", v); if (Input.Fake == null || Environment.GetEnvironmentVariable("NOWBOOT_TEST") != null) NowBoot.Play(this, null, true, K.Dark ? Color.FromArgb(0x11, 0x12, 0x16) : Color.FromArgb(0xF4, 0xF5, 0xF9));
            try { int ti = 0; AvSetMmThreadCharacteristicsW("Games", ref ti); System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.AboveNormal; } catch { }
            var up = Stopwatch.StartNew(); bool chk = false; GC.Collect(); ResetClock();
            while (!Closing)
            {
                D.WaitFrame(); Application.DoEvents(); if (Closing || IsDisposed) break; if (WindowState == FormWindowState.Minimized) { if (Ui.Page == "play") Pause(); long z = Input.NowUs; bool busy = Idle(Math.Min(0.1, (z - Last) / 1e6)); Last = z; System.Threading.Thread.Sleep(busy ? 8 : 60); continue; }
                if (ClientSize.Width != D.W || ClientSize.Height != D.H) { D.Resize(ClientSize.Width, ClientSize.Height); if (_capture && Input.Fake == null) Clip(); } if (D.Lost) { Kit.Log("그래픽 장치를 다시 만듭니다"); try { LostGfx(); X.Dispose(); D.Dispose(); } catch { } InitGfx(); }
                Script?.Invoke(up.Elapsed.TotalSeconds); if (Closing) break; long now = Input.NowUs; double raw = (now - Last) / 1000.0, dt = Math.Min(0.1, raw / 1000); Last = now; Tick(dt); double cpu = (Input.NowUs - now) / 1000.0; bool ok = D.Present(VSync); if (!ok && !D.Lost) System.Threading.Thread.Sleep(Input.Fake != null ? 5 : 10); if (Input.Fake != null) Frames.Add(cpu);
                _cpuMs += cpu; _fpsN++; _fpsT += raw; if (_fpsT > 500) { _fpsText = (_fpsT / _fpsN).ToString("0.00") + " ms  ·  " + (1000 * _fpsN / _fpsT).ToString("0") + " fps  ·  CPU " + (_cpuMs / _fpsN).ToString("0.00") + " ms" + (D.Warp ? " · WARP" : ""); _fpsT = _cpuMs = 0; _fpsN = 0; }
                if (!chk && up.Elapsed.TotalSeconds > 5 && Input.Fake == null) { chk = true; var _ = Updater.CheckAsync(false); }
            }
            Closing = true; Capture = false; ShowCur(true); In.Dispose(); Snds.Dispose(); if (!IsDisposed) Close(); X.Dispose(); D.Dispose(); if (!_updating && Updater.Pending != null && Updater.AutoInstall && Input.Fake == null) Updater.ApplyPending(false);
        }
        /// <summary>그래픽 장치를 잃었을 때 게임이 가진 Batch 를 놓아 줌</summary>
        protected virtual void LostGfx() { }
        /// <summary>창을 최소화한 동안에도 할 일이 있으면 하고 true</summary>
        protected virtual bool Idle(double dt) => false;

        // ── 시험용: 창 메시지로 자동 조작 (보이지 않는 데스크톱에서) · 창 없이 그려 저장 · 프레임 재기 ──
        protected Action<double> Script; [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, int m, IntPtr w, IntPtr l);
        protected void Press(Keys k) { PostMessageW(Handle, 0x100, (IntPtr)(int)k, (IntPtr)1); PostMessageW(Handle, 0x101, (IntPtr)(int)k, (IntPtr)unchecked((int)0xC0000001)); } protected void ClickAt(float x, float y) { var l = (IntPtr)((int)y << 16 | (int)x & 0xFFFF); PostMessageW(Handle, 0x200, IntPtr.Zero, l); PostMessageW(Handle, 0x201, (IntPtr)1, l); PostMessageW(Handle, 0x202, IntPtr.Zero, l); }
        protected abstract IEnumerable<double> Drive(string dir, Action<string, bool> ok, Action<string> pic);
        public void RunDrive(string dir)
        {
            Directory.CreateDirectory(dir); Input.Fake = new bool[256]; var log = new List<string>(); int n = 0; var it = Drive(dir, (s, b) => log.Add((b ? "ok   " : "FAIL ") + s), s => Save(Path.Combine(dir, (++n).ToString("00") + "-" + s + ".png"))).GetEnumerator(); double next = 0.6; Script = t => { if (t < next) return; bool more; try { more = it.MoveNext(); } catch (Exception e) { log.Add("FAIL 예외 " + e); more = false; } if (!more) { Script = null; Closing = true; } else next = t + it.Current; };
            Run(); var f = Frames.Skip(30).OrderBy(x => x).ToArray(); if (f.Length > 0) log.Add("CPU 프레임 " + f.Length + "번: 평균 " + f.Average().ToString("0.00") + " p99 " + f[(int)(f.Length * .99)].ToString("0.00") + " 최대 " + f[f.Length - 1].ToString("0.00") + " ms"); File.WriteAllLines(Path.Combine(dir, "log.txt"), log);
        }
        /// <summary>창을 띄우지 않고 창 그림을 저장</summary>
        protected bool Peek(string file, Action open) { bool seen = false; using (var tm = new Timer { Interval = 900 }) { tm.Tick += (q, z) => { var f = Application.OpenForms.Cast<Form>().LastOrDefault(w => w != this && w.Visible); if (f == null) return; seen = true; using (var bm = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(bm, new Rectangle(0, 0, f.Width, f.Height)); bm.Save(file); } f.Close(); }; tm.Start(); open(); } return seen; }
        public void Bench(double sec, string file) { InitAll(false); Warm.Wait(); BenchStart(); var cpu = new List<double>(); var all = new List<double>(); var sw = new Stopwatch(); string spk = ""; int gc = GC.CollectionCount(2); for (int i = 0; i < sec * 60; i++) { sw.Restart(); Tick(1 / 60.0); double c = sw.Elapsed.TotalMilliseconds; D.Sync(); if (c > 8 && i > 60) spk += " #" + i + ":" + c.ToString("0") + BenchNote(); if (i > 60) { cpu.Add(c); all.Add(sw.Elapsed.TotalMilliseconds); } } Func<List<double>, string> f = l => { l.Sort(); return "avg " + l.Average().ToString("0.00") + " p99 " + l[(int)(l.Count * .99)].ToString("0.00") + " max " + l[l.Count - 1].ToString("0.00"); }; File.WriteAllText(file, D.W + "x" + D.H + " CPU ms " + f(cpu) + " | CPU+GPU ms " + f(all) + " | gc2 " + (GC.CollectionCount(2) - gc) + " mem " + Process.GetCurrentProcess().WorkingSet64 / 1048576 + "MB warp " + D.Warp + " spikes" + spk); Quit(); } protected abstract void BenchStart(); protected virtual string BenchNote() => "";
        protected void Quit() { Closing = true; In.Dispose(); Snds.Dispose(); }
        public abstract void Shots(string dir, string[] only);
        protected void Save(string f) { var px = D.Read(); using (var b = new Bitmap(D.W, D.H, System.Drawing.Imaging.PixelFormat.Format32bppRgb)) { var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.WriteOnly, b.PixelFormat); for (int y = 0; y < b.Height; y++) Marshal.Copy(px, y * b.Width * 4, d.Scan0 + y * d.Stride, b.Width * 4); b.UnlockBits(d); b.Save(f, System.Drawing.Imaging.ImageFormat.Png); } }

        /// <summary>공통 시작 부분. make = (창 없이?, 너비, 높이) → 게임 창</summary>
        public static int Main2(string[] a, AppMeta meta, Func<bool, int, int, Host> make)
        {
            Kit.Meta = meta; if (Updater.HandleApplyUpdate(a)) return 0; string cmd = a.Length >= 2 ? a[0] : ""; bool dev = cmd == "--shot" || cmd == "--bench" || cmd == "--wav" || cmd == "--shaders" || cmd == "--drive"; if (!dev && !Kit.SingleInstance()) return 0;
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.ThreadException += (s, e) => { Kit.Log("오류: " + e.Exception); }; AppDomain.CurrentDomain.UnhandledException += (s, e) => Kit.Log("치명적 오류: " + e.ExceptionObject);
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency; Func<string, string> opt = k => { int i = Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }; Mute = Array.IndexOf(a, "--mute") >= 0 || cmd == "--drive"; I18n.Init(opt("--lang") ?? Kit.Get("lang", "auto")); Theme = System.Threading.Tasks.Task.Run(() => Kit.ApplyTheme()); DevTheme = opt("--theme"); var sz = (opt("--size") ?? "1600x1000").Split('x').Select(int.Parse).ToArray();
            Warm = System.Threading.Tasks.Task.Run(() => { foreach (var t in typeof(Host).Assembly.GetTypes()) if (t.Namespace == "NowPlay" && !t.ContainsGenericParameters) foreach (var m in t.GetMethods((System.Reflection.BindingFlags)62)) if (!m.IsAbstract && !m.ContainsGenericParameters && m.DeclaringType == t) try { System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch { } });
            try
            {
                if (cmd == "--shaders") { make(true, 64, 64).SaveShaders(a[1]); return 0; }
                if (cmd == "--shot") { make(true, sz[0], sz[1]).Shots(a[1], opt("--only")?.Split(',')); return 0; }
                if (cmd == "--bench") { make(true, sz[0], sz[1]).Bench(double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture), a[2]); return 0; }
                if (cmd == "--drive") { make(false, 0, 0).RunDrive(a[1]); return 0; }
                if (cmd == "--wav") { make(true, 64, 64).Wav(a[1]); return 0; }
                make(false, 0, 0).Run(); return 0;
            }
            catch (Exception e) { Kit.Log("실행 실패: " + e); if (dev) { File.WriteAllText(Path.Combine(Path.GetTempPath(), meta.Name.ToLowerInvariant() + "-dev-error.txt"), e.ToString()); return 1; } Dialogs.Error(null, Tr.S("그래픽을 시작하지 못했습니다.\n\n", "Could not start graphics.\n\n") + e.Message, meta.Name); return 1; }
        }
        /// <summary>(개발용) 만든 소리를 WAV 로</summary>
        void Wav(string dir)
        {
            Directory.CreateDirectory(dir); Action<string, short[], int> w = (n, d, ch) => { using (var b = new BinaryWriter(File.Create(Path.Combine(dir, n + ".wav")))) { int c = d.Length * 2; b.Write(0x46464952); b.Write(36 + c); b.Write(0x45564157); b.Write(0x20746D66); b.Write(16); b.Write((short)1); b.Write((short)ch); b.Write(Syn.SR); b.Write(Syn.SR * 2 * ch); b.Write((short)(2 * ch)); b.Write((short)16); b.Write(0x61746164); b.Write(c); foreach (short s in d) b.Write(s); } };
            foreach (var k in Effects()) for (int i = 0; i < k.Value.Length; i++) w("fx-" + k.Key + i, k.Value[i].Select(f => (short)(f * 32000)).ToArray(), 1); for (int i = 0; i < Songs; i++) w("music" + i, Music(i), 2);
        }
    }
}

// 메뉴 공통 부분: 단추 · 고르기 · 켜고 끄기 · 탭 · 설정 · 키 바꾸기 · 처음 설정. 키보드 · 마우스 · 게임패드로 모두 조작.
using System;
using System.Collections.Generic;
using System.Linq;
using NowKit;

namespace NowPlay
{
    internal abstract class Menu
    {
        protected sealed class Item { public string Id; public float X, Y, W, H; public Action Ok, Left, Right; }
        protected readonly Host H0; public Draw2D G; protected readonly List<Item> It = new List<Item>(), Prev = new List<Item>(); public string Page = "main"; protected string Sel; public int Bind = -1, BindSlot; protected float S, X, Y, W, HH; protected Skin K; readonly Stack<KeyValuePair<string, string>> _back = new Stack<KeyValuePair<string, string>>(); public int Wizard; string _setTab = "screen"; public string Toast; public double ToastT; public double PageT;
        protected Menu(Host h, Draw2D g) { H0 = h; G = g; } protected static string T(string ko, string en) => Tr.S(ko, en);

        public void Go(string p) { _back.Push(new KeyValuePair<string, string>(Page, Sel)); Page = p; Sel = null; H0.Snd("ok"); } public void Set(string p) { _back.Clear(); Page = p; Sel = null; Bind = -1; PageT = 0; }
        /// <summary>앞 화면들을 돌아갈 곳으로 쌓고 마지막 화면을 엶</summary>
        public void Stack(params string[] p) { Set(p[p.Length - 1]); for (int i = 0; i < p.Length - 1; i++) _back.Push(new KeyValuePair<string, string>(p[i], null)); }
        /// <summary>화면이 뒤로 가기를 직접 처리하면 true</summary>
        protected virtual bool OnEsc() => false; public void Esc() { if (Bind >= 0) { Bind = -1; return; } if (OnEsc()) return; if (Page == "play") { H0.Pause(); return; } if (Page == "pause") { H0.Resume(); return; } if (Page == "wizard") { if (Wizard > 0) { Wizard--; Sel = null; } return; } if (_back.Count > 0) { var b = _back.Pop(); Page = b.Key; Sel = b.Value; H0.Snd("back"); } }
        /// <summary>좌우로 나란한 카드가 있는 화면은 true (좌우 키로 옮김)</summary>
        protected virtual bool Row => false; /// <summary>칸이 가로세로로 놓인 화면은 true (방향 쪽에서 가장 가까운 칸으로)</summary>
        protected virtual bool Grid => false;
        public void Nav(int dx, int dy)
        {
            if (Prev.Count == 0) return; int i = Prev.FindIndex(x => x.Id == Sel); if (Grid && i >= 0) { var c = Prev[i]; if (dx != 0 && c.Left != null) { if (dx < 0) c.Left(); else c.Right(); return; } float cx = c.X + c.W / 2, cy = c.Y + c.H / 2; Item b = null; float bd = 1e9f; foreach (var o in Prev) { if (o == c) continue; float ox = Math.Max(o.X, Math.Min(cx, o.X + o.W)) - cx, oy = Math.Max(o.Y, Math.Min(cy, o.Y + o.H)) - cy, gx = dx > 0 ? o.X - (c.X + c.W) : c.X - (o.X + o.W), gy = dy > 0 ? o.Y - (c.Y + c.H) : c.Y - (o.Y + o.H); if (dx != 0 && gx < -2 || dy != 0 && gy < -2) continue; float d = dx != 0 ? gx + Math.Abs(oy) * 3 : gy + Math.Abs(ox) * 3; if (d < bd) { bd = d; b = o; } } if (b != null) { Sel = b.Id; H0.Snd("move"); } return; } if (Row && dx != 0) { dy = dx; dx = 0; }
            if (dy != 0) { i = i < 0 ? 0 : (i + dy + Prev.Count) % Prev.Count; Sel = Prev[i].Id; H0.Snd("move"); return; } if (i >= 0) { var it = Prev[i]; if (dx < 0) { if (it.Left != null) { it.Left(); H0.Snd("move"); } } else if (it.Right != null) { it.Right(); H0.Snd("move"); } }
        }
        public void Wheel(double d) { }
        /// <summary>카드 화면에서 숫자 키로 고르기</summary>
        public void Digit(int n) { if (Row) Hit("a" + (n - 1)); }
        public void Ok() { var it = Prev.Find(x => x.Id == Sel) ?? Prev.FirstOrDefault(); if (it != null) { Sel = it.Id; (it.Ok ?? it.Right)?.Invoke(); } }
        public void Mouse(float x, float y, bool click) { foreach (var it in Prev) if (x >= it.X && y >= it.Y && x < it.X + it.W && y < it.Y + it.H) { if (Sel != it.Id) Sel = it.Id; if (click) { if (it.Left != null && x > it.X + it.W * 0.5f) { if (x < it.X + it.W * 0.72f) it.Left(); else it.Right(); H0.Snd("move"); } else (it.Ok ?? it.Right)?.Invoke(); } return; } }
        public void Click(float x, float y) { var t = Prev.Find(i => i.Id == "tabs"); if (t != null && y >= t.Y && y < t.Y + t.H && x >= t.X && x < t.X + t.W) { int k = (int)((x - _tabX) / _tabW); if (k >= 0 && k < _tabIds.Length) { _tabSet(_tabIds[k]); H0.Snd("move"); } return; } Mouse(x, y, true); }
        /// <summary>(시험용) 단추를 눌러 봄</summary>
        public bool Hit(string id) { var it = Prev.Find(x => x.Id == id); if (it == null) return false; Sel = id; (it.Ok ?? it.Right)?.Invoke(); return true; } public string[] Ids => Prev.Select(x => x.Id).ToArray(); public bool Overflow => Y > HH + 2;

        protected Item Add(string id, float h, Action ok, Action l = null, Action r = null) { var i = new Item { Id = id, X = X, Y = Y, W = W, H = h, Ok = ok, Left = l, Right = r }; It.Add(i); if (Sel == null) Sel = id; return i; }
        protected void Button(string id, string t, Action ok, string sub = null, bool big = false)
        {
            float h = (sub != null ? 70 : big ? 60 : 50) * S; bool on = Sel == id; Add(id, h, ok); G.Box(X, Y, W, h, on ? K.Accent : K.Panel, on ? 1 : 0.94f, 10 * S); uint c = on ? K.OnAccent : K.Text; if (sub == null) G.Fit(t, X + 20 * S, Y + h / 2 - (big ? 17 : 15) * S, W - 40 * S, (big ? 24 : 21) * S, c, true); else { G.Fit(t, X + 20 * S, Y + 9 * S, W - 40 * S, 22 * S, c, true); G.Fit(sub, X + 20 * S, Y + 39 * S, W - 40 * S, 15 * S, on ? K.OnAccent : K.Sub); } Y += h + 8 * S;
        }
        protected void Choice(string id, string t, string val, Action l, Action r, string sub = null)
        {
            float h = (sub != null ? 62 : 46) * S; bool on = Sel == id; Add(id, h, r, l, r); G.Box(X, Y, W, h, K.Panel, 0.94f, 10 * S); if (on) G.Box(X, Y, W, h, K.Accent, 1, 10 * S, 2.2f * S); float ty = sub != null ? Y + 8 * S : Y + h / 2 - 13 * S; G.Fit(t, X + 18 * S, ty, W * 0.48f, 18 * S, K.Text, true); if (sub != null) G.Fit(sub, X + 18 * S, Y + 35 * S, W * 0.95f - 20 * S, 13.5f * S, K.Sub);
            float vx = X + W * 0.75f, my = sub != null ? Y + 20 * S : Y + h / 2; G.Text("‹", X + W * 0.54f, my - 19 * S, 25 * S, on ? K.Accent : K.Sub, true, 0.5f); G.Text("›", X + W * 0.96f, my - 19 * S, 25 * S, on ? K.Accent : K.Sub, true, 0.5f); G.Fit(val, vx, my - 12 * S, W * 0.36f, 17 * S, K.Text, false, 0.5f); Y += h + 6 * S;
        }
        protected void Toggle(string id, string t, bool v, Action<bool> set, string sub = null)
        {
            float h = (sub != null ? 62 : 46) * S; bool on = Sel == id; Action f = () => { set(!v); H0.Snd("move"); }; Add(id, h, f); G.Box(X, Y, W, h, K.Panel, 0.94f, 10 * S); if (on) G.Box(X, Y, W, h, K.Accent, 1, 10 * S, 2.2f * S); G.Fit(t, X + 18 * S, sub != null ? Y + 8 * S : Y + h / 2 - 13 * S, W - 120 * S, 18 * S, K.Text, true); if (sub != null) G.Fit(sub, X + 18 * S, Y + 35 * S, W - 116 * S, 13.5f * S, K.Sub);
            float bw = 50 * S, bh = 27 * S, bx = X + W - bw - 18 * S, by = Y + h / 2 - bh / 2; G.Box(bx, by, bw, bh, v ? K.Accent : K.Line, 1, bh / 2); G.Dot(v ? bx + bw - bh / 2 : bx + bh / 2, by + bh / 2, bh / 2 - 3.5f * S, v ? K.OnAccent : K.Dark ? 0xDDDDDDu : 0xFFFFFFu); Y += h + 6 * S;
        }
        protected void Head(string t, string sub = null) { G.Fit(t, X, Y, W, 31 * S, K.Text, true); Y += 46 * S; if (sub != null) Y += G.Wrap(sub, X, Y, W, 16 * S, K.Sub) + 8 * S; }
        protected void Tabs(string[] ids, string[] names, string cur, Action<string> set) { float w = W / ids.Length; int ci = Array.IndexOf(ids, cur); var it = Add("tabs", 42 * S, () => set(ids[(ci + 1) % ids.Length])); it.Right = () => set(ids[(ci + 1) % ids.Length]); it.Left = () => set(ids[(ci + ids.Length - 1) % ids.Length]); G.Box(X, Y, W, 42 * S, K.Panel2, 1, 10 * S); if (Sel == "tabs") G.Box(X, Y, W, 42 * S, K.Accent, 1, 10 * S, 2 * S); for (int i = 0; i < ids.Length; i++) { if (i == ci) G.Box(X + i * w + 4 * S, Y + 4 * S, w - 8 * S, 34 * S, K.Accent, 1, 7 * S); G.Fit(names[i], X + i * w + w / 2, Y + 9 * S, w - 12 * S, 16 * S, i == ci ? K.OnAccent : K.Text, i == ci, 0.5f); } _tabX = X; _tabW = w; _tabIds = ids; _tabSet = set; Y += 52 * S; }
        float _tabX, _tabW; string[] _tabIds; Action<string> _tabSet;
        protected void Para(string s, float px = 16, uint? c = null) { Y += G.Wrap(s, X, Y, W, px * S, c ?? K.Sub) + 8 * S; }
        protected void Rule(string t, string d) { G.Dot(X + 6 * S, Y + 11 * S, 4 * S, K.Accent); G.Text(t, X + 20 * S, Y, 16.5f * S, K.Text, true); Y += 23 * S; Y += G.Wrap(d, X + 20 * S, Y, W - 20 * S, 14.5f * S, K.Sub, false, 0, 1.4f) + 6 * S; }

        /// <summary>칸 (x,y,w,h) 안에 지금 화면을 그림</summary>
        public void Draw(Skin k, float x, float y, float w, float h, float s) { K = k; S = s; X = x; Y = y; W = w; HH = y + h; It.Clear(); DrawPage(); if (Toast != null && ToastT > 0) { float tw = G.Width(Toast, 17 * s, true) + 36 * s, tx = G.W / 2f - tw / 2, ty = G.H - 60 * s; G.Box(tx, ty, tw, 40 * s, K.Accent, 1, 20 * s); G.Text(Toast, G.W / 2f, ty + 8 * s, 17 * s, K.OnAccent, true, 0.5f); } Prev.Clear(); Prev.AddRange(It); if (Sel != null && Prev.Count > 0 && !Prev.Exists(i => i.Id == Sel)) Sel = Prev[0].Id; }
        protected abstract void DrawPage();

        // ── 설정 ──
        static readonly string[] Themes = { "auto", "light", "dark" }, Langs = { "auto", "ko", "en" };
        protected void Cycle(string[] a, string cur, int d, Action<string> set) { int i = Array.IndexOf(a, cur); if (i < 0) i = 0; set(a[(i + d + a.Length) % a.Length]); }
        protected void ThemeRow() { string th = Kit.Get("theme", "auto"); Choice("theme", T("테마", "Theme"), th == "auto" ? T("자동 (Windows)", "Auto (Windows)") : th == "light" ? T("라이트", "Light") : T("다크", "Dark"), () => Cycle(Themes, th, -1, H0.SetTheme), () => Cycle(Themes, th, 1, H0.SetTheme)); }
        protected void LangRow() { string la = Kit.Get("lang", "auto"); Choice("lang", T("언어 · Language", "Language · 언어"), la == "auto" ? T("자동 (Windows)", "Auto (Windows)") : la == "ko" ? "한국어" : "English", () => Cycle(Langs, la, -1, H0.SetLang), () => Cycle(Langs, la, 1, H0.SetLang)); }
        protected void Num(string id, string t, string key, double def, double min, double max, double step, string fmt, string sub = null) { double v = Kit.GetNum(key, def); Action<double> set = q => { Kit.Set(key, Math.Round(Mth.Clamp(q, min, max), 3)); H0.Apply(); }; Choice(id, t, v.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture), () => set(v - step), () => set(v + step), sub); }
        protected void Flag(string id, string t, string key, bool def, string sub = null) => Toggle(id, t, Kit.GetBool(key, def), v => { Kit.Set(key, v); H0.Apply(); }, sub);
        protected void Calm() { Flag("flash", T("화면 번쩍임 줄이기", "Reduce flashing"), "calm.flash", false, T("섬광 · 불꽃 · 빛 번짐 효과를 약하게 표시", "Softer flashes, sparks and glow")); Flag("shake", T("화면 흔들림 줄이기", "Reduce shaking"), "calm.shake", false, ShakeNote); } protected virtual string ShakeNote => T("화면이 흔들리지 않게 고정", "Keeps the picture steady");
        protected abstract void GameTab(); protected abstract void ClearAll(); protected abstract string Site { get; }
        protected void Settings()
        {
            Head(T("설정", "Settings")); Tabs(new[] { "screen", "sound", "game", "etc" }, new[] { T("화면", "Display"), T("소리", "Sound"), T("게임 · 조작", "Game & keys"), T("기타", "Other") }, _setTab, t => _setTab = t);
            switch (_setTab)
            {
                case "screen": ThemeRow(); LangRow(); Toggle("full", T("전체 화면", "Full screen") + " (F11)", H0.Full, v => H0.SetFull(v)); Flag("vsync", T("수직 동기화", "V-Sync"), "vsync", true, T("켜면 화면이 부드럽고, 끄면 입력 반응이 조금 빨라짐", "On: smoothest. Off: slightly faster input")); Num("bright", T("화면 밝기 (%)", "Brightness (%)"), "bright", 100, 60, 180, 10, "0"); Calm(); Flag("fps", T("프레임 정보 표시", "Show frame time"), "fps", false); break;
                case "sound": Vol("sfx", T("효과음", "Effects"), "vol.sfx", 0.8); Vol("mus", T("음악", "Music"), "vol.music", 0.5); Flag("bg", T("다른 창을 쓸 때 음소거", "Mute in background"), "mute.bg", true); if (H0.Snds.Error != null) Para(T("소리 장치 오류: ", "Sound device: ") + H0.Snds.Error, 14, K.Bad); break;
                case "game": GameTab(); Button("name", T("플레이어 이름: ", "Player name: ") + H0.PlayerName, () => H0.AskName()); Button("keys", T("키 · 게임패드 설정", "Change keys & gamepad"), () => Go("keys")); break;
                case "etc": Flag("boot", T("시작할 때 부팅 애니메이션 표시", "Startup animation"), "boot.anim", true); Flag("upd", T("업데이트 자동 확인", "Check for updates"), "update.auto", true, T("새 버전을 받아 두고 게임을 종료할 때 설치", "Downloads and installs when you quit")); Flag("again", T("업데이트한 뒤 다시 켜기", "Reopen after updating"), "update.relaunch", true, T("끄면 설치만 하고 게임은 켜지 않음", "When off, the game is installed but not started")); Button("check", T("지금 업데이트 확인", "Check for updates now"), () => H0.CheckNow()); Button("wiz", T("초기 설정 다시 하기", "Run first setup again"), () => { Wizard = 0; Go("wizard"); }); Button("bug", T("버그 리포트", "Report a bug"), () => H0.Dialog(() => Support.BugReport(H0))); Button("site", T("웹사이트 · 문의", "Website & contact"), () => Kit.Open(Site)); Button("clear", T("모든 기록 삭제", "Erase all records"), () => H0.AskClear(ClearAll)); break;
            }
            Y += 6 * S; Button("back", T("뒤로", "Back"), Esc);
        }
        void Vol(string id, string t, string key, double def) { double v = Kit.GetNum(key, def); Action<double> set = q => { Kit.Set(key, Math.Round(Mth.Clamp(q, 0, 1), 2)); H0.Apply(); H0.Snd("ok"); }; Choice(id, t, Math.Round(v * 100) + "%", () => set(v - 0.1), () => set(v + 0.1)); }
        protected void KeysPage()
        {
            Head(T("키 설정", "Controls")); G.Fit(Bind >= 0 ? T("새 키를 누르세요 (Esc 취소 · Delete 지정 해제)", "Press a new key (Esc cancel · Delete clear)") : T("항목을 선택하고 Enter 키나 클릭으로 변경합니다", "Select a box, then Enter or click to change"), X, Y - 4 * S, W, 15 * S, Bind >= 0 ? K.Accent : K.Sub); Y += 24 * S; float cw = W * 0.20f; int n = H0.In.Acts.Length; float rh = Math.Min(46 * S, (HH - Y - 150 * S) / n), bh = rh - 6 * S;
            for (int a = 0; a < n; a++)
            {
                G.Fit(H0.In.Acts[a].Name, X, Y + bh / 2 - 12 * S, W * 0.34f, 16 * S, K.Text, true); for (int c = 0; c < 3; c++) { int aa = a, cc = c; string id = "b" + a + "." + c; float bx = X + W - (3 - c) * (cw + 6 * S) + 6 * S; bool on = Sel == id, bd = Bind == a && BindSlot == c; It.Add(new Item { Id = id, X = bx, Y = Y, W = cw, H = bh, Ok = () => { Bind = aa; BindSlot = cc; } }); if (Sel == null) Sel = id; G.Box(bx, Y, cw, bh, bd ? K.Accent : K.Panel, 1, 8 * S); if (on) G.Box(bx, Y, cw, bh, K.Accent, 1, 8 * S, 2.2f * S); G.Fit(bd ? "…" : c < 2 ? Input.KeyName(H0.In.Keys[a, c]) : Input.PadName(H0.In.Pad[a]), bx + cw / 2, Y + bh / 2 - 11 * S, cw - 8 * S, 15 * S, bd ? K.OnAccent : c == 2 ? K.Sub : K.Text, c < 2, 0.5f); } Y += rh;
            }
            G.Fit(H0.In.PadThere ? T("게임패드가 연결되었습니다.", "A gamepad is connected.") : T("연결된 게임패드가 없습니다 (Xbox 호환 패드 지원).", "No gamepad found (Xbox-style pads are supported)."), X, Y + 2 * S, W, 14 * S, K.Sub); Y += 26 * S; Button("def", T("기본값으로 초기화", "Reset to defaults"), () => { H0.In.Reset(); H0.Snd("ok"); }); Button("back", T("뒤로", "Back"), Esc);
        }
        /// <summary>처음 설정: 1 언어 · 테마  2 편하게 보기  3 게임별</summary>
        protected abstract void WizardLast(); protected abstract string Hello { get; }
        protected void WizardPage()
        {
            if (Wizard == 0) { Head(T("환영합니다", "Welcome"), Hello); LangRow(); ThemeRow(); Button("next", T("다음", "Next"), () => { Wizard = 1; Sel = null; }, null, true); }
            else if (Wizard == 1) { Head(T("화면과 소리", "Comfort"), T("번쩍임이나 멀미가 불편하다면 켜 두세요. 나중에 설정에서 바꿀 수 있습니다.", "Turn these on if flashes or motion bother you. You can change them later in Settings.")); Calm(); Vol("sfx", T("효과음", "Effects"), "vol.sfx", 0.8); Vol("mus", T("음악", "Music"), "vol.music", 0.5); Button("next", T("다음", "Next"), () => { Wizard = 2; Sel = null; }, null, true); Button("prev", T("이전", "Back"), () => { Wizard = 0; Sel = null; }); }
            else { WizardLast(); Button("prev", T("이전", "Back"), () => { Wizard = 1; Sel = null; }); }
        }
        protected void WizardDone(Action then) { Kit.Set("setup.done", true); Set("main"); then?.Invoke(); }
    }
}

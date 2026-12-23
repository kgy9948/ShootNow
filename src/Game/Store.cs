// 기록 저장 (data\records.json): 챕터별 최고(싱글 스토리) · 싱글 무한 순위 · 멀티 플레이 순위 · 통계 · 버릇(미라주가 따라 함)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NowKit;

namespace NowPlay
{
    internal static class Store
    {
        public sealed class Best { public double Time, Score; public string Rank; } public sealed class Rec { public string Name, Date; public long Score; public int Wave; }
        static readonly Dictionary<string, Best> _best = new Dictionary<string, Best>(); static readonly List<Rec>[] _top = { new List<Rec>(), new List<Rec>(), new List<Rec>() }, _multi = { new List<Rec>(), new List<Rec>(), new List<Rec>() }, _defense = { new List<Rec>(), new List<Rec>(), new List<Rec>() }; static readonly Dictionary<string, double> _st = new Dictionary<string, double>(); static bool _loaded; public static bool ReadOnly; static string FilePath => Path.Combine(Kit.DataDir, "records.json");
        static void Load()
        {
            if (_loaded) return; _loaded = true; if (ReadOnly) return; try
            {
                if (!File.Exists(FilePath)) return; var j = MiniJson.Parse(File.ReadAllText(FilePath, Encoding.UTF8)); foreach (var kv in MiniJson.Obj(MiniJson.Get(j, "best")) ?? new Dictionary<string, object>()) _best[kv.Key] = new Best { Time = MiniJson.Num(kv.Value, 0, "time"), Score = MiniJson.Num(kv.Value, 0, "score"), Rank = MiniJson.Str(kv.Value, "rank") ?? "C" };
                foreach (var tb in new[] { new { k = "top", l = _top }, new { k = "multi", l = _multi }, new { k = "defense", l = _defense } }) for (int d = 0; d < 3; d++) foreach (var r in MiniJson.Arr(MiniJson.Get(MiniJson.Get(j, tb.k), d.ToString())) ?? new List<object>()) tb.l[d].Add(new Rec { Name = MiniJson.Str(r, "name") ?? "", Score = (long)MiniJson.Num(r, 0, "score"), Wave = (int)MiniJson.Num(r, 0, "wave"), Date = MiniJson.Str(r, "date") ?? "" }); foreach (var kv in MiniJson.Obj(MiniJson.Get(j, "stats")) ?? new Dictionary<string, object>()) if (kv.Value is double v) _st[kv.Key] = v;
            }
            catch (Exception e) { Kit.Log("기록 읽기 실패: " + e.Message); try { File.Copy(FilePath, FilePath + ".bad", true); } catch { } }
        }
        static void Save()
        {
            if (ReadOnly) return; try { var b = _best.ToDictionary(k => k.Key, k => (object)MiniJson.O("time", k.Value.Time, "score", k.Value.Score, "rank", k.Value.Rank)); Func<List<Rec>[], object> tab = l => { var t = new Dictionary<string, object>(); for (int d = 0; d < 3; d++) t[d.ToString()] = l[d].Select(r => (object)MiniJson.O("name", r.Name, "score", (double)r.Score, "wave", (double)r.Wave, "date", r.Date)).ToList(); return t; }; string tmp = FilePath + ".tmp"; File.WriteAllText(tmp, MiniJson.Write(MiniJson.O("best", b, "top", tab(_top), "multi", tab(_multi), "defense", tab(_defense), "stats", _st.ToDictionary(k => k.Key, k => (object)k.Value))), new UTF8Encoding(false)); if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath); } catch (Exception e) { Kit.Log("기록 저장 실패: " + e.Message); }
        }
        public static Best Get(string id, int diff) { Load(); Best b; return _best.TryGetValue(id + "." + diff, out b) ? b : null; } public static List<Rec> Top(int diff) { Load(); return _top[diff]; } public static List<Rec> TopMulti(int diff) { Load(); return _multi[diff]; } public static List<Rec> TopDefense(int diff) { Load(); return _defense[diff]; } public static double Stat(string k) { Load(); double v; return _st.TryGetValue(k, out v) ? v : 0; }
        /// <summary>몇 번째 챕터까지 열렸는지</summary>
        public static int Open { get { Load(); int n = 0; while (n < 4 && Enumerable.Range(0, 3).Any(d => _best.ContainsKey(Def.Stages[n].Id + "." + d))) n++; return n; } } public static bool Finished { get { Load(); return Enumerable.Range(0, 3).Any(d => _best.ContainsKey("s5." + d)); } }
        public static bool Done(Game g) { Load(); string k = g.St.Id + "." + g.Diff; Best o; bool nw = !_best.TryGetValue(k, out o); if (nw) _best[k] = o = new Best { Time = 1e9, Rank = "C" }; bool better = g.Score > o.Score; o.Score = Math.Max(o.Score, g.Score); o.Time = Math.Min(o.Time, g.Time); if ("SABC".IndexOf(g.Rank[0]) < "SABC".IndexOf(o.Rank[0])) o.Rank = g.Rank; Save(); return better && !nw; }
        /// <summary>싱글 무한 · 멀티 플레이 순위 (10위 밖이면 0)</summary>
        public static int Add(int diff, string name, long score, int wave, bool multi = false, bool defense = false) { Load(); if (score <= 0) return 0; var l = (defense ? _defense : multi ? _multi : _top)[diff]; int i = l.FindIndex(x => x.Score < score); if (i < 0) i = l.Count; l.Insert(i, new Rec { Name = name, Score = score, Wave = wave, Date = DateTime.Now.ToString("yyyy-MM-dd") }); if (l.Count > 10) l.RemoveRange(10, l.Count - 10); Save(); return i < 10 ? i + 1 : 0; }
        public static void Rename(int diff, int rank, string n) { Load(); if (rank >= 1 && rank <= _top[diff].Count) { _top[diff][rank - 1].Name = n; Save(); } }
        public static void Finish(Game g) { Load(); Action<string, double> add = (k, v) => { double o; _st.TryGetValue(k, out o); _st[k] = o + v; }; add("games", 1); add("secs", g.Me.Secs); add("kills", g.Kills); add("heads", g.Heads); add("shots", g.Fired); add("hits", g.Hit); add("dash", g.Me.Dash); add("jump", g.Me.Jump); add("nade", g.Me.Nade); add("skills", g.Me.Skills); if (g.Versus && g.Lost) { string k = g.St.Goal == Goal.Ffa ? "ffa" : "team"; add(k + ".n", 1); if (g.ResultOf(g.Local) > 0) add(k + ".win", 1); _st[k + ".best"] = Math.Max(Stat(k + ".best"), g.Kills); } for (int i = 0; i < 5; i++) add("gun" + i, g.Me.Gun[i]); _st["combo"] = Math.Max(Stat("combo"), g.BestCombo); add("deaths", g.Versus ? g.Deaths : g.Dead ? 1 : 0); Save(); }
        public static Habit Habit() { var h = new Habit { Dash = Stat("dash"), Jump = Stat("jump"), Nade = Stat("nade"), Secs = Stat("secs"), Shots = Stat("shots"), Hits = Stat("hits") }; for (int i = 0; i < 5; i++) h.Gun[i] = Stat("gun" + i); return h; }
        public static void Clear() { Load(); _best.Clear(); foreach (var t in _top.Concat(_multi).Concat(_defense)) t.Clear(); _st.Clear(); Save(); }
    }
}

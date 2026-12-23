// 옛 이름(TinpNow)으로 저장한 설정 · 기록을 새 이름 폴더로 한 번만 복사 (옛 파일은 그대로 둠)
using System.IO;

namespace NowPlay
{
    internal static class OldData
    {
        static readonly string[] Files = { "settings.json", "records.json" };
        /// <summary>새 폴더에 설정도 기록도 없을 때만 복사. 복사한 파일 수</summary>
        public static int Copy(string from, string to)
        {
            if (!Directory.Exists(from)) return 0; foreach (var f in Files) if (File.Exists(Path.Combine(to, f))) return 0;
            Directory.CreateDirectory(to); int n = 0; foreach (var f in Files) { string s = Path.Combine(from, f); if (File.Exists(s)) { File.Copy(s, Path.Combine(to, f), false); n++; } } return n;
        }
    }
}

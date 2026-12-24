using System;
using System.Drawing;
using System.IO;
using NowKit;

namespace NowPlay
{
    static class Program
    {
        [STAThread]
        static int Main(string[] a)
        {
            // 옛 이름 TinpNow 의 설정 · 기록 이어받기. ShootNow 의 것은 Kit 이 이어받음 (OldNames) (포터블은 exe 옆 data 폴더를 그대로 쓰므로 필요 없음)
            try { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NAMU.LABS"); if (!Kit.Portable && !Directory.Exists(Path.Combine(d, "ShootNow"))) OldData.Copy(Path.Combine(d, "TinpNow"), Path.Combine(d, "JustShoot")); } catch (Exception) { }
            return Host.Main2(a, new AppMeta { Name = "JustShoot", OldNames = new[] { "ShootNow" }, Repo = "kgy9948/JustShoot", Brand = Color.FromArgb(0xB2, 0x54, 0x06), BrandDark = Color.FromArgb(0xDF, 0x71, 0x16), DescKo = "하늘 도시 테세라를 되찾는 1인칭 슈팅 게임", DescEn = "A first-person shooter about taking back a sky city", Cli = false, UpdateKo = "진행 중인 게임은 저장되지 않습니다. 등급 · 순위 · 설정은 그대로 유지됩니다.", UpdateEn = "The game in progress is not saved. Your ranks, scores and settings are kept." }, (off, w, h) => new Play(off, w, h));
        }
    }
}

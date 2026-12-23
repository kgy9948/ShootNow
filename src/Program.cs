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
            // 옛 이름 TinpNow 의 설정 · 기록 이어받기 (포터블은 exe 옆 data 폴더를 그대로 쓰므로 필요 없음)
            try { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NAMU.LABS"); if (!Kit.Portable) OldData.Copy(Path.Combine(d, "TinpNow"), Path.Combine(d, "ShootNow")); } catch (Exception) { }
            return Host.Main2(a, new AppMeta { Name = "ShootNow", Repo = "kgy9948/ShootNow", Brand = Color.FromArgb(0x24, 0x47, 0xC8), DescKo = "플레이어가 단 한 명 남아 있던 때를 그린 1인칭 슈팅 게임", DescEn = "A first-person shooter set when one player was left", Cli = false, UpdateKo = "진행 중인 게임은 저장되지 않습니다. 등급 · 순위 · 설정은 그대로 유지됩니다.", UpdateEn = "The game in progress is not saved. Your ranks, scores and settings are kept." }, (off, w, h) => new Play(off, w, h));
        }
    }
}

using System;
using System.Drawing;
using NowKit;

namespace NowPlay
{
    static class Program
    {
        [STAThread]
        static int Main(string[] a) => Host.Main2(a, new AppMeta { Name = "TinpNow", Repo = "kgy9948/TinpNow", Brand = Color.FromArgb(0x24, 0x47, 0xC8), DescKo = "플레이어가 한 명 남아 있던 때의 1인칭 슈팅", DescEn = "A first-person shooter set when one player was left", Cli = false, UpdateKo = "하던 기록은 처음부터 다시 하게 됩니다. 저장된 등급 · 순위 · 설정은 그대로 남습니다.", UpdateEn = "A record in progress will start over. Your ranks, scores and settings are kept." }, (off, w, h) => new Play(off, w, h));
    }
}

// ShootNow 부팅 애니메이션 장면 (NowKit/Boot/gen_boot.py 가 만든 파일. 고치려면 거기서)
internal static class BootScene
{
    public static readonly int Light = 0x2CCFC4, Dark = 0x14246E, Ms = 980;
    public static readonly string[] Parts =
    {
        "S|M42,33H33V75H42|x 60 420 -40 0 b;x 620 700 0 4;x 700 860 0 -4 b",
        "S|M66,33H75V75H66|x 60 420 40 0 b;x 620 700 0 -4;x 700 860 0 4 b",
        "S|M44.5,67v-2a9.5,9.5 0 0,1 19,0v2|a 380 470 0 1;tr 380 620 0 1 io",
        "F|M48.4,45a5.6,5.6 0 1,0 11.2,0a5.6,5.6 0 1,0 -11.2,0z|p 54 45;s 440 640 0 1 b",
        "W|690",
    };
}

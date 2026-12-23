// 증강 표. 값을 고치면 설명도 따라 바뀜
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NowPlay
{
    /// <summary>증강 하나. Spec = 효과:값 (체력 1 = 5)</summary>
    internal sealed class Aug
    {
        public int Id, Tier; public L2 Name; public KeyValuePair<string, double>[] Spec; public string Key => Id.ToString(CultureInfo.InvariantCulture); L2? _d;
        public L2 Desc { get { if (_d == null) { var k = new List<string>(); var e = new List<string>(); foreach (var s in Spec) Augs.Say(s.Key, s.Value, k, e); _d = new L2(string.Join(" · ", k), string.Join(" · ", e)); } return _d.Value; } }
        public double Get(string k) { double v = 0; foreach (var s in Spec) if (s.Key == k) v += s.Value; return v; }
    }
    internal static class Augs
    {
        public static readonly L2[] TierName = { "실버|Silver", "골드|Gold", "다이아몬드|Diamond", "에메랄드|Emerald" }; public static readonly uint[] TierC = { 0xAEB9CC, 0xFFC84A, 0x6FE3F5, 0x4FE08A };
        static Aug A(int id, int tier, string name, string spec) => new Aug { Id = id, Tier = tier, Name = name, Spec = spec.Split(',').Select(x => { var p = x.Split(':'); return new KeyValuePair<string, double>(p[0], double.Parse(p[1], CultureInfo.InvariantCulture)); }).ToArray() };
        static string P(double v) => (v > 0 ? "+" : "") + v + "%";
        internal static void Say(string k, double v, List<string> ko, List<string> en)
        {
            Action<string, string> a = (x, y) => { ko.Add(x); en.Add(y); }; switch (k)
            {
                case "hp": a("최대 체력 " + (v > 0 ? "+" : "") + v * 5, "max health " + (v > 0 ? "+" : "") + v * 5); break; case "dmg": a("모든 피해량 " + P(v), "all damage " + P(v)); break; case "spd": a("이동 속도 " + P(v), "move speed " + P(v)); break; case "spe": a("항상 이동 속도 +" + v * 20 + "%", "move speed +" + v * 20 + "% all the time"); break;
                case "jmp": if (v <= -100) a("점프 불가", "no jumping"); else a("점프 높이 " + P(v), "jump height " + P(v)); break; case "grav": a("중력 " + P(v), "gravity " + P(v)); break; case "scl": a("몸 크기 " + P(v), "body size " + P(v)); break; case "mag": a("모든 무기의 탄창 " + P(v), "magazines " + P(v)); break; case "rl": a("재장전 · 연사 속도 " + P(v), "reload and fire rate " + P(v)); break;
                case "pc": a("총알이 적을 " + v + "명 더 관통", "bullets pierce " + v + " more"); break; case "res": a("받는 피해 -" + 20 * v + "%", "damage taken -" + 20 * v + "%"); break; case "arm": a("방탄복 +" + v + "등급 (받는 피해 -" + 12 * v + "%)", "body armor +" + v + " (damage taken -" + 12 * v + "%)"); break; case "reg": a("체력 자동 재생 초당 " + 2.5 * v, "regenerate " + 2.5 * v + " health per second"); break;
                case "inv": a("항상 투명 (가까이 가면 들킴)", "always invisible except up close"); break; case "glow": a("대신 내 위치가 항상 드러남", "but your position is always revealed"); break; case "refl": a("받은 피해의 " + v + "%를 되돌려줌", "returns " + v + "% of damage taken"); break; case "vmp": a("적을 맞히면 체력 20 회복 (" + (v >= 3 ? 1 : 3) + "초마다)", "hits heal 20 (every " + (v >= 3 ? 1 : 3) + " s)"); break;
                case "trc": a("맞힌 적의 위치가 3초 동안 드러남", "hit enemies are revealed for 3 s"); break; case "shk": a("맞힌 적이 1초 동안 크게 느려짐 (3초마다)", "hits slow the enemy for 1 s (every 3 s)"); break; case "stn": a("맞힌 적이 기절할 확률 " + v + "%", v + "% chance to stun"); break; case "bom": a("맞힌 자리에서 폭발할 확률 " + v + "%", v + "% chance of a small blast"); break; case "gst": a("맞힌 적을 밀쳐낼 확률 " + v + "%", v + "% chance to push the enemy back"); break;
                case "spl": a("맞힌 적 근처의 적 2명도 피해의 40%를 받음", "2 enemies near the target take 40% too"); break; case "sav": a("탄약을 쓰지 않을 확률 " + v + "%", v + "% chance to save the round"); break; case "rage": a("체력이 절반 이하일 때 피해량 +35%", "damage +35% at half health or less"); break; case "frenzy": a("체력 절반 이하에서 피해량 +50%, 20% 이하에서 +100%", "damage +50% at half health, +100% at 20%"); break;
                case "focus": a("조준하면 피해량 +40%, 조준하지 않으면 -10%", "damage +40% while aiming, -10% otherwise"); break; case "gamble": a("부활하거나 웨이브가 시작될 때마다 피해량 +50% 또는 -20%", "each life or wave: damage +50% or -20%"); break; case "bandage": a("목숨마다 한 번, 체력이 30 이하가 되면 20 회복 + 5초 재생", "once per life at 30 health: heal 20 and regenerate for 5 s"); break; case "totem": a("목숨마다 한 번, 쓰러질 피해를 버티고 3초 무적 + 체력 40 회복", "once per life: survive a fatal hit, 3 s invulnerable and heal 40"); break;
                case "adapt": a("피해를 받으면 3초 동안 받는 피해 -20%", "damage taken -20% for 3 s after a hit"); break; case "pact": a("대신 초당 체력 5 감소 (20 아래로는 줄지 않음)", "but lose 5 health per second (not below 20)"); break; case "hawk": a("48m 안의 적 위치가 항상 보임", "see every enemy within 48 m"); break; case "abs": a("부활하거나 웨이브가 시작될 때마다 보호막 " + v * 10, v * 10 + " shield each life or wave"); break;
                case "kh": a("처치하면 체력 20 회복", "kills heal 20"); break; case "ks": a("처치하면 " + v + "초 동안 이동 속도 +40%", "kills give +40% speed for " + v + " s"); break; case "ka": a("처치하면 탄창이 가득 참", "kills refill the magazine"); break; case "kf": a("처치할 때마다 수류탄 1개", "a grenade for every kill"); break; case "kab": a("처치하면 10초 동안 보호막 20", "kills give a 20 shield for 10 s"); break;
                case "coupon": a("증강을 고를 때 한 번씩 새로 고침 가능", "one refresh whenever you pick"); break; case "clover": a("앞으로 실버 증강이 나오지 않음", "no more silver augments"); break; case "skup": a("부활하거나 웨이브가 시작될 때마다 스킬 횟수 +" + v, "+" + v + " skill charges each life or wave"); break; case "nade": a("부활하거나 웨이브가 시작될 때마다 수류탄 " + v + "개", v + " grenades each life or wave"); break;
                case "med": a("부활하거나 웨이브가 시작될 때마다 체력 40 회복", "heal 40 each life or wave"); break; case "tspd": a("부활하거나 웨이브가 시작되면 " + v + "초 동안 이동 속도 +40%", "+40% speed for " + v + " s each life or wave"); break; case "tres": a("부활하거나 웨이브가 시작되면 " + v + "초 동안 받는 피해 -20%", "damage taken -20% for " + v + " s each life or wave"); break; case "tinv": a("부활하거나 웨이브가 시작되면 " + v + "초 동안 투명", "invisible for " + v + " s each life or wave"); break;
                case "rec": a("반동 " + P(v), "recoil " + P(v)); break; case "sp": a("총알 퍼짐 " + P(v), "bullet spread " + P(v)); break; case "amv": a("조준 중 이동 속도 " + P(v), "aimed move speed " + P(v)); break; case "hsd": a("헤드샷 피해량 " + P(v), "headshot damage " + P(v)); break; case "ten": a("느려짐 · 기절 · 사격 불가 시간 -" + v + "%", "slow, stun and jam last " + v + "% less"); break; case "fall": a("전장 밖으로 떨어져도 피해 없음", "no damage from falling out of the arena"); break;
                case "mel": a("근접 피해량 " + P(v), "melee damage " + P(v)); break; case "msp": a("근접 공격 속도 " + P(v), "melee speed " + P(v)); break; case "mrg": a("근접 공격 거리 " + P(v), "melee reach " + P(v)); break; case "mls": a("근접으로 준 피해의 " + v + "% 회복", "heal " + v + "% of melee damage"); break; case "bld": a("새 근접 무기 1개", "a new melee weapon"); break; case "pst": a("무작위 퍼크가 달린 권총 1자루", "a pistol with a random perk"); break;
                case "lmg": a("무작위 경기관총 1자루", "a random light machine gun"); break; case "spc": a("무작위 특수 무기 1자루", "a random special weapon"); break; case "perk": a("들고 있는 총에 무작위 퍼크 장착", "adds a random perk to the held gun"); break; case "nrad": a("수류탄 폭발 범위 " + P(v), "grenade blast radius " + P(v)); break; case "nfire": a("수류탄이 터진 자리에 불길이 남음", "grenades leave a fire"); break; case "nstn": a("수류탄에 맞은 적이 1초 동안 기절", "grenades stun for 1 s"); break;
                case "kinv": a("처치하면 " + v + "초 동안 투명", "kills make you invisible for " + v + " s"); break; case "dsh": a("대시 충전 횟수 +1", "one more dash charge"); break;
                case "gun": a(v > 1 ? "무작위 무기 " + v + "자루 + 탄약 가득" : "무작위 무기 1자루 + 탄약 가득", v + " random weapon(s) and full ammo"); break; case "sk": { var s = Skills.Get((int)v); a("스킬 획득: " + s.Name.Ko + " (빈 칸이 없으면 교체)", "skill: " + s.Name.En + " (replaces one if both slots are full)"); break; } case "meta": a(new[] { "", "50% 확률로 무작위 골드 증강, 실패하면 최대 체력 +20", "무작위 실버 증강 2개를 함께 획득", "다이아몬드 증강을 하나 더 선택", "가진 증강을 모두 같은 등급의 다른 증강으로 교체" }[(int)v], new[] { "", "50%: a random gold augment, otherwise max health +20", "also get 2 random silver augments", "choose one more diamond augment", "turn every augment into another of the same tier" }[(int)v]); break;
            }
        }
        public static readonly Aug[] All =
        {
            A(1, 0, "체력 단련|Conditioning", "hp:4"),
            A(2, 0, "경량화|Lightweight", "spd:10"),
            A(3, 0, "점프 부츠|Spring Boots", "jmp:25"),
            A(4, 0, "응급 처치|First Aid", "reg:1"),
            A(5, 0, "확장 탄창|Extended Mags", "mag:30"),
            A(6, 0, "빠른 손놀림|Quick Hands", "rl:15"),
            A(7, 0, "폭발물 보급|Explosives Supply", "nade:2"),
            A(8, 0, "전술 장비|Tactical Kit", "nade:1,sp:-10"),
            A(9, 0, "아드레날린 주사|Adrenaline Shot", "sk:12"),
            A(10, 0, "대시 부츠|Dash Boots", "sk:13"),
            A(11, 0, "정찰 레이더|Recon Radar", "sk:6"),
            A(12, 0, "휴대용 바리케이드|Portable Barricade", "sk:7"),
            A(13, 0, "순간 이동기|Blinker", "sk:15"),
            A(14, 0, "구급상자|First-aid Box", "med:1"),
            A(15, 0, "물약 꾸러미|Potion Pack", "tspd:30,tres:30"),
            A(16, 0, "깃털 신발|Feather Boots", "grav:-15,fall:1"),
            A(17, 0, "저중력 장치|Low-G Device", "grav:-30"),
            A(18, 0, "조준 이동 훈련|Aim-walk Training", "amv:50"),
            A(19, 0, "단단한 자세|Firm Stance", "rec:-35"),
            A(20, 0, "전투 고글|Combat Goggles", "ten:50"),
            A(21, 0, "응급 붕대|Bandage", "bandage:1"),
            A(22, 0, "날카로운 탄|Sharp Rounds", "dmg:8"),
            A(23, 0, "보호막 충전|Shield Charge", "abs:2"),
            A(24, 0, "새로 고침 쿠폰|Refresh Coupon", "coupon:1"),
            A(25, 0, "추적탄|Tracer Rounds", "trc:1"),
            A(26, 0, "무거운 탄띠|Heavy Belt", "mag:60,spd:-8"),
            A(27, 0, "경량 장비|Light Gear", "spd:20,hp:-2"),
            A(28, 0, "생명력|Vitality", "hp:6,spd:-5"),
            A(29, 0, "안정 사격|Steady Aim", "dmg:12"),
            A(30, 0, "한탕주의|Jackpot", "meta:1"),
            A(31, 0, "손놀림|Handiness", "rl:8,spd:5"),
            A(32, 0, "정밀 조준|Precision", "dmg:6,pc:1"),
            A(33, 0, "연막 보급|Smoke Supply", "sk:46"),
            A(34, 0, "섬광탄 보급|Flash Supply", "nade:1,nstn:1"),
            A(35, 0, "용수철|Springs", "jmp:40"),
            A(36, 0, "심폐 강화|Cardio", "spe:1,hp:-2"),
            A(37, 0, "의무병 가방|Medic Bag", "med:1,hp:2"),
            A(38, 0, "전술 방패|Tactical Shield", "abs:3"),
            A(39, 0, "관통탄|Piercing Rounds", "pc:1"),
            A(40, 0, "텅스텐 탄심|Tungsten Core", "dmg:10"),
            A(41, 0, "전격탄|Stun Rounds", "stn:8"),
            A(42, 0, "정찰 드론|Recon Drone", "sk:59"),
            A(43, 0, "예비 권총|Backup Pistol", "pst:1"),
            A(44, 0, "무작위 칼날|Random Blade", "bld:1,mel:15"),
            A(45, 0, "그래플 훅|Grappling Hook", "sk:36"),
            A(46, 0, "응급 키트|Med Kit", "sk:38"),
            A(47, 0, "덫 설치|Trapper", "sk:54"),
            A(48, 0, "속전속결|Blitz Step", "ks:3"),
            A(49, 0, "숙련 장전|Practiced Reload", "rl:12"),
            A(50, 0, "탄약 회수|Ammo Scavenger", "ka:1"),
            A(51, 1, "철갑탄|AP Rounds", "dmg:15"),
            A(52, 1, "강철 체질|Iron Body", "hp:8"),
            A(53, 1, "방탄 강화|Armor Up", "arm:1"),
            A(54, 1, "무기 개조|Weapon Mod", "dmg:20"),
            A(55, 1, "소형화|Shrink", "scl:-20,spd:5"),
            A(56, 1, "그림자 걸음|Shadow Step", "tinv:6"),
            A(57, 1, "질주|Sprint", "spd:20"),
            A(58, 1, "화염 달인|Fire Master", "nade:1,nfire:1"),
            A(59, 1, "에너지 방패 팩|Energy Shield Pack", "sk:5"),
            A(60, 1, "지뢰 매설|Minelayer", "sk:8"),
            A(61, 1, "냉기 파동|Frost Wave", "sk:11"),
            A(62, 1, "의료 비컨|Medic Beacon", "sk:10"),
            A(63, 1, "거치식 화력|Heavy Support", "lmg:1,mag:20"),
            A(64, 1, "차원 닻|Dimension Anchor", "sk:16"),
            A(65, 1, "흡혈탄|Vampire Rounds", "vmp:1"),
            A(66, 1, "감전탄|Static Rounds", "shk:1"),
            A(67, 1, "가시 갑옷|Thorns", "refl:30"),
            A(68, 1, "분노|Rage", "rage:1"),
            A(69, 1, "적응형 장갑|Adaptive Armor", "adapt:1"),
            A(70, 1, "기습|Ambush", "tspd:5,tres:5"),
            A(71, 1, "행운의 클로버|Lucky Clover", "clover:1"),
            A(72, 1, "도박사|Gambler", "gamble:1"),
            A(73, 1, "그림자 은신|Shadow Hide", "kinv:2"),
            A(74, 1, "저격수의 집중|Sniper Focus", "focus:1"),
            A(75, 1, "발광 사냥꾼|Glowing Hunter", "dmg:30,glow:1"),
            A(76, 1, "중장갑|Heavy Plating", "hp:12,arm:1,spd:-12"),
            A(77, 1, "단거리 선수|Sprinter", "spd:30,dmg:-10"),
            A(78, 1, "고폭탄|High Explosive", "dmg:20,spd:-5"),
            A(79, 1, "방벽|Bulwark", "arm:1,hp:4"),
            A(80, 1, "속사 훈련|Rapid Fire", "rl:30"),
            A(81, 1, "드럼 탄창|Drum Mag", "mag:75"),
            A(82, 1, "야간 작전|Night Ops", "spd:15"),
            A(83, 1, "폭파 전문|Demolitions", "nade:2,nrad:30"),
            A(84, 1, "경호원|Bodyguard", "arm:1,abs:2"),
            A(85, 1, "재생 장치|Regenerator", "reg:1,abs:2"),
            A(86, 1, "돌진|Charge", "sk:18"),
            A(87, 1, "무력화 장치|Disruptor", "sk:19"),
            A(88, 1, "추적 늑대|Hunting Wolves", "sk:20"),
            A(89, 1, "사냥꾼 본능|Hunter Instinct", "dmg:15,spd:5"),
            A(90, 1, "운명의 주사위|Dice of Fate", "meta:4"),
            A(91, 1, "스킬 숙련|Skill Practice", "skup:1"),
            A(92, 1, "폭파탄|Blast Rounds", "bom:15"),
            A(93, 1, "질풍탄|Gust Rounds", "gst:25"),
            A(94, 1, "분산탄|Split Rounds", "spl:1"),
            A(95, 1, "무한 탄띠|Endless Belt", "sav:15"),
            A(96, 1, "칼날 무리|Blade Swarm", "sk:22"),
            A(97, 1, "무기 상자|Weapon Crate", "gun:1"),
            A(98, 1, "투척 전문|Throwing Pack", "nade:3"),
            A(99, 1, "저격수 보급|Sniper Supply", "gun:1"),
            A(100, 1, "특수 보급|Special Issue", "spc:1"),
            A(101, 1, "실험 무기 상자|Experimental Crate", "spc:1,perk:1"),
            A(102, 1, "지뢰밭|Minefield", "sk:8,nade:1"),
            A(103, 1, "탄환 폭풍|Bullet Storm", "sk:37"),
            A(104, 1, "위장|Camouflage", "sk:42"),
            A(105, 1, "교란 펄스|Jam Pulse", "sk:44"),
            A(106, 1, "전리품 사냥|Loot Hunter", "kh:1"),
            A(107, 1, "현상금 사냥꾼|Bounty Hunter", "kab:1"),
            A(108, 2, "거인화|Giant", "scl:25,hp:16"),
            A(109, 2, "광전사|Berserker", "dmg:35"),
            A(110, 2, "불굴|Indomitable", "res:1"),
            A(111, 2, "무기고|Arsenal", "gun:2"),
            A(112, 2, "유령|Phantom", "spd:22,tinv:10"),
            A(113, 2, "유리 대포|Glass Cannon", "dmg:60,hp:-6"),
            A(114, 2, "불사조|Phoenix", "reg:2,hp:4"),
            A(115, 2, "무적 프로토콜|Invuln Protocol", "sk:4"),
            A(116, 2, "센트리 터렛|Sentry Turret", "sk:1"),
            A(117, 2, "유탄 발사기|Grenade Launcher", "sk:3"),
            A(118, 2, "공습 요청|Airstrike", "sk:9"),
            A(119, 2, "자리 바꾸기|Swap", "sk:65"),
            A(120, 2, "시간 역행|Rewind", "sk:17"),
            A(121, 2, "구사일생|Close Call", "totem:1"),
            A(122, 2, "거울 방패|Mirror Shield", "refl:60"),
            A(123, 2, "매의 눈|Hawkeye", "hawk:1"),
            A(124, 2, "보물 상자|Treasure Chest", "meta:2"),
            A(125, 2, "폭발물 전문가|Explosives Expert", "nade:3,nrad:40"),
            A(126, 2, "광기|Frenzy", "frenzy:1"),
            A(127, 2, "흡혈귀|Vampire", "vmp:3,hp:-6"),
            A(128, 2, "과부하|Overclock", "mag:100,rl:40,glow:1"),
            A(129, 2, "그림자 계약|Shadow Pact", "kinv:4,tinv:8,hp:-6"),
            A(130, 2, "저거너트|Juggernaut", "res:2,spd:-20,jmp:-40"),
            A(131, 2, "악마의 계약|Devil Pact", "dmg:80,pact:1"),
            A(132, 2, "철벽|Iron Wall", "arm:2,abs:4,spd:-10"),
            A(133, 2, "타이탄|Titan", "hp:20,spd:-10"),
            A(134, 2, "암살자|Assassin", "dmg:35,spd:15,hp:-8,mel:40"),
            A(135, 2, "요새화|Fortify", "arm:2,res:1"),
            A(136, 2, "총력전|All In", "dmg:25,mag:50,rl:25"),
            A(137, 2, "질풍|Gale", "spd:28,jmp:25"),
            A(138, 2, "야전 의무관|Field Medic", "sk:10,med:1"),
            A(139, 2, "전격전|Blitzkrieg", "sk:12,sk:13"),
            A(140, 2, "보루|Bastion", "sk:7,abs:4"),
            A(141, 2, "추가 보급|Extra Supply", "meta:3"),
            A(142, 2, "스킬 달인|Skill Master", "skup:2"),
            A(143, 2, "연사 개조|Rapid Mod", "rl:15,mag:20"),
            A(144, 2, "용병단|Mercenaries", "sk:23"),
            A(145, 2, "지진 강타|Ground Slam", "sk:24"),
            A(146, 2, "중화기 보급|Heavy Supply", "gun:1"),
            A(147, 2, "무기 도박|Weapon Gamble", "gun:2"),
            A(148, 2, "유도 미사일|Guided Missile", "sk:27"),
            A(149, 2, "폭파 장인|Demolition Pro", "kf:1,nade:2"),
            A(150, 3, "전쟁의 신|God of War", "dmg:60,hp:10"),
            A(151, 3, "거상|Colossus", "hp:28,arm:2,spd:-15"),
            A(152, 3, "폭풍|Tempest", "spd:32,jmp:30,dmg:15"),
            A(153, 3, "불멸|Immortal", "reg:3,hp:8"),
            A(154, 3, "군주|Warlord", "dmg:40,mag:100,rl:40,pc:1"),
            A(155, 3, "이지스|Aegis", "res:2,abs:4"),
            A(156, 3, "무한 병기고|Infinite Armory", "sk:1,sk:9,nade:3"),
            A(157, 3, "유령 왕|Ghost King", "kinv:4,tinv:12,spd:18,dmg:10"),
            A(158, 3, "광전사의 피|Berserker Blood", "dmg:80,hp:-8"),
            A(159, 3, "수호천사|Guardian Angel", "sk:4,sk:5,hp:6"),
            A(160, 3, "포식자|Apex", "dmg:40,spe:2"),
            A(161, 3, "신기루|Mirage", "sk:15,sk:16,sk:65"),
            A(162, 3, "불멸의 불사조|Eternal Phoenix", "reg:2,hp:12,abs:2"),
            A(163, 3, "탄두 장인|Warhead Master", "pc:1,dmg:10,stn:10,bom:15,gst:25,spl:1,sav:15,rl:10"),
            A(164, 3, "무기 수집가|Collector", "gun:3,bld:1"),
            A(165, 3, "포화|Barrage", "sk:26"),
            A(166, 0, "주먹의 정석|Boxing Basics", "mel:25,msp:10"),
            A(167, 0, "긴 팔|Long Reach", "mrg:25"),
            A(168, 1, "검객|Duelist", "mel:45,msp:15"),
            A(169, 1, "흡혈 칼날|Blood Edge", "mls:30,mel:15"),
            A(170, 1, "돌격대장|Vanguard", "mel:30,spd:12,arm:1"),
            A(171, 2, "무기의 달인|Weapon Master", "mel:70,mrg:20,dmg:10"),
            A(172, 3, "검성|Blade Saint", "mel:120,msp:35,mls:20,mrg:25"),
            A(173, 0, "안정 장치|Stabilizer", "rec:-25,sp:-15"),
            A(174, 1, "퍼크 각인|Perk Engraving", "perk:1"),
            A(175, 1, "정조준 교본|Marksman Manual", "amv:40,rec:-20,hsd:20"),
            A(176, 2, "완전 개조|Full Overhaul", "perk:1,mag:30,rec:-30"),
            A(177, 2, "머리 사냥꾼|Headhunter", "hsd:45"),
            A(178, 2, "중화기병|Heavy Gunner", "lmg:1,mag:40,arm:1"),
            A(179, 3, "살아 있는 병기고|Living Arsenal", "gun:4,perk:1,mag:30,rl:20"),
            A(180, 1, "잔상|Afterimage", "dsh:1"),
        };
        static readonly Dictionary<string, Aug> Map = All.ToDictionary(a => a.Key); public static Aug Get(string key) { Aug a; return Map.TryGetValue(key, out a) ? a : null; }
    }
}

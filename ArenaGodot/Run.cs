using System;
using System.Collections.Generic;
using System.Linq;

public enum Phase { Betting, Fight, Result, Shop, Won, Lost }

public sealed partial class Run
{
    // A trigger adds its wage to the match subtotal. A repeat purchase adds a level.
    public record Trait(string Name, string Tag, string Detail, int Gain, int Price, Func<Fighter,string,bool> When)
    {
        public string Explain { get; init; } = Detail+"마다 "+Gain+"G";
        public string Badge { get; init; } = Gain+"G";
        public int Rarity { get; init; }

        // Contextual cards need a specific opponent or a combat event.
        // Do not predict them when inspecting a fighter before the fight.
        internal Trait(string name, string tag, string detail, int gain, int price)
            : this(name,tag,detail,gain,price,static (_,_)=>false) {}
    }
    public record Payment(Fighter Who, string Key, int Base, int Stacks, int Mask, int Gold)
    {
        public string Expression { get; init; }
        // Only combat awards carry an action. The target is the actual opponent
        // at impact, which can differ from Who.Target on a parry or an area hit.
        public Fighter Opponent { get; init; }
        public string ActionName { get; init; }
        // Doubled by the crowd's frenzy.
        public bool Frenzy { get; init; }
        // Card money held in the pot. It is paid only if the pick survives.
        public bool Pending { get; init; }
        // Names of the combinations that multiplied it, and their product.
        public string Combo { get; init; }
        public int Factor { get; init; } = 1;
        // Gold includes the gain on earlier wages when the chain rises.
        public int Revalued { get; init; }
    }
    public static readonly string[] Tags = {"연타","반격","처형","나락","독","역전","기록"};
    static bool Edge(Fighter f) => (f.Pos/Battle.ArenaBounds).LengthSquared()>=.64f;
    // IDs are positions in the illustration plates and in saved contracts.
    // Rarity: 0 common (2 tickets), 1 uncommon (3), 2 rare (4).
    public static readonly Trait[] Traits =
    {
        new("삼연격","연타","세 번째 정타",2,18,(f,k)=>k=="정타" && f.Hits%3==0)
            { Explain="지목한 선수의 세 번째 정타마다 2G" },
        new("연막","반격","회피",6,18,(f,k)=>k=="회피")
            { Explain="지목한 선수가 공격을 피할 때마다 6G" },
        new("급소","연타","치명타",5,20,(f,k)=>k=="치명타")
            { Explain="지목한 선수의 치명타마다 5G" },
        new("사형 선고","처형","처치",10,22,(f,k)=>k=="처치")
            { Explain="지목한 선수가 상대를 처치할 때마다 10G" },
        new("반사경","반격","패링",10,18,(f,k)=>k=="패링")
            { Explain="상대의 공격을 패링할 때마다 10G" },
        new("배수진","역전","위기",4,20,(f,k)=>k is "정타" or "스킬" && f.Hp*100<=f.MaxHp*35)
            { Explain="체력 35% 이하일 때 정타·스킬마다 4G" },
        new("대역전","역전","역배 생존",60,24)
            { Rarity=2, Explain="배당 ×4 이상인 선수가 살아남으면 60G" },
        new("쌍날","연타","스무 번째 정타",15,20,(f,k)=>k=="정타" && f.Agility>=25 && f.Hits%20==0)
            { Explain="민첩 25 이상인 선수의 스무 번째 정타마다 15G" },
        new("공명","연타","스킬",4,20,(f,k)=>k=="스킬")
            { Explain="지목한 선수가 스킬을 쓸 때마다 4G" },
        new("추격자","처형","처치 후 정타",5,22,(f,k)=>k=="정타" && f.Kills>0)
            { Rarity=1, Explain="상대를 한 명 처치한 뒤부터 정타마다 5G" },
        new("나락의 손","나락","낙사",60,24,(f,k)=>k=="낙사")
            { Rarity=2, Explain="상대를 절벽 아래로 떨어뜨릴 때마다 60G" },
        new("병든 성배","독","상태이상",12,20,(f,k)=>k=="상태이상")
            { Explain="상대에게 상태이상을 걸 때마다 12G" },
        new("두 번째 심장","역전","패시브",20,20,(f,k)=>k=="패시브")
            { Explain="패시브나 직업 역전기가 발동하면 20G" },
        new("외줄타기","나락","벼랑 처치",25,22,(f,k)=>k=="처치" && Edge(f))
            { Rarity=1, Explain="경기장 바깥 20%에 선 채로 처치하면 25G" },
        new("곡예사","반격","회피 후 정타",8,24)
            { Rarity=1, Explain="회피 후 2초 안에 넣은 첫 정타에 8G" },
        new("카운터 잭팟","반격","반격",15,24)
            { Rarity=2, Explain="패링한 상대에게 첫 반격이 적중하면 15G" },
        new("독촉장","독","지속 피해",2,22)
            { Rarity=1, Explain="중독·화상으로 지속 피해를 줄 때마다 2G" },
        new("불장난","독","칼날 정타",2,16,(f,k)=>k=="정타" && (f.Fire || f.Coating>=0))
            { Explain="화염검이나 칼날 후원품을 든 지목 선수의 정타마다 2G" },
        new("배신의 값","처형","배신자 타격",5,18)
            { Explain="후원품을 가로챈 상대에게 넣은 정타마다 5G" },
        new("청부 살인","처형","1위 처치",80,26)
            { Rarity=2, Explain="그날 전투력 1위인 선수를 처치하면 80G" },
        new("동반 입상","역전","함께 생존",20,22,(f,k)=>k=="생존")
            { Rarity=2, Explain="지목 선수가 살아남으면 다른 생존자 1명당 20G" },
        new("유언장","처형","사망",0,26)
            { Rarity=2, Badge="30%", Explain="탈락 시 판 위의 돈 30% 회수. 레벨당 +10%p로 최대 60%. 5레벨부터 회수 시 판돈의 10%씩 추가" },
        new("마지막 숨","역전","패시브 후",5,24)
            { Rarity=1, Explain="패시브 발동 후 4초 동안 정타·스킬마다 5G" },
        // 23
        new("선취점","연타","첫 정타",12,22,(f,k)=>k=="선취점")
            { Rarity=1, Explain="경기 첫 정타를 내 선수가 넣으면 12G, 그 경기 다른 카드 수당 +1G" },
        new("불쏘시개","연타","배수",0,26)
            { Rarity=2, Badge="×+.5", Explain="정타 10번마다 그 경기 모든 카드 배수 +0.5" },
        new("숫돌","연타","다섯 번째 정타",1,22,(f,k)=>k=="정타" && f.Hits%5==0)
            { Rarity=1, Explain="다섯 번째 정타마다 1G. 한 경기 정타 30번마다 이 카드 수당이 영구히 +1G" },
        new("앵콜","연타","열광 중 정타",2,18)
            { Explain="관중이 열광하는 동안 정타마다 2G" },
        new("종이 한 장","반격","위기 회피",12,18,(f,k)=>k is "회피" or "패링" && f.Hp*100<=f.MaxHp*35)
            { Explain="체력 35% 이하에서 회피하거나 패링할 때마다 12G" },
        new("헛스윙","반격","스킬 흘리기",20,22)
            { Rarity=1, Explain="상대의 스킬을 회피하거나 패링하면 20G" },
        new("수금","반격","줍기",10,18,(f,k)=>k is "줍기" or "후원품" or "화염검" or "방패")
            { Explain="내 선수가 후원품·전리품·무기를 주울 때마다 10G" },
        new("장부 조작","반격","배수",0,26)
            { Rarity=2, Badge="왼쪽 ×2", Explain="바로 왼쪽 카드의 지급 ×2. 대신 경기마다 남은 빚 +3%" },
        new("암표상","반격","연계",0,22)
            { Rarity=1, Badge="티켓", Explain="3줄 이상 연계가 터진 경기마다 티켓 +1" },
        new("선혈","처형","퍼스트킬",30,22,(f,k)=>k=="퍼스트킬")
            { Rarity=1, Explain="내 선수가 그 경기 첫 처치를 따내면 30G" },
        new("연쇄 살인","처형","연속 처치",30,26,(f,k)=>k=="연속 처치")
            { Rarity=2, Explain="8초 안에 연속 처치하면 30G. 더블이면 그 경기 모든 카드 ×2, 트리플이면 ×4" },
        new("화약통","처형","처치",25,18)
            { Explain="처치마다 25G. 다섯 번 터지면 사라지고 티켓 2장을 돌려받는다" },
        new("거인 사냥","처형","강자 처치",35,22,(f,k)=>k=="거인 사냥")
            { Rarity=1, Explain="전투력 순위가 3계단 이상 높은 상대를 처치하면 35G" },
        new("벼랑 장사","나락","배수",0,26)
            { Rarity=2, Badge="벼랑 ×2", Explain="내 선수가 경기장 바깥 20%에 서 있는 동안 모든 카드 ×2" },
        new("외나무다리","나락","저주",0,22)
            { Rarity=1, Badge="×1.5", Explain="저주. 모든 카드 ×1.5, 대신 내 선수가 밀려나는 거리 1.5배. 분쇄도 맡기기도 안 된다" },
        new("생환","나락","벼랑 복귀",15,18)
            { Explain="바깥 10%까지 밀렸다가 3초 안에 안쪽으로 돌아오면 15G" },
        new("구경값","나락","남의 낙사",20,18)
            { Explain="누구든 절벽 아래로 떨어지면 20G" },
        new("동반 추락","나락","판 곱",0,26)
            { Rarity=2, Badge="판 ×+.5", Explain="내 선수가 낙사시킬 때마다 그 경기 판 위의 돈 전체에 ×+0.5" },
        new("칵테일","독","이중 상태이상",25,22)
            { Rarity=1, Explain="상대에게 상태이상 2종이 동시에 걸리면 25G, 그 뒤로 그 경기 모든 카드 ×2" },
        new("조의금","독","병사",18,18)
            { Explain="상태이상에 걸린 선수가 죽으면 누가 죽였든 18G" },
        new("임종","독","지속 피해 처치",50,22)
            { Rarity=1, Explain="내 선수의 중독·화상 피해로 상대가 죽으면 50G" },
        new("맹독 배양","독","배수",0,26)
            { Rarity=2, Badge="+5%", Explain="상태이상을 걸 때마다 모든 카드 수당 +5%. 최대 20회 누적. 강화하면 회당 배수가 커진다" },
        new("함정꾼","독","함정",8,18)
            { Explain="내가 던진 함정에 다른 선수가 걸릴 때마다 1명당 8G" },
        new("구사일생","역전","빈사 생존",50,22)
            { Rarity=1, Explain="체력 10% 이하까지 몰렸다가 살아남으면 50G" },
        new("난장판","역전","돌발 이변",20,18)
            { Explain="돌발 이변마다 20G · 베팅 선수가 맹수 처치 시 판돈의 150% 추가" },
        new("독식","역전","결승타",25,26)
            { Rarity=2, Explain="마지막 처치 시 25G · 단독 생존 시 판돈의 750% 추가" },
        new("밑바닥","역전","약자의 한 방",15,22)
            { Rarity=1, Explain="전투력 6~8위 선수를 지목했을 때 처치·패시브 발동마다 15G" },
        new("전광판","기록","점수판 배수",0,26)
            { Rarity=2, Badge="점수 ×", Explain="처치 1번마다 점수판 배수 +0.25. 최대 4회. 강화하면 처치당 배수가 커진다" },
        new("피의 영수증","기록","판 곱",0,26)
            { Rarity=2, Badge="판 ×", Explain="내 선수가 준 피해 100마다 판 위의 돈 전체에 ×+0.04" },
        new("왕좌","기록","딜왕",30,18)
            { Explain="점수판에서 내 선수가 준 피해 1위면 30G" },
        new("도살 면허","기록","킬왕",35,18)
            { Explain="점수판에서 내 선수가 단독 최다 처치면 35G" },
        new("조연상","기록","어시스트",6,18)
            { Explain="어시스트 1회당 6G · 도움왕이면 판돈의 150% 추가" },
        new("무임승차","기록","무혈 생존",60,22)
            { Rarity=1, Explain="처치 0에 생존자 중 준 피해가 가장 적으면 60G" },
        new("개근상","기록","점수판 배수",0,26)
            { Rarity=2, Badge="개근", Explain="연속 생존 1회마다 다음 경기 점수판 배수 +0.25. 최대 4회. 탈락하면 연속 기록 초기화" },
        new("훈장함","기록","칭호",10,22)
            { Rarity=1, Explain="내 선수가 점수판에서 받은 칭호 1개마다 10G" },
        new("부고","기록","사망",12,22)
            { Rarity=1, Explain="베팅 선수 사망 시 처치 1회당 12G 지급 · 첫 탈락이면 판돈의 150% 추가" },
        new("대필","기록","복제",0,22)
            { Rarity=1, Badge="한 번 더", Explain="바로 왼쪽 기록 카드가 점수판에서 한 번 더 지급된다. 배수 카드는 못 베낀다" },
        // 60: cards about the lender's collateral and selling cards back.
        new("잘린 손가락","역전","배수",0,22)
            { Rarity=1, Badge="손가락", Explain="잘린 손가락 1개마다 모든 카드 ×+0.25" },
        new("고물상","기록","카드 판매",0,18)
            { Badge="판매", Explain="다른 카드를 팔면 판매한 카드 레벨 × 고물상 레벨 × 15G 추가 지급" },
        new("담보 장부","역전","급전",0,22)
            { Rarity=1, Badge="급전", Explain="급전 수령액 ×(1 + 담보 장부 레벨). 추가 빚과 잘리는 손가락 수는 그대로" },
        // 63: growth cards. Their factors multiply on top of everything else and have no cap.
        new("눈덩이","연타","성장 배수",0,26)
            { Rarity=2, Badge="×성장", Explain="카드 지급이 발생할 때마다 다음 카드 수당 배수 +1. 다음 경기에는 ×1로 돌아온다" },
        new("대박 정산","기록","정산 곱",0,26)
            { Rarity=2, Badge="정산 ×2", Explain="이번 경기에 4줄 이상 연계가 한 번이라도 터지고 살아남으면 경기 카드 수익 전체 ×2. 레벨마다 +1" },
        new("연승 장부","역전","연속 생존",0,22)
            { Rarity=1, Badge="연승 ×", Explain="지목 선수가 살아남은 날이 이어질 때마다 카드 수당 ×+0.5씩 영구히 쌓인다. 지목 선수가 죽으면 ×1부터" },
        new("큰손","역전","보유금 절반 이상",0,24)
            { Rarity=1, Badge="×1.5", Explain="개전 전 보유금의 절반 이상을 걸면 특성 수당 ×1.5. 레벨마다 +0.25" },
        new("목숨값","처형","처치",0,20,(f,k)=>k=="처치")
            { Badge="판돈 10%", Explain="처치마다 판돈의 10%를 수당으로 받는다. 반올림해 최소 1G. 연계에 포함" },
        new("전 재산","역전","전액 베팅",0,26)
            { Rarity=2, Badge="연계 +2", Explain="보유금 전부를 걸면 최종 연계 배수 +2. 첫 수당부터 적용. 레벨마다 +1" },
        new("소심한 도박꾼","반격","최소 베팅",0,22)
            { Rarity=1, Badge="첫 ×3", Explain="최소 판돈을 걸면 첫 특성 수당 ×3. 동시에 터진 수당은 한 번에 적용. 레벨마다 +1" },
        // Series cards have their own IDs so old wallets, racks and replays keep their meaning.
        new("고통의 대가","반격","피격",2,18,(f,k)=>k=="피격"),
        new("강철의 육체","반격","피격 5회",3,22) { Rarity=1,Explain="피격 5회마다 3G와 이번 경기 힘 +2 (최대 +12)" },
        new("불굴","반격","패링",1,18),
        new("거인의 심장","반격","피격 증폭",0,26) { Rarity=2,Badge="+50%",Explain="힘 10당 피격 수당 +50%" },
        new("잔상","반격","회피",1,18),
        new("가속","연타","정타 5회",2,22) { Rarity=1,Explain="정타 5회마다 2G와 이번 경기 민첩 +1 (최대 +12)" },
        new("그림자","연타","치명타",1,22) { Rarity=1 },
        new("광란","연타","수당 복제",0,26) { Rarity=2,Badge="10%",Explain="민첩 10당 10% 확률로 한 행동의 수당을 한 번 더 지급" },
        new("마력 중독","연타","스킬",1,22) { Rarity=1,Explain="스킬마다 1G와 이번 경기 지능 +2 (최대 +12)" },
        new("비전 복제","연타","스킬 복제",0,22) { Rarity=1,Badge="30%",Explain="30% 확률로 스킬 수당을 한 번 더 지급" },
        new("금지된 지식","독","상태이상",1,18),
        new("대마법사","연타","스킬 증폭",0,26) { Rarity=2,Badge="+50%",Explain="지능 10당 스킬 수당 +50%" },
        new("마력검","연타","정타 3회",1,18),
        new("유연한 방패","반격","패링",1,22) { Rarity=1 },
        new("흘려치기","반격","회피",1,22) { Rarity=1 },
        new("섬광","연타","치명타",1,18),
        new("마탄","연타","스킬",1,18),
        new("피의 주문","반격","피격 3회",1,18),
        new("살점 제물","반격","스킬",1,22) { Rarity=1 },
        new("룬 방패","반격","패링",1,18),
        new("안개 걸음","반격","스킬",1,22) { Rarity=1 }
    };
    // Preserve classic card prices and text for pre-series runs.
    static readonly Trait[] SeriesTraits=CreateSeriesTraits();
    static Trait[] CreateSeriesTraits()
    {
        var cards=(Trait[])Traits.Clone();
        void Wage(int id,int gold,string trigger) =>
            cards[id]=cards[id] with {Gain=gold,Badge=gold+"G",Explain=trigger+" "+gold+"G"};
        Wage(Smoke,6,"실제 회피 2회마다");
        Wage(Mirror,9,"패링할 때마다");
        Wage(Grail,10,"상태이상을 걸 때마다");
        Wage(Acrobat,6,"회피 후 2초 안에 넣은 첫 정타에");
        Wage(CounterJackpot,10,"패링한 상대에게 첫 반격 적중 시");
        cards[HeadPrice]=cards[HeadPrice] with {Badge="판돈 ×1.6",Explain="처치마다 판돈의 1.6배를 반올림해 지급"};
        cards[Plunge]=cards[Plunge] with {Badge="+65%",Explain="직접 낙사시킬 때마다 판 전체 배수 +0.65"};
        cards[Kindling]=cards[Kindling] with {Badge="+10%",Explain="정타 10회마다 카드 수당 +10% · 최대 +25%"};
        cards[Culture]=cards[Culture] with {Badge="+2%",Explain="상태이상마다 카드 수당 +2% · 최대 +20%"};
        cards[Snowball]=cards[Snowball] with {Badge="+1%",Explain="수당 지급마다 다음 수당 +1% · 경기당 최대 +25%"};
        cards[Streak]=cards[Streak] with {Badge="+10%",Explain="연속 생존마다 수당 +10% · 최대 +25% · 탈락 시 초기화"};
        cards[Heart]=cards[Heart] with {Badge="+10%",Explain="힘 10당 피격 수당 +10% · 최대 +25%"};
        cards[Archmage]=cards[Archmage] with {Badge="+10%",Explain="지능 10당 스킬 수당 +10% · 최대 +25%"};
        return cards;
    }
    internal static Trait SeriesTrait(int id)=>SeriesTraits[id];
    internal Trait CardSpec(int id)=>Series?SeriesTraits[id]:Traits[id];

    // Combat events a card can listen to. Used to name payments in the HUD.
    public static readonly string[] Keys = {"정타","회피","처치","패링","스킬","도움","낙사","상태이상","패시브"};
    // Sponsor goods. IDs are part of the saved contract and of recorded pickups.
    // Mode: 0 the nearest fighter picks it up, 1 a trap that waits on the stone
    // for the first to step on it, 2 bursts over everyone in Radius on landing,
    // 3 strikes only the one nearest to where it lands.
    public static readonly string[] Items =
    {
        "회복약","화염검","철방패","독 칼날","서리 칼날","번개 칼날","신속의 물약","광전사의 술","연막 구슬","막기 장갑",
        "곰덫","부식 산 항아리","기름 단지","섬광탄","저주 인형","그물","모래 주머니",
        "도전자의 깃발","왕관","현상금 벽보","밧줄 갈고리","도박 주사위","맹수 우리 열쇠","가시 레버","보급 호각","돌풍 부채","꽃다발",
        "그림자 천","금 간 성표","부러진 창날","잠금쇠","쌍고리","꺾인 검자루","심장","유리 눈"
    };
    public static readonly string[] ItemInfo =
    {
        "최대 체력의 45% 회복","이번 경기 공격력 +40%, 화상 누적","이번 경기 방어력 +35%",
        "이번 경기 무기에 중독 누적","이번 경기 무기에 동상 누적 (민첩 감소)","이번 경기 무기에 감전 누적 (기절·시전 끊기)",
        "8초간 민첩 +10","이번 경기 민첩 +9, 방어력 −15","5초 안에 받는 첫 공격을 반드시 회피","이번 경기 힘 +10",
        "바닥에 깔린 덫. 처음 밟은 선수 2.5초 묶임","반경 2m 모두 6초간 방어력 −20 (부식)","반경 2.4m 7초간 미끄러짐: 밀치기 거리 1.8배, 낭떠러지 조심 둔해짐",
        "반경 2.2m 모두 1.2초 기절, 시전 끊기","가장 가까운 한 명 8초간 받는 피해 +30%","반경 1.7m 모두 3초간 이동 불가","반경 2.2m 모두 4초간 공격 40% 빗나감",
        "주운 선수에게 12초간 모두가 달려든다. 그동안 힘·민첩 +10","받는 피해 −15%. 쓴 선수를 처치한 자가 물려받는다",
        "가장 가까운 한 명에게 현상금. 가까운 셋이 10초간 그 선수에게 달려든다","가장 가까운 한 명을 가장자리 쪽으로 4m 끌어당긴다",
        "가장 가까운 한 명에게 무작위: 회복 30% · 공격 +30% · 기절 2초 · 중독","맹수 한 마리를 지금 풀어 놓는다",
        "반경 3.3m 모두 최대 체력 15% 피해와 경직","무기 2자루와 전리품 주머니 2개가 떨어진다","반경 3.5m 모두 가장자리 쪽으로 2.2m 밀려난다",
        "관중 열기 +80",
        "적의 뒤로 이동한다. 설 곳이 없다면 한 번 회피","4초 내 치명상을 한 번 체력 1로 버틴다. 낙사 제외",
        "현재 적의 뒤까지 꿰뚫는 관통 찌르기 1회","가까운 후원품 하나를 당긴다. 함정과 유품 제외",
        "다음 기본 공격에 피해 50%의 추가타 1회","다음 기본 공격에 전방 검기 1회 추가",
        "4초간 민첩 +12 · 방어력 −20%","다음 주문을 절반의 위력으로 한 번 더 시전"
    };
    // Sponsor items are consumables and cost gold.
    public static readonly int[] ItemPrice = {9,14,16,12,12,15,11,13,10,13,10,12,11,14,14,10,12,13,18,12,13,8,20,14,16,15,12,0,0,0,0,0,0,0,0};
    public static readonly int[] ItemMode = {0,0,0,0,0,0,0,0,0,0,1,2,2,2,3,2,2,0,0,3,3,3,3,2,3,2,3,0,0,0,0,0,0,0,0};
    public static readonly float[] ItemRadius = {0,0,0,0,0,0,0,0,0,0,.95f,2,2.4f,2.2f,1.8f,1.7f,2.2f,0,0,40,2.6f,2.6f,40,3.3f,40,3.5f,40,0,0,0,0,0,0,0,0};
    public static bool Hostile(int item) => item>=0 && item<ItemMode.Length && ItemMode[item]!=0;
    // Gold prices climb more slowly than the contract's debt.
    public static readonly float[] PriceStep={1,1.3f,1.6f,2,2.4f,2.8f};
    public int StagePrice(int basePrice) => Math.Max(1,(int)Math.Round(basePrice*PriceStep[Math.Clamp(Round,0,PriceStep.Length-1)]));
    bool usedFreeItem;
    public bool FreeItem=>Has(Perk.Regular) && !usedFreeItem;
    public bool FreeCard { get; private set; }
    public int ItemCost(int i)
    {
        if(FreeItem)return 0;
        int p=StagePrice(ItemPrice[i]);
        if(Has(Perk.Regular))p=(p*7+9)/10;
        return Paper==Forgery.Smuggler?(p*3+1)/2:p;
    }
    // Goods carried into a match: one of each kind, one per slot. Two slots
    // to begin with; renewal notes add up to two more. One hotkey per slot.
    public const int BaseItemSlots=2, MaxItemSlots=4;
    public int ItemBonus { get; private set; }
    public int ItemCap => BaseItemSlots+ItemBonus;
    public int ItemKindsHeld => Inventory.Count(n=>n>0);
    // A throw empties its own slot. Keep every other hotkey in place until
    // the next match, including when reloading while a projectile is flying.
    int[] openingItems;
    int[] HeldItems()=>Enumerable.Range(0,Inventory.Length).Where(i=>Inventory[i]>0).ToArray();
    public int PouchSlots=>Math.Min(6,Math.Max(ItemCap,Phase==Phase.Fight?openingItems.Length:ItemKindsHeld));
    public int ItemSlot(int slot)
    {
        if(Phase==Phase.Fight)
        {
            if((uint)slot>=(uint)openingItems.Length)return -1;
            int item=openingItems[slot];
            return Inventory[item]>0?item:-1;
        }
        for(int i=0;i<Inventory.Length;i++) if(Inventory[i]>0 && slot--==0) return i;
        return -1;
    }
    // Keep one way to move or pin fighters on every shelf.
    public int[] ItemStock
    {
        get
        {
            var rng=new Random(unchecked(seed ^ (Match.Day*0x2c1b3c6d) ^ (Round*0x297a2d39) ^ 0x5f356495));
            var gifts=Enumerable.Range(0,RelicStart).Where(i=>!Hostile(i)).ToArray();
            int[] traps={10,12,15,20,25}; // trap, oil, net, hook, gust
            int a=gifts[rng.Next(gifts.Length)], b=traps[rng.Next(traps.Length)], c;
            do c=rng.Next(RelicStart); while(c==a || c==b);
            return new[]{a,b,c};
        }
    }
    // Each contract opens with a cash loan. The debt is that loan plus the lender's cut.
    public static readonly int[] Loans = {80,100,150,250,500,900};
    public static readonly int[] Debts = {95,220,750,2800,6000,12000};
    public static readonly int[] SeriesDebts = {95,880,3_000,48_000,190_000,700_000,2_450_000,8_500_000};
    public const int FirstTarget=5;
    public int ContractCount {get;private set;}=Debts.Length;
    public bool FinalContract=>Round==ContractCount-1;
    public int NextTarget=>Series?Math.Min(ContractCount+1,SeriesDebts.Length):ContractCount;
    public const int MaxCards=5, StakeStep=5, MinStake=5, OpeningStake=20;
    // The save format stores levels as positive integers. No gameplay cap.
    public const int MaxCardLevel=int.MaxValue;
    // A broke player is handed an emergency advance before the next match.
    // The emergency advance scales with the contract: a tenth of its debt
    // (20G at least, rounded to 5G), booked at half again as much.
    public const int RushFloor=20, RushShare=10, BaseShare=25;
    public int RushGold => Math.Max(RushFloor,(int)Math.Min(int.MaxValue/4,((long)Principal*RushShare+250)/500*5));
    public int RushCost => Up((long)RushGold*3/2,StakeStep);

    public readonly int[] Inventory = new int[Items.Length];
    public readonly List<int> Cards = new();
    public readonly List<int> CardLevels = new();
    // At most one fighter. Kept as a list so callers can test membership.
    public readonly List<Fighter> Bets = new();
    public readonly int[] Sale = {-1,-1,-1};
    public readonly Battle Match;
    public Phase Phase { get; private set; }
    public int Gold { get; private set; }
    // Tickets buy growth: cards, their levels, rerolls, shredding and a redraw
    // of the notes. Gold goes on the wager, to the lender and on consumables
    // (sponsor items and black-market goods). Tickets are earned by paying
    // early and when the pick survives.
    public const int StartTickets=2, EarlyTickets=1, RoundTickets=1, TicketGold=10;
    public int Tickets { get; private set; } = StartTickets;
    // Tickets gained and why, for the screen.
    public Action<int,string> OnTickets;
    void GainTickets(int n,string why)
    {
        if(n<=0) return;
        Tickets=(int)Math.Min(int.MaxValue,(long)Tickets+n);
        OnTickets?.Invoke(n,why);
    }

    public int Actions { get; private set; }
    public int Survival { get; private set; }
    // Card money of the running match. It is banked if the pick survives and
    // lost with the stake if it dies.
    public int Pot { get; private set; }
    // The pot that died with today's pick.
    public int Forfeit { get; private set; }
    public Action<int> OnForfeit, OnBank;
    // Gold put on the pick. While betting it follows the limit and the balance;
    // it leaves the balance when the match starts and is held fixed from then on.
    int stakeHeld;
    public int Stake { get => Phase==Phase.Betting ? Limit(stakeHeld) : stakeHeld; private set => stakeHeld=value; }
    // The most a wager may be, as a share of this contract's original debt.
    // A new run allows a quarter; renewal notes open half, then the whole balance.
    public static readonly int[] StakeShares = {50,75,100};
    public int StakeCap { get; private set; }
    // Kept for saves from the share-of-balance rule; no longer used.
    public int StakeLevel { get; private set; }
    public bool AllIn => StakeCap>=StakeShares.Length-1 || Has(Perk.AllInPermit);
    // The house table also caps a wager against this pact's debt, so a swollen
    // purse cannot stake a fortune on one longshot. Notes raise both together.
    public static readonly int[] TableShares = {150,200,300};
    public const int FloorOfPurse=10;
    static int Down(long gold,int step) => (int)Math.Min(int.MaxValue/2,gold/step*step);
    static int Up(long gold,int step) => (int)Math.Min(int.MaxValue/2,(gold+step-1)/step*step);
    public int TableCap => Has(Perk.AllInPermit)?int.MaxValue:Up((long)Principal*TableShares[StakeCap]/100,StakeStep);
    // The least a wager may be: 5G or a tenth of the purse, so a rich player
    // cannot sit a match out on pocket change, and never more than the purse.
    public int StakeFloor => Series ? Math.Min(Gold,MinStake) : Math.Min(Gold,Math.Max(MinStake,Down((long)Gold*FloorOfPurse/100,StakeStep)));
    // A quarter of this contract's debt may always be staked, so a thin purse
    // can still swing for what it owes instead of creeping by halves.
    public int BaseLimit => (int)Math.Min(int.MaxValue/2,(long)Principal*BaseShare/100);
    int PurseLimit => AllIn ? Gold : Down((long)Gold*StakeShares[StakeCap]/100,StakeStep);
    public int StakeLimit => Series ? Math.Min(Gold,AllIn?Gold:DefaultStake*(StakeCap==0?2:3)) : Math.Max(StakeFloor,Math.Min(Gold,Math.Min(TableCap,Math.Max(PurseLimit,BaseLimit))));
    public bool TableBound => StakeLimit<Gold && StakeLimit==TableCap;
    public bool BaseBound => StakeLimit<Gold && !TableBound && StakeLimit==BaseLimit && BaseLimit>PurseLimit;
    // Coarser steps for bigger wagers, about twenty clicks from floor to limit.
    public int StakeStepNow => Series && !AllIn ? DefaultStake/4 : StakeLimit<=100?5:StakeLimit<=300?10:StakeLimit<=800?25:50;
    // Emergency advances taken in this contract, and whether one opened today.
    public int Rush { get; private set; }
    // Fingers cut off by the lender over the whole run. Throws lose the far half of the guide.
    public const int MaxFingers=9;
    public int Fingers { get; private set; }
    int rushReceived;
    int RushQuote => (int)Math.Min(int.MaxValue,(long)RushGold*(1L+LevelOf(Collateral)));
    public int RushPaid => Rushed?rushReceived:RushQuote;
    public bool Rushed { get; private set; }
    public int RushDebt => Rush*RushCost;
    public int Due { get; private set; } = Debts[0];
    public int Deadline { get; private set; } = 3;
    // Battle.Day is the serial number used by deterministic replay and network orders.
    // Only the last bout of a calendar day opens the cellar.
    public bool Series {get;private set;}
    public int CalendarDay {get;private set;}=1;
    public int Bout {get;private set;}=1;
    public int BoutsToday {get;private set;}=1;
    public bool MoreBouts=>Bout<BoutsToday;
    public int Remaining => Deadline - CalendarDay;
    static readonly int[] Units={1,2,4,6,8,12,16,24};
    public int DefaultStake=>OpeningStake*Units[Round];
    public const int DailyBouts=2;
    public string FixtureList=>string.Join(" · ",Enumerable.Range(0,Remaining+1)
        .Select(i=>i==0?$"오늘 {BoutsToday}경기":$"{CalendarDay+i}일 {(Series?DailyBouts:1)}경기"));
    int singleDays;
    internal void UpgradeSolo(int target)
    {
        if(Series || SharedCalendar || Phase!=Phase.Betting)return;
        singleDays=CalendarDay-1;
        seriesPrincipal=Principal;
        Series=true;
        ContractCount=Math.Max(Round+1,target);
        BoutsToday=DailyBouts;
        Stake=DefaultStake;
        DrawAgreement();
    }
    public Run BeginSeries(int target=FirstTarget)
    {
        if(Phase!=Phase.Betting || Match.Day!=1)throw new InvalidOperationException();
        if(target<FirstTarget || target>SeriesDebts.Length)throw new ArgumentOutOfRangeException(nameof(target));
        ContractCount=target;
        Series=true;
        DrawAgreement();
        BoutsToday=DailyBouts;
        Stake=DefaultStake;
        return this;
    }
    public int Selection { get; private set; } = -1;
    public bool DeadlinePassed => Phase==Phase.Shop && Remaining==0 && Due>0;
    public int Reroll { get; private set; }
    public Action<Fighter,Fighter,string,int> OnEvent;
    public Action<Payment> OnPayment;
    readonly int seed;
    public Run(int seed) : this(seed,new Battle(seed))
    {
        Gold=Loan;
        Stake=OpeningStake;
    }
    Run(int seed,Battle battle)
    {
        Match = battle;
        Match.OnEvent = ActionEvent;
        Match.OnDelivery += RememberDelivery;
        Match.OnHazard = Incident;
        Match.OnBeast = BeastEvent;
        this.seed = seed;
        DrawAgreement();
    }

    public Fighter Pick => Bets.Count>0 ? Bets[0] : null;
    static int LoanAt(int round)=>round switch {6=>1800,7=>3600,_=>Loans[round]};
    public int Loan => LoanAt(Round);
    public int TotalStake => Stake;
    // Variable bonuses keep their original tuning at the opening 20G wager.
    static int ScaleAward(int units,int stake)=>(int)Math.Min(int.MaxValue,((long)units*stake+OpeningStake/2)/OpeningStake);
    public int ScaledGold(int units)=>Series
        ? (int)Math.Min(int.MaxValue,((long)units*TotalStake+OpeningStake-1)/OpeningStake)
        : ScaleAward(units,TotalStake);
    int Limit(int stake) => Math.Max(Math.Min(stake,StakeLimit),StakeFloor);
    // Odds in quarters by chip value 5..18, about 90% of the fair price measured
    // over 1,500 seeds. Two survivors instead of three make every pick longer.
    static readonly int[][] OddsTable =
    {
        new[] {6,7,7,8,8,9,11,13,16,24,36,48,60,80},
        new[] {9,9,10,11,12,13,15,22,32,44,56,72,88,100}
    };
    public const int UpsetOdds=16;
    // The price is three factors multiplied: the survival price measured by simulation
    // (Battle.Price), the power rank shown on the board, and how few walk out today.
    public static readonly float[] RankBoost={1,1,1.05f,1.1f,1.2f,1.35f,1.5f,1.7f};
    public float RankMul(Fighter f) => RankBoost[Math.Clamp(Match.PowerRank(f),1,RankBoost.Length)-1];
    // Survivors 1..4: the fewer, the larger every price.
    public static readonly float[] GoalBoost={2,1.6f,1.25f,1};
    // Saves from before the fixed quote used the final cutoff when paying out.
    // Only preserve that old price on a result that has already been paid.
    int PricedGoal => settledOdds==0 && Phase is Phase.Result or Phase.Shop ? Match.Goal : Match.OpeningGoal;
    public float GoalMul => GoalBoost[Math.Clamp(PricedGoal,1,GoalBoost.Length)-1];
    public int SurvivalOdds(Fighter f) => f.OddsQ>0 ? f.OddsQ : OddsTable[PricedGoal>=3?0:1][Math.Clamp(f.Chip,5,18)-5];
    // Quarter units. Rows are the announced survivor count (4 down to 1);
    // columns are the same power ranks shown in the arena, including ties.
    static readonly int[,] RankBook={
        { 5, 6, 7, 8,10,12,14, 16},
        { 6, 7, 9,12,15,16,18, 25},
        { 7,10,14,16,20,25,30, 42},
        { 9,16,25,38,48,58,80,140}
    };
    public static int RankQuote(int goal,int rank)=>RankBook[4-goal,rank-1];
    // A public drink explicitly changes the cutoff without changing the market.
    public int QuoteGoal=>Phase==Phase.Betting && !gatePrepared && !BottleClosed
        ? ContractGate.Goal : Math.Clamp(Match.Goal-GoalShift,1,4);
    public const int MaxOdds=80;
    bool formerMarket;
    public int BaseOdds(Fighter f)
    {
        if(Series && !formerMarket)return RankQuote(QuoteGoal,Match.PowerRank(f));
        // Classic saves and a fight already locked in the previous version.
        int price=Math.Min(MaxOdds,(int)Math.Round(SurvivalOdds(f)*RankMul(f)*GoalMul));
        return Series ? (price*175+50)/100 : price;
    }
    // The rigged scale adds half; the lender's doubled wager multiplies the total by two.
    // Doubling and the leash expire as soon as a fight pays. Keep the actual
    // price for the result, including the inverse calculation in BankedPot.
    int settledOdds;
    public int OddsQuarters(Fighter f) => f==Pick && settledOdds>0 ? settledOdds
        : MatchOdds(f,(int)Math.Min(4000,(long)BaseOdds(f)*(Rigged?3:2)/2*(Doubled?2:1)*(Sworn(Oath.LongShot)?3:2)/2*(Leashed?3:1)));
    public static string FormatOdds(int quarters) =>
        "×"+(quarters/4)+(quarters%4==0?"":quarters%4==2?".5":quarters%4==1?".25":".75");
    // The odds come last: the stake and everything the cards piled on the table
    // are multiplied together when the pick walks out alive.
    public int SurvivalReturn(Fighter f) => f==Pick && Phase is Phase.Result or Phase.Shop && Survival>0 ? Survival
        : (int)Math.Min(int.MaxValue,SurvivalGold((long)TotalStake+(f==Pick && Phase==Phase.Fight?Pot:0),OddsQuarters(f)));
    // The pot that went into today's survival payout, read back from it.
    public int BankedPot => Pick is {Alive:true} p && Survival>0 && Phase is Phase.Result or Phase.Shop
        ? payout?.Banked ?? Math.Max(0,(int)(((long)Survival*4+OddsQuarters(p)-1)/OddsQuarters(p))-TotalStake) : 0;

    public void Bet(Fighter f)
    {
        if (Phase!=Phase.Betting || !Match.Fighters.Contains(f) || !f.Alive || BetBlock(f)!=null) return;
        Bets.Clear();
        Bets.Add(f);
    }
    public void Undo(int index=0)
    {
        if (Phase==Phase.Betting && index>=0 && index<Bets.Count) Bets.RemoveAt(index);
    }
    public bool SetStake(int amount)
    {
        if (Phase!=Phase.Betting) return false;
        int next=Limit(amount);
        if (next==Stake) return false;
        Stake=next;
        return true;
    }
    public bool RaiseStake(int delta) => SetStake((int)Math.Clamp((long)Stake+delta,0,int.MaxValue));
    public void Start()
    {
        if (Phase!=Phase.Betting || Bets.Count==0 || !CanStartStake) return;
        Stake=Limit(Stake);
        OpenPayout();
        Memo[Snowball]=0;
        if(OpeningChoice) { Inventory[FirstGift]=1; GiftOnLoan=true; }
        openingItems=HeldItems();
        Rushed=false;
        Gold-=Stake+InsuranceFee;
        Reserve=Gold;
        hype=Trumpet?HornStart:0;
        hypeTick=FrenzyUntil=0;
        Match.Bless(Pick,LuckFor(Pick));
        OpenGate(Pick);
        if(Series && SharedCalendar && Match.Outbox!=null && GrowthMessage() is >0 and var order)Match.Outbox(Pick.Kind,order);
        BoardTitles=0;
        Phase=Phase.Fight;
        if(SignedTo(Pick))SignedPicks++;
        ApplyKeepsake(Pick);
    }
    public void Step(float dt)
    {
        if(Phase!=Phase.Fight) return;
        Match.Step(dt);
        Lean();
        if(!Match.Done) return;
        var pick=Pick;
        MissDelivery(DeliveryItem);
        settledOdds=pick==null?0:OddsQuarters(pick);
        Phase=Phase.Result;
        if(pick!=null && pick.Alive)
        {
            // Cards, titles and the pot multiplier fill the table first; then the
            // stake and the whole table are paid at the odds in one line.
            SurvivalCards(pick);
            Scoreboard(pick);
            SettleCardExtras(pick);
            int banked=Pot;
            if(Series)payout.Banked=banked;
            Pot=0;
            int before=Survival;
            Pay(pick,"생존",(int)Math.Min(int.MaxValue,(long)TotalStake+banked),0,quarters:OddsQuarters(pick),pot:banked);
            if(Survival>before) OnBank?.Invoke(Survival-before);
            // Survival itself gives no tickets; only the clause that says so does.
            if(Has(Perk.Patron) && PactMatches==PactDeaths) GainTickets(2,"단골 진열 · 첫 생존");
        }
        AfterMatch(pick);
        SettleBottle(pick);
        SettleSide(pick);
        if(GiftOnLoan)
        {
            Inventory[FirstGift]=0;
            GiftOnLoan=false;
        }
        if(Signed>=0 && !Match.Fighters.Any(f=>SignedTo(f) && f.Alive))
        {
            Signed=-1;
            SignedName=null;
            SignedPicks=0;
        }
        PactMatches++;
        SettleDeals(pick);
        RememberDead();
    }
    public void OpenShop()
    {
        if(Phase!=Phase.Result) return;
        if(MoreBouts){NextMatch();return;}
        if(Due==0 && FinalContract){Phase=Phase.Won;return;}
        Phase=Phase.Shop;
        FreeCard=Has(Perk.Undertaker) && Pick is {Alive:false};
        Reroll=5;
        Restock();
        RestockGoods();
        OfferSides();
    }
    void Restock()
    {
        // Returning to the same machine cannot change its stock. Only a paid
        // reroll or the next day changes the offer, independently of combat.
        int draw=Reroll;
        var shop = new Random(unchecked(seed ^ (Match.Day*0x361962e9) ^ (draw*0x712d219)));
        var pool=Catalogue.Where(i=>LevelOf(i)<MaxCardLevel && !Banned.Contains(i)).ToList();
        bool opening=CalendarDay==1 && draw==5;
        SuggestedCard=opening ? -1 : SuggestPartner(shop,pool);
        // Each place on the shelf first draws a grade, then a card of that
        // grade. Rare cards come more often in later pacts.
        for(int i=0;i<Sale.Length;i++)
        {
            Sale[i]=-1;
            if(pool.Count==0) continue;
            if(i==0 && SuggestedCard>=0)
            {
                Sale[i]=SuggestedCard;
                pool.Remove(SuggestedCard);
                continue;
            }
            int tier=Math.Min(Round,RareOdds.Length-1);
            int roll=shop.Next(100), rare=RareOdds[tier], fine=FineOdds[tier];
            int grade=roll<rare ? 2 : roll<rare+fine ? 1 : 0;
            var kin=pool;
            // Fall to the nearest grade that still has a card.
            var shelf=kin.Where(c=>Traits[c].Rarity==grade).ToList();
            for(int d=1;shelf.Count==0 && d<=2;d++)
                shelf=kin.Where(c=>Math.Abs(Traits[c].Rarity-grade)==d).ToList();
            if(shelf.Count==0) shelf=kin;
            Sale[i]=ChooseFromGrade(shop,shelf);
            pool.Remove(Sale[i]);
        }
        starterShelf=opening && DrawStarters(shop);
        if(opening && Wallet>=0 && !Sale.Contains(Wallet))Sale[2]=Wallet;
        Selection=-1;
    }
    // Chance in a hundred of a rare and of a fine card per shelf place, by pact.
    public static readonly int[] RareOdds={8,12,16,20,22,24}, FineOdds={30,33,36,38,39,40};
    public int ShuffleCost => Has(Perk.Patron) && Reroll==5 ? 0 : ShufflePrice;
    public bool Shuffle()
    {
        if(!Spend(ShuffleCost,gold:true)) return false;
        Reroll+=5;
        Restock();
        return true;
    }
    public int LevelOf(int id)
    {
        int i=Cards.IndexOf(id);
        return i<0 ? 0 : CardLevels[i];
    }
    // Tickets: rare cards 4, the dearer common cards 3, the rest 2.
    public bool OpeningDiscount(int id)=>Series && CalendarDay==1 && id is (Abyss or Narrow) && !Cards.Contains(id);
    public int CardPrice(int id) => FreeCard?0:OpeningDiscount(id)?StartTickets:2+Traits[id].Rarity;
    public bool BuyItem(int i,bool credit=false)
    {
        if(i<0 || i>=RelicStart || Inventory[i]>0 || ItemKindsHeld>=ItemCap ||
           !Spend(ItemCost(i),credit,gold:true)) return false;
        Inventory[i]++;
        if(FreeItem)usedFreeItem=true;
        return true;
    }
    // A full rack first asks which card to replace, unless the card is owned.
    public bool NeedsExchange(int slot) => slot>=0 && slot<Sale.Length && Sale[slot]>=0 &&
        Cards.Count>=CardCap && !Cards.Contains(Sale[slot]);
    public bool BuyTrait(int slot,bool credit=false)
    {
        if(slot<0 || slot>=Sale.Length || Sale[slot]<0 || !CanSpend(CardPrice(Sale[slot]),credit)) return false;
        if(LevelOf(Sale[slot])>=MaxCardLevel) return false;
        if(NeedsExchange(slot)) { Selection=Selection==slot?-1:slot; return true; }
        return Install(slot,-1,credit);
    }
    public void Cancel()=>Selection=-1;
    public bool Replace(int index,bool credit=false)
    {
        if(Selection<0 || index<0 || index>=Cards.Count) return false;
        return Install(Selection,index,credit);
    }
    bool Install(int slot, int index,bool credit)
    {
        int id=Sale[slot];
        if(id<0 || !Spend(CardPrice(id),credit)) return false;
        FreeCard=false;
        Grant(id,index);
        if(StarterOffer(slot)) FirstPurchase=new(id,slot);
        Sale[slot]=-1;
        Cancel();
        return true;
    }
    bool RaiseCard(int slot)
    {
        if(CardLevels[slot]>=MaxCardLevel)return false;
        CardLevels[slot]++;
        return true;
    }
    // Owned cards level up in place. A new card fills a free slot or the given one.
    void Grant(int id,int index)
    {
        int owned=Cards.IndexOf(id);
        if(owned>=0) { RaiseCard(owned); return; }
        if(index<0) { Cards.Add(id); CardLevels.Add(1); Brands.Add(-1); }
        else
        {
            UnbindCard(Cards[index]);
            Memo[Cards[index]]=0;
            ResetTraining(Cards[index]);
            if(SealCard==Cards[index]) SealCard=-1;
            Cards[index]=id; CardLevels[index]=1; Brands[index]=-1;
        }
    }
    public bool Repay()
    {
        if(Phase!=Phase.Shop || Gold==0 || Due==0) return false;
        int payment=Math.Min(Gold,Due);
        Gold-=payment; Due-=payment;
        if(Due==0 && FinalContract) Phase=Phase.Won;
        return true;
    }
    public void Advance()
    {
        if(Phase!=Phase.Shop) return;
        if(Remaining==0)
        {
            if(Due>Gold) Phase=Phase.Lost;
            return;
        }
        NextMatch();
    }
    // Record what was actually paid before the ledger can gain a level.
    void TakeRush()
    {
        Rushed=true;
        rushReceived=Math.Min(int.MaxValue-Gold,RushQuote);
        Gold+=rushReceived;
        Due+=RushCost;
        Rush++;
        Fingers=Math.Min(MaxFingers,Fingers+1);
        if(Cards.Contains(Collateral))TrainCard(Collateral);
    }
    // Proof only: an advance and its finger without playing down to an empty purse.
    internal void ForceRush()=>TakeRush();
    void NextMatch()
    {
        if(MoreBouts)Bout++;
        else {CalendarDay++;Bout=1;BoutsToday=Series?DailyBouts:1;}
        Match.PlanDay(PendingRoyal,FreedKind,BribeKind,BribeTarget,CoercedKind);
        Match.NextDay();
        StartSideDay();
        if(Bout==1)DailyParcel();
        Bets.Clear();
        Array.Clear(wagers);
        growthSeats.Clear();
        usedFreeItem=FreeCard=false;
        DeliveryItem=-1;DeliveryResult=0;
        openingItems=null;
        ResetPayout();
        formerMarket=false;
        Survival=Actions=Pot=Forfeit=settledOdds=0;
        // Nobody sits out a match. The lender covers an empty purse at his price.
        if(Gold<MinStake) TakeRush();
        else Rushed=false;
        // A previous maximum or all-in is never carried into the next series bet.
        Stake=Series?DefaultStake:Limit(Stake);
        ClearDay();
        Selection=-1;
        Phase=Phase.Betting;
    }
}

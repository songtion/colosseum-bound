using System;
using System.Collections.Generic;
using System.Linq;

// One-shot goods used outside a match, and the two ways to thin and reshape cards.
public sealed partial class Run
{
    // Card: needs a card of the rack. Anytime: also usable in the cellar.
    public record Good(string Name,int Price,string Detail,bool Card=false,bool Anytime=false);
    // IDs are part of the saved contract.
    public const int Scale=0, Tipoff=1, Books=2, Policy=3, TwinSeal=4, Gilding=5, Bundle=6, Horn=7, Brand=8, Rabbit=9;
    public static readonly Good[] Goods =
    {
        new("뇌물주",25,"오늘 지목 선수의 배당 ×1.5"),
        new("예언주",12,"지금 지목대로라면 오늘 가장 먼저 쓰러질 선수를 알려 준다"),
        new("배짱주",18,"오늘 전투 중 카드 수당 ×+0.5"),
        new("보험 증서",0,"개전 전 판돈 25% 올림 지불 · 탈락 시 낸 보험료 + 판돈 25% 내림 반환"),
        new("쌍둥이 인장",22,"오늘 고른 카드 1장의 수당 ×2",Card:true),
        new("금박 도장",32,"고른 카드 1장의 레벨 +1",Card:true,Anytime:true),
        new("장물 꾸러미",16,"무작위 새 카드 1장 · 빈 칸 필요",Anytime:true),
        new("앵콜주",14,"오늘 관중 열기가 절반에서 시작하고 열광이 3초 더 간다"),
        new("낙인 인두",34,"카드 1장의 태그를 다른 내 카드의 태그로 바꾼다 · 카드당 한 번",Card:true,Anytime:true),
        new("행운주",14,"오늘 지목 선수의 이변 수치 +10 · 힘·민첩·지능 +5"),
        new("선혈주",16,"베팅 선수 첫 처치 시 판돈의 225% 추가 후 열광 · 선혈 현상금 보유 시 총 375%"),
        new("폭탄주",20,"생존 1명 감소 · 배당 유지 · 적중 시 보너스와 병값 수령"),
        new("화해주",20,"생존 1명 추가 · 배당 유지 · 추가금 없음"),
        new("소동주",15,"이변이 없는 날에만 돌발 이변을 일으킨다"),
        new("기록원의 잔",16,"오늘 점수판 배수 +1"),
        new("진통주",12,"오늘 잘린 손가락의 아픔을 잊는다 · 투척 포물선이 끝까지 보인다"),
        new("손가락주",20,"잘린 손가락 1개마다 오늘 전투 중 카드 수당 ×+0.2")
    };
    public const int Bloodwine_=10, Bomb=11, Truce=12, Riot=13, Cup=14, Painkiller=15, FingerJar=16;
    public bool Numb { get; private set; }
    public bool FingerWine { get; private set; }
    // Drinks are limited to one a day. Tools are not.
    public static bool Bottle(int id) => id is Scale or Tipoff or Books or Horn or Rabbit or >=Bloodwine_;
    public int Drinks { get; private set; }
    public int DrinkCap => Has(Perk.Tolerance)?2:1;
    public bool Bloodwine { get; private set; }
    public bool ScribeCup { get; private set; }
    public bool Stirred { get; private set; }
    public int GoalShift { get; private set; }
    public int GoodCost(int id)
    {
        if(Goods[id].Price==0)return 0;
        int p=StagePrice(Goods[id].Price);
        return Has(Perk.Regular) ? (p*7+9)/10 : p;
    }
    // Goods are priced in gold; the shred fee and the rare card in tickets.
    public const int PocketSize=2, ShredFee=1, MinPool=24, RareTickets=4;
    public readonly List<int> Pocket = new();
    public readonly int[] GoodsSale = {-1,-1};
    // Effects of goods used today. All of them end with the match.
    public bool Rigged { get; private set; }
    public bool DoubleBooks { get; private set; }
    public bool Insured { get; private set; }
    public bool Trumpet { get; private set; }
    // The doubled card by ID, and the foretold first casualty by fighter kind.
    public int TwinCard { get; private set; } = -1;
    public int Tip { get; private set; } = -1;
    // A branded card counts under another tag. Parallel to Cards, -1 when unbranded.
    public readonly List<int> Brands = new();
    // Cards ground up at the machine never return to its shelf in this run.
    public readonly List<int> Banned = new();
    public int Shreds { get; private set; }

    // Rare cards fire seldom and pay much. They are scarcer and dearer.
    public static bool Rare(int id) => Traits[id].Rarity==2;
    public static int ShelfWeight(int id) => Rare(id) ? 4 : 10;

    public string SlotTag(int slot) => slot<Brands.Count && Brands[slot]>=0 ? Tags[Brands[slot]] : Traits[Cards[slot]].Tag;
    public int TagCountOf(string tag)
    {
        int n=0;
        for(int i=0;i<Cards.Count;i++) if(SlotTag(i)==tag) n++;
        return n;
    }

    void RestockGoods()
    {
        var rng=new Random(unchecked(seed ^ (Match.Day*0x2545f491) ^ 0x9e3779b));
        // The branding iron changed tags; tags are gone, so it is no longer sold.
        var pool=Enumerable.Range(0,Goods.Length).ToArray();
        rng.Shuffle(pool);
        pool=pool.Where(g=>g!=Brand).ToArray();
        for(int i=0;i<GoodsSale.Length;i++) GoodsSale[i]=pool[i];
    }

    // A receipt stays with its own pocket slot across discounts and contract changes.
    // Gifts and bottles from older saves have no purchase record.
    readonly List<int> pocketPrices=new();
    public int PocketPrice(int index)=>index>=0 && index<pocketPrices.Count ? pocketPrices[index] : 0;
    void RemoveGood(int index)
    {
        Pocket.RemoveAt(index);
        if(index<pocketPrices.Count)pocketPrices.RemoveAt(index);
    }
    public bool BuyGood(int slot,bool credit=false)
    {
        if(slot<0 || slot>=GoodsSale.Length || GoodsSale[slot]<0 || Pocket.Count>=PocketCap)return false;
        int price=GoodCost(GoodsSale[slot]);
        if(!Spend(price,credit,gold:true))return false;
        while(pocketPrices.Count<Pocket.Count)pocketPrices.Add(0);
        pocketPrices.Add(price);
        Pocket.Add(GoodsSale[slot]);
        GoodsSale[slot]=-1;
        return true;
    }

    public bool DropGood(int index)
    {
        if(Phase is not (Phase.Betting or Phase.Shop) || index<0 || index>=Pocket.Count) return false;
        RemoveGood(index);
        return true;
    }

    // Why a pocketed good cannot be used right now, or null when it can.
    public string GoodBlock(int index,int card=-1,int source=-1)
    {
        if(index<0 || index>=Pocket.Count) return "빈 주머니";
        int id=Pocket[index];
        var g=Goods[id];
        if(Phase!=Phase.Betting && !(g.Anytime && Phase==Phase.Shop)) return g.Anytime?"지금은 쓸 수 없다":"베팅 화면에서 개전 전에 쓴다";
        bool slot=card>=0 && card<Cards.Count;
        if(Bottle(id) && Drinks>=DrinkCap) return DrinkCap>1?"오늘은 두 병 다 마셨다":"술은 하루에 한 병이다";
        switch(id)
        {
            case Bloodwine_: return Bloodwine?"오늘은 이미 마셨다":null;
            case Bomb or Truce or Riot: return SharedBlock(id);
            case Cup: return ScribeCup?"오늘은 이미 마셨다":
                !Cards.Any(c=>c is Throne or Butcher or Supporting or FreeRide or Medals)?"점수판 수당을 받는 카드가 없다":null;
            case Painkiller: return Numb?"오늘은 이미 마셨다":Fingers==0?"잘린 손가락이 없다":
                ItemKindsHeld==0 && !OpeningChoice?"던질 후원품이 없다":null;
            case FingerJar: return FingerWine?"오늘은 이미 마셨다":Fingers==0?"잘린 손가락이 없다":CombatDrinkBlock;
            case Scale: return Rigged?"오늘은 이미 저울을 기울였다":null;
            case Tipoff: return Tip>=0?"오늘 쪽지는 이미 받았다":null;
            case Books: return DoubleBooks?"오늘은 이미 배짱주를 마셨다":CombatDrinkBlock;
            case Policy: return Insured?"오늘은 이미 보험을 들었다":
                StakeFloor+(StakeFloor+3)/4>Gold?"남은 골드로 보험료를 낼 수 없다":null;
            case Horn: return Trumpet?"오늘은 이미 나팔을 불었다":null;
            case Rabbit: return Charm?"오늘은 이미 토끼발을 쥐었다":LuckFor(Pick)>=MaxLuck?"이변 수치가 이미 최대다":null;
            case TwinSeal:
                if(TwinCard>=0) return "오늘은 이미 인장을 찍었다";
                return Cards.Count==0?"카드가 없다":slot?null:"카드를 골라야 한다";
            case Gilding:
                if(!CardLevels.Any(l=>l<MaxCardLevel)) return "올릴 카드가 없다";
                return !slot?"카드를 골라야 한다":CardLevels[card]>=MaxCardLevel?"이미 최대 레벨이다":null;
            case Bundle:
                return Cards.Count>=CardCap?"카드 칸이 가득 찼다":BundleCard()<0?"더 받을 카드가 없다":null;
            case Brand:
                if(Cards.Count<2) return "카드가 두 장은 있어야 한다";
                if(!slot) return "낙인을 찍을 카드를 골라야 한다";
                if(Brands[card]>=0) return "이미 낙인이 찍힌 카드다";
                if(source<0 || source>=Cards.Count || source==card) return "태그를 따올 카드를 골라야 한다";
                return SlotTag(source)==SlotTag(card)?"두 카드의 태그가 같다":null;
        }
        return "모르는 물건";
    }

    public bool UseGood(int index,int card=-1,int source=-1)
    {
        if(GoodBlock(index,card,source)!=null) return false;
        if(SharedBottle(Pocket[index]))return !needsBallot && ResolveBottle(Pocket[index],index);
        if(Bottle(Pocket[index])) Drinks++;
        switch(Pocket[index])
        {
            case Bloodwine_: Bloodwine=true; break;
            case Cup: ScribeCup=true; break;
            case Painkiller: Numb=true; break;
            case FingerJar: FingerWine=true; break;
            case Scale: Rigged=true; break;
            case Tipoff: CancelOmenBet(); Tip=Foresee(); break;
            case Books: DoubleBooks=true; break;
            case Policy: Insured=true; break;
            case Horn: Trumpet=true; break;
            case Rabbit: Charm=true; break;
            case TwinSeal: TwinCard=Cards[card]; break;
            case Gilding: RaiseCard(card); break;
            case Bundle: Grant(BundleCard(),-1); break;
            case Brand: Brands[card]=Array.IndexOf(Tags,SlotTag(source)); break;
        }
        RemoveGood(index);
        return true;
    }

    // An unowned card.
    int BundleCard()
    {
        var free=Catalogue.Where(i=>!Cards.Contains(i) && !Banned.Contains(i)).ToArray();
        if(free.Length==0) return -1;
        var pool=free;
        var rng=new Random(unchecked(seed ^ (Match.Day*0x6c8e9cf5) ^ (Cards.Count*0x1f123bb5)));
        return pool[rng.Next(pool.Length)];
    }

    // Play today's match ahead on a copy and report who falls first. Thrown
    // supplies are the only thing that can still change it.
    int Foresee()
    {
        var copy=Battle.Restore(Match.Capture());
        int first=-1;
        // The current pick carries its fortune into the preview.
        if(Pick!=null) copy.Bless(copy.Fighters.Find(f=>f.Kind==Pick.Kind),LuckFor(Pick));
        copy.OnEvent=(_,victim,key,_)=>{ if(key=="처치" && first<0) first=victim.Kind; };
        for(int i=0;i<300 && first<0 && !copy.Done;i++) copy.Step(1);
        return first;
    }

    // Selling an owned card back to the machine: half its ticket price per level, at least one ticket.
    public int SellValue(int slot) => slot>=0 && slot<Cards.Count ?
        (int)Math.Clamp((2L+Traits[Cards[slot]].Rarity)*CardLevels[slot]/2,1,int.MaxValue) : 0;
    public bool CanSell(int slot) => Phase==Phase.Shop && slot>=0 && slot<Cards.Count && Cards[slot]!=Plank && !BloodBound(Cards[slot]);
    public int SaleBonus(int slot)
    {
        if(!CanSell(slot) || Cards[slot]==Junker)return 0;
        long units=Math.Min(int.MaxValue,(long)CardLevels[slot]*LevelOf(Junker));
        return (int)Math.Min(int.MaxValue-Gold,15*units);
    }
    public bool Sell(int slot)
    {
        if(!CanSell(slot)) return false;
        int value=SellValue(slot), bonus=SaleBonus(slot);
        RemoveCard(slot);
        GainTickets(value,"카드 판매");
        Gold+=bonus;
        if(Cards.Contains(Junker))TrainCard(Junker);
        Cancel();
        return true;
    }

    public int ShredPrice => Shreds==0 ? 0 : ShredFee;
    public bool CanShred(int slot) => Phase==Phase.Shop && slot>=0 && slot<Sale.Length && Sale[slot]>=0 &&
        Catalogue.Count(i=>!Banned.Contains(i))>MinPool && !Banned.Contains(Sale[slot]) && Sale[slot]!=Plank;
    public bool Shred(int slot)
    {
        if(!CanShred(slot) || !Spend(ShredPrice)) return false;
        Banned.Add(Sale[slot]);
        Sale[slot]=-1;
        Shreds++;
        Cancel();
        return true;
    }

    void ClearDay()
    {
        Rigged=DoubleBooks=Insured=Trumpet=Charm=Bloodwine=ScribeCup=Stirred=Numb=FingerWine=false;
        Drinks=GoalShift=0;
        ClearBottle();
        TwinCard=Tip=-1;
        Shreds=Redials=0;
        Reserve=0;
        hype=hypeTick=FrenzyUntil=0;
    }
}

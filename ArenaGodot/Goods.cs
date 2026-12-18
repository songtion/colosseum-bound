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
        new("기울인 저울",30,"오늘 지목 선수의 배당 ×2"),
        new("밀고자의 쪽지",12,"지금 지목대로라면 오늘 가장 먼저 쓰러질 선수를 알려 준다"),
        new("이중 장부",18,"오늘 카드 수당 구간 +1단계 (최대 ×3)"),
        new("보험 증서",15,"오늘 지목 선수가 죽으면 판돈의 50% 환급"),
        new("쌍둥이 인장",22,"오늘 고른 카드 1장의 수당 ×2",Card:true),
        new("금박 도장",32,"고른 카드 1장의 레벨 +1",Card:true,Anytime:true),
        new("장물 꾸러미",16,"내 카드와 같은 태그의 무작위 새 카드 1장 · 빈 칸 필요",Anytime:true),
        new("선동꾼의 나팔",14,"오늘 관중 열기가 50에서 시작"),
        new("낙인 인두",34,"카드 1장의 태그를 다른 내 카드의 태그로 바꾼다 · 카드당 한 번",Card:true,Anytime:true),
        new("토끼발",14,"오늘 지목 선수의 이변 +8 · 회피·패링·치명타 +4%p")
    };
    // Goods are priced in gold; the shred fee and the rare card in tickets.
    public const int PocketSize=2, ShredFee=1, MinPool=12, RareTickets=4;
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
    public static bool Rare(int id) => id is Upset or 10 or CounterJackpot or ContractKill or GroupSurvival or Will;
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
        var pool=Enumerable.Range(0,Goods.Length).ToArray();
        rng.Shuffle(pool);
        for(int i=0;i<GoodsSale.Length;i++) GoodsSale[i]=pool[i];
    }

    public bool BuyGood(int slot,bool credit=false)
    {
        if(slot<0 || slot>=GoodsSale.Length || GoodsSale[slot]<0 || Pocket.Count>=PocketCap ||
           !Spend(Goods[GoodsSale[slot]].Price,credit,gold:true)) return false;
        Pocket.Add(GoodsSale[slot]);
        GoodsSale[slot]=-1;
        return true;
    }

    public bool DropGood(int index)
    {
        if(Phase is not (Phase.Betting or Phase.Shop) || index<0 || index>=Pocket.Count) return false;
        Pocket.RemoveAt(index);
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
        switch(id)
        {
            case Scale: return Rigged?"오늘은 이미 저울을 기울였다":null;
            case Tipoff: return Tip>=0?"오늘 쪽지는 이미 받았다":null;
            case Books: return DoubleBooks?"오늘은 이미 장부를 고쳤다":null;
            case Policy: return Insured?"오늘은 이미 보험을 들었다":null;
            case Horn: return Trumpet?"오늘은 이미 나팔을 불었다":null;
            case Rabbit: return Charm?"오늘은 이미 토끼발을 쥐었다":null;
            case TwinSeal:
                if(TwinCard>=0) return "오늘은 이미 인장을 찍었다";
                return Cards.Count==0?"카드가 없다":slot?null:"카드를 골라야 한다";
            case Gilding:
                if(!Cards.Zip(CardLevels,(c,l)=>l).Any(l=>l<MaxCardLevel)) return "올릴 카드가 없다";
                return !slot?"카드를 골라야 한다":CardLevels[card]>=MaxCardLevel?"이미 최대 레벨이다":null;
            case Bundle:
                return Cards.Count>=MaxCards?"카드 칸이 가득 찼다":BundleCard()<0?"더 받을 카드가 없다":null;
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
        switch(Pocket[index])
        {
            case Scale: Rigged=true; break;
            case Tipoff: Tip=Foresee(); break;
            case Books: DoubleBooks=true; break;
            case Policy: Insured=true; break;
            case Horn: Trumpet=true; break;
            case Rabbit: Charm=true; break;
            case TwinSeal: TwinCard=Cards[card]; break;
            case Gilding: CardLevels[card]++; break;
            case Bundle: Grant(BundleCard(),-1); break;
            case Brand: Brands[card]=Array.IndexOf(Tags,SlotTag(source)); break;
        }
        Pocket.RemoveAt(index);
        return true;
    }

    // An unowned card, of a tag already on the rack when one is left.
    int BundleCard()
    {
        var free=Enumerable.Range(0,Traits.Length).Where(i=>!Cards.Contains(i)).ToArray();
        if(free.Length==0) return -1;
        var kin=free.Where(i=>TagCountOf(Traits[i].Tag)>0).ToArray();
        var pool=kin.Length>0?kin:free;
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

    public int ShredPrice => Shreds==0 ? 0 : ShredFee;
    public bool CanShred(int slot) => Phase==Phase.Shop && slot>=0 && slot<Sale.Length && Sale[slot]>=0 &&
        Traits.Length-Banned.Count>MinPool && !Banned.Contains(Sale[slot]);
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
        Rigged=DoubleBooks=Insured=Trumpet=Charm=false;
        TwinCard=Tip=-1;
        Shreds=Redials=0;
        Reserve=0;
        hype=hypeTick=FrenzyUntil=0;
    }
}

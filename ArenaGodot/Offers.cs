using System;
using System.Linq;

// What grows beside the cards: the multiplier of each chain, the pick's luck,
// and the three notes the lender slides across his desk every night.
public sealed partial class Run
{
    // Chains by length, then the upset. Indices are part of the saved contract.
    public const int Upheaval=4;
    public static readonly string[] Combos = {"2줄 연계","3줄 연계","4줄 연계","5줄 연계","대이변"};
    public static readonly string[] ComboInfo =
    {
        "한 경기에서 서로 다른 카드 2장 발동","한 경기에서 서로 다른 카드 3장 발동","한 경기에서 서로 다른 카드 4장 발동","한 경기에서 서로 다른 카드 5장 발동",
        "그날 전투력 꼴찌인 지목 선수가 생존 · 경기 카드 수익 전체에"
    };
    public static readonly int[] ComboStart = {2,3,4,6,2};
    public readonly int[] ComboLevels = (int[])ComboStart.Clone();

    // Fortune tilts the backed fighter's dodge, parry and critical rolls.
    public const int MaxLuck=Battle.MaxFavor, FortuneStep=10, UnderdogLuck=3, UnderdogOdds=16, CharmLuck=10;
    public int Fortune { get; private set; }
    public bool Charm { get; private set; }
    public int LuckFor(Fighter f) => Math.Min(MaxLuck,
        Fortune+(Charm?CharmLuck:0)+(f!=null && BaseOdds(f)>=UnderdogOdds?(Has(Perk.Underdog)?8:UnderdogLuck):0));

    // The order of the rack decides which cards stand next to each other.
    public bool SwapCards(int a,int b)
    {
        if(Phase is not (Phase.Betting or Phase.Shop) || a==b || a<0 || b<0 || a>=Cards.Count || b>=Cards.Count ||
           Brands.Count!=Cards.Count) return false;
        (Cards[a],Cards[b])=(Cards[b],Cards[a]);
        (CardLevels[a],CardLevels[b])=(CardLevels[b],CardLevels[a]);
        (Brands[a],Brands[b])=(Brands[b],Brands[a]);
        return true;
    }

    // Kind: 0 a card one level up, 1 every chain, 2 pocket slot, 3 a clause of the next pact, 4 fortune,
    // 5 a larger share of the purse for the wager, 6 one more goods slot, 7 a standing favour (Arg is
    // its place in PerkNotes), 8 the repeat seal on a card, 9 a fighter signed to the house.
    public record Offer(int Kind,int Arg,string Name,string Gain,string Cost,bool Red)
    {
        public string Direction { get; init; }
        public string Label => Direction ?? Kind switch
        {
            0=>"카드 강화",1=>"연계",2=>"주머니",4=>"이변 수치",5=>"판돈",6=>"후원품",7=>"대접",8=>"인장",9=>"전속",
            _=>"붉은 쪽지 · 다음 계약 특약"
        };
        public string Foot => Kind switch
        {
            0=>"레벨은 도전이 끝날 때까지 유지",8=>"카드를 잃으면 인장도 사라진다",9=>"그 선수가 죽으면 끝난다",
            _=>"도전이 끝날 때까지 유지"
        };
    }
    public const int RedialFee=1, MaxPocketBonus=2;
    // The round whose notes were answered, counted from one.
    public int OfferDay { get; private set; }
    public int Redials { get; private set; }
    public int PocketBonus { get; private set; }
    public int PocketCap => PocketSize+PocketBonus;
    // The red note taken with this renewal. It is written into the next pact.
    public int Clause { get; private set; } = -1;
    // Notes already taken at this renewal, by their place on the desk.
    public int OfferTaken { get; private set; }
    // Paid with a day or more to spare: two notes instead of one.
    // One note a renewal. Paying early is rewarded in tickets, not in a second note.
    public int NotePicks => 1;
    public int NotesLeft => !CanRenew || OfferDay==Round+1 ? 0 : NotePicks-BitCount(OfferTaken);
    static int BitCount(int v) { int n=0; for(;v!=0;v&=v-1) n++; return n; }
    // The lender slides his notes across once a pact, when it is paid
    // and the next one is on the table.
    public bool OffersOpen => NotesLeft>0 && Offers.Length>0;

    Random OfferDice(int salt) =>
        new(unchecked(seed ^ ((Round+1)*0x1b873593) ^ (Redials*0x632be5ab) ^ salt));

    // Every note on the desk at this renewal, including the selected note.
    Offer[] deskCache;
    int deskKey=-1;
    Offer[] Desk()
    {
        // Until the first note is taken the desk follows the rack. After that
        // the remaining notes must not change under the player's hand.
        int key=Round*8+Redials;
        if(OfferTaken!=0 && deskCache!=null && deskKey==key) return deskCache;
        deskKey=key;
        return deskCache=DrawDesk();
    }
    static bool CombatPayout(int id) => Traits[id].Gain>0 && id is not
        (Upset or GroupSurvival or Narrow or Monopoly or Throne or Butcher or Supporting or FreeRide or Medals or Obituary or Junker);
    static int Family(Offer o) => o.Kind switch
    {
        1 or 8 => 1, 2 or 6 => 2, 4 => 3, 9 => 4,
        7 => PerkNotes[o.Arg].Id switch
        {
            Perk.Tolerance or Perk.Regular => 2, Perk.Underdog => 3,
            Perk.Keepsake or Perk.Condolence => 5, Perk.Scribe or Perk.MedalPay => 6,
            _=>10+o.Arg
        },
        _=>0
    };
    bool SuitsRun(Offer o) => o.Kind switch
    {
        1 => Cards.Count>=2, 8 => true,
        9 => Cards.Any(CombatPayout) || Pick?.Returning==true,
        2 => Pocket.Count>=PocketCap, 6=>ItemKindsHeld>=ItemCap || Cards.Any(c=>c is 17 or Betrayal or 29 or Trapper),
        4 => Cards.Any(c=>Traits[c].Tag=="반격" || c==2),
        7 => PerkNotes[o.Arg].Id switch
        {
            Perk.Underdog => Pick!=null && BaseOdds(Pick)>=UnderdogOdds,
            Perk.Tamer => Cards.Contains(Mayhem),
            Perk.Tolerance => Drinks>0 || Pocket.Any(Bottle),
            Perk.BloodBounty => Cards.Any(KillCard),
            Perk.Fans => Cards.Contains(Encore) || Trumpet,
            Perk.Keepsake or Perk.Condolence => Forfeit>0,
            Perk.MedalPay or Perk.Scribe => BoardTitles>=2 || Cards.Any(c=>Traits[c].Tag=="기록"),
            _=>false
        },
        _=>false
    };

    Offer[] DrawDesk()
    {
        var rng=OfferDice(0x52dce729);
        var white=new System.Collections.Generic.List<Offer>();
        // Cards level up only by buying them again; the wager limit is never for sale.
        white.Add(new(1,0,"모든 연계 ×+1",
            $"2줄 ×{ComboLevels[0]+1} · 3줄 ×{ComboLevels[1]+1} · 4줄 ×{ComboLevels[2]+1} · 5줄 ×{ComboLevels[3]+1} · 대이변 ×{ComboLevels[Upheaval]+1}",null,false));
        if(Fortune<MaxLuck) white.Add(new(4,0,"이변 수치 +"+Math.Min(FortuneStep,MaxLuck-Fortune),
            $"지목 선수의 회피·패링·치명타 +{Math.Min(FortuneStep,MaxLuck-Fortune)*.5f:0.#}%p  ·  지금 {Fortune}",null,false));
        if(PocketBonus<MaxPocketBonus) white.Add(new(2,0,"안주머니","술과 도구를 넣는 주머니 +1칸",null,false));
        if(ItemCap<MaxItemSlots) white.Add(new(6,0,"후원품 칸 +1",$"경기에 들고 가는 후원품 {ItemCap}칸 → {ItemCap+1}칸  ·  최대 {MaxItemSlots}칸",null,false));
        for(int i=0;i<PerkNotes.Length;i++)
            if(!Has(PerkNotes[i].Id) && PerkNotes[i].Id is not (Perk.Agitator or Perk.BigSpender or Perk.FourthTier)) white.Add(new(7,i,PerkNotes[i].Name,PerkNotes[i].Gain,null,false));
        if(SealCard<0 && Cards.Count>0)
        {
            var paying=Enumerable.Range(0,Cards.Count).Where(i=>CombatPayout(Cards[i])).ToArray();
            if(paying.Length>0)
            {
                int slot=paying[rng.Next(paying.Length)];
                white.Add(new(8,slot,"재발동 인장",$"{Traits[Cards[slot]].Name}: 경기마다 처음 세 번의 발동이 두 배로 계산된다",null,false));
            }
        }
        var last=Pick;
        if(last is {Alive:true} && Signed<0)
            white.Add(new(9,last.Kind,"전속 계약",$"{last.Name}에게 도장을 찍는다. 재지목 시 전투 중 카드 지급액 +50%",null,false));
        var notes=new System.Collections.Generic.List<Offer>();
        // Offer one continuation and one different direction. Never force a card
        // multiplier onto a rack whose cards can only pay at settlement.
        var suited=white.Where(SuitsRun).ToArray();
        var current=suited.Length>0 ? suited[rng.Next(suited.Length)] : white[rng.Next(white.Count)];
        white.Remove(current);
        var different=white.Where(o=>!SuitsRun(o) && Family(o)!=Family(current)).ToArray();
        if(different.Length==0) different=white.Where(o=>Family(o)!=Family(current)).ToArray();
        var alternative=different.Length>0 ? different[rng.Next(different.Length)] : white[rng.Next(white.Count)];
        white.Remove(alternative);
        notes.Add(suited.Length>0 ? current with { Direction="전략 유지" } : current);
        notes.Add(suited.Length>0 ? alternative with { Direction="방향 전환" } : alternative);
        int deal=DealDraw();
        if(deal>=0) notes.Add(new Offer(3,deal,Deals[deal].Name,DealGain(deal),DealCost(deal),true));
        else if(white.Count>0) notes.Add(white[rng.Next(white.Count)]);
        return notes.ToArray();
    }
    // Places on the desk that can still be taken. A pact carries one red clause.
    int[] OpenPlaces(Offer[] desk) => Enumerable.Range(0,desk.Length)
        .Where(i=>(OfferTaken & 1<<i)==0 && !(desk[i].Red && Clause>=0)).ToArray();

    // The notes still on the desk. They stay the same until one is taken or redrawn.
    public Offer[] Offers
    {
        get
        {
            if(NotesLeft<=0) return Array.Empty<Offer>();
            var desk=Desk();
            return OpenPlaces(desk).Select(i=>desk[i]).ToArray();
        }
    }

    public bool TakeOffer(int index)
    {
        if(NotesLeft<=0) return false;
        var desk=Desk();
        var open=OpenPlaces(desk);
        if(index<0 || index>=open.Length) return false;
        var o=desk[open[index]];
        if(o.Kind is 0 or 8 && o.Arg>=Cards.Count) return false;
        switch(o.Kind)
        {
            case 0: CardLevels[o.Arg]=Math.Min(MaxCardLevel,CardLevels[o.Arg]+1); break;
            case 1: for(int i=0;i<ComboLevels.Length;i++) ComboLevels[i]++; break;
            case 2: PocketBonus++; break;
            case 4: Fortune=Math.Min(MaxLuck,Fortune+FortuneStep); break;
            case 5: StakeCap=Math.Max(StakeCap,o.Arg); break;
            case 6: ItemBonus=Math.Min(MaxItemSlots-BaseItemSlots,ItemBonus+1); break;
            case 7: Perks|=PerkNotes[o.Arg].Id; break;
            case 8: SealCard=Cards[o.Arg]; break;
            case 9:
                var f=Match.Fighters.Find(x=>x.Kind==o.Arg);
                if(f!=null) { Signed=f.Kind; SignedName=f.Name; }
                break;
            default: Clause=o.Arg; break;
        }
        // A card raised to the top is no longer for sale.
        for(int i=0;i<Sale.Length;i++) if(Sale[i]>=0 && LevelOf(Sale[i])>=MaxCardLevel) Sale[i]=-1;
        // The desk is drawn again after a pick, so remember places, not notes.
        OfferTaken|=1<<open[index];
        if(NotePicks-BitCount(OfferTaken)<=0 || OpenPlaces(desk).Length==0) OfferDay=Round+1;
        return true;
    }

    // One paid redraw a day, before the first note is taken.
    public bool CanRedial => OffersOpen && Redials==0 && OfferTaken==0;
    public bool Redial()
    {
        if(!CanRedial || !Spend(RedialFee)) return false;
        Redials++;
        return true;
    }
}

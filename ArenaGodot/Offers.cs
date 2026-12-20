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
        Fortune+(Charm?CharmLuck:0)+(f!=null && BaseOdds(f)>=UnderdogOdds?UnderdogLuck+(Has(Perk.Underdog)?10:0):0));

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
    // One note a renewal. Paying early is rewarded in tickets, not in a second note.
    public int NotePicks => 1;
    public int NotesLeft => !CanRenew || OfferDay==Round+1 ? 0 : NotePicks-BitCount(OfferTaken);
    static int BitCount(int v) { int n=0; for(;v!=0;v&=v-1) n++; return n; }
    // The lender slides his notes across once a pact, when it is paid
    // and the next one is on the table.
    public bool OffersOpen => NotesLeft>0 && Offers.Length>0;

    Random OfferDice(int salt,int? draw=null) =>
        new(unchecked(seed ^ ((Round+1)*0x1b873593) ^ ((draw??Redials)*0x632be5ab) ^ salt));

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
        return deskCache=DrawDesk(Redials);
    }
    static bool CombatPayout(int id) => id==HeadPrice || Traits[id].Gain>0 && id is not
        (Upset or GroupSurvival or Narrow or Monopoly or Throne or Butcher or Supporting or FreeRide or Medals or Obituary or Junker);
    static bool HitCard(int id)=>id is 0 or 5 or 7 or 9 or Acrobat or CounterJackpot or 17 or Betrayal or LastBreath or Whetstone or Encore;
    static bool DefenseCard(int id)=>id is 1 or 4 or Acrobat or CounterJackpot or 27 or Whiff;
    bool IncomeSource=>Cards.Any(DealPayer) || Has(Perk.BloodBounty) || Has(Perk.CliffTax);
    // Match a note to a way to earn money. Selling the last relevant card
    // before signing must not leave an untriggerable slip on the desk.
    bool AvailablePerk(Perk p,bool renewal)
    {
        if(Has(p))return false;
        return p switch
        {
            Perk.Agitator or Perk.FourthTier or Perk.BigSpender=>false,
            Perk.Whetstone or Perk.CounterLaw=>Cards.Any(HitCard),
            Perk.GhostHand=>Cards.Any(DefenseCard),
            Perk.KillChain=>Cards.Any(KillCard),
            Perk.FrenzyHits=>TagPays("연타"),
            Perk.Pollution or Perk.DeathCert=>TagPays("독"),
            Perk.MedalPay=>Cards.Any(id=>id is Throne or Butcher or Medals or FreeRide or Supporting),
            Perk.Fans or Perk.Fence or Perk.Keepsake=>Cards.Any(CombatPayout),
            Perk.LeftHand=>Cards.Any(DealPayer),
            Perk.Gravity or Perk.Scribe or Perk.Condolence=>IncomeSource,
            Perk.BloodBond=>Cards.Any(DealPayer) && (Fingers>0 || Round+(renewal?1:0)>=5),
            Perk.Emperor=>renewal && Round+1>=4,
            Perk.EarlyDouble=>renewal && (RewardDays>0 || Round+1<Debts.Length-1),
            _=>true
        };
    }
    void GrantPerk(Perk p)=>Perks|=p;
    static int Family(Offer o) => o.Kind switch
    {
        1 or 8 => 1, 2 or 6 => 2, 4 => 3, 9 => 4,
        7 => PerkNotes[o.Arg].Id switch
        {
            Perk.Tolerance or Perk.Regular or Perk.Fence => 2, Perk.Underdog or Perk.Miracle => 3,
            Perk.Keepsake or Perk.Condolence or Perk.Undertaker=>5, Perk.Scribe or Perk.MedalPay => 6,
            Perk.Whetstone or Perk.FrenzyHits or Perk.Fans=>7,
            Perk.GhostHand or Perk.CounterLaw=>8, Perk.Pollution or Perk.DeathCert=>9,
            Perk.KillChain or Perk.Tamer or Perk.BloodBounty=>10, Perk.Gravity or Perk.CliffTax=>11,
            _=>20+o.Arg
        },
        _=>0
    };
    bool SuitsRun(Offer o) => o.Kind switch
    {
        1 => Cards.Count>=2, 8 => true,
        9 => Cards.Contains(Streak) || Pick?.Returning==true,
        2 => Pocket.Count>=PocketCap, 6=>ItemKindsHeld>=ItemCap || Cards.Any(c=>c is 17 or Betrayal or 29 or Trapper),
        4 => Cards.Any(c=>Traits[c].Tag=="반격" || c==2),
        7 => PerkNotes[o.Arg].Id switch
        {
            Perk.Underdog => Cards.Any(c=>c is Upset or Bottom) || Pick!=null && BaseOdds(Pick)>=UnderdogOdds,
            Perk.Miracle=>Cards.Any(c=>c is 12 or LastBreath or Bottom),
            Perk.Whetstone or Perk.FrenzyHits or Perk.GhostHand or Perk.Pollution or Perk.DeathCert
                or Perk.KillChain or Perk.MedalPay=>true,
            Perk.CounterLaw=>Cards.Any(DefenseCard),
            Perk.CliffTax or Perk.Gravity=>TagCountOf("나락")>0,
            Perk.AllInPermit=>Cards.Any(c=>c is HighRoller or AllFunds or HeadPrice),
            Perk.Fence or Perk.Regular=>Cards.Any(c=>c is 17 or Betrayal or 29 or Trapper),
            Perk.BloodBond=>Fingers>0,
            Perk.Prison=>Cards.Contains(Streak) || Side.Streak>0,
            Perk.LeftHand=>Cards.Count>0 && DealPayer(Cards[0]),
            Perk.Tamer => Cards.Contains(Mayhem),
            Perk.Tolerance => Drinks>0 || Pocket.Any(Bottle),
            Perk.BloodBounty => Cards.Any(KillCard),
            Perk.Fans => Cards.Contains(Encore) || Trumpet,
            Perk.Keepsake or Perk.Condolence or Perk.Undertaker => Forfeit>0 || Cards.Any(c=>c is Will or Obituary),
            Perk.Scribe => BoardTitles>=2 || TagCountOf("기록")>0,
            _=>false
        },
        _=>false
    };

    Offer[] DrawDesk(int draw)
    {
        var rng=OfferDice(0x52dce729,draw);
        var white=new System.Collections.Generic.List<Offer>();
        if(ComboLevels[0]==ComboStart[0])white.Add(new(1,0,"위조 계약서",
            $"모든 연계 배수 +1 · 2줄 ×{ComboLevels[0]+1} → 5줄 ×{ComboLevels[3]+1} · 대이변 ×{ComboLevels[Upheaval]+1}",null,false));
        if(Fortune==0) white.Add(new(4,0,"행운의 흉터","베팅 선수의 회피·패링·치명타 확률 각각 +5%p",null,false));
        if((ItemBonus==0 || PocketBonus==0) && ItemCap<MaxItemSlots && PocketBonus<MaxPocketBonus)
            white.Add(new(6,0,"확장 주머니",$"후원품 {ItemCap} → {ItemCap+1}칸 · 술과 도구 {PocketCap} → {PocketCap+1}칸",null,false));
        for(int i=0;i<PerkNotes.Length;i++)
            if(AvailablePerk(PerkNotes[i].Id,true)) white.Add(new(7,i,PerkNotes[i].Name,PerkNotes[i].Gain,null,false));
        if(SealCard<0 && Cards.Count>0)
        {
            var paying=Enumerable.Range(0,Cards.Count).Where(i=>CombatPayout(Cards[i])).ToArray();
            if(paying.Length>0)
            {
                int slot=paying[rng.Next(paying.Length)];
                white.Add(new(8,slot,"재발동 인장",$"{Traits[Cards[slot]].Name} · 경기마다 첫 3회 수당 ×2",null,false));
            }
        }
        var last=Pick;
        if(last is {Alive:true} && last.Kind!=FreedKind && Signed<0 && Cards.Any(DealPayer))
            white.Add(new(9,last.Kind,"전속 계약",$"{last.Name}에게 다시 베팅할 때마다 카드 수당 +50% 누적 · 사망 시 종료",null,false));
        // A ticket should buy three different options. Reconstruct the first
        // desk deterministically so a reload never restores a discarded offer.
        var previous=draw==0?Array.Empty<Offer>():DrawDesk(0);
        if(previous.Length>0 && white.Count(o=>!previous.Any(p=>p.Name==o.Name))>=2)
            white.RemoveAll(o=>previous.Any(p=>p.Name==o.Name));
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
        int deal=DealDraw(draw,previous.FirstOrDefault(o=>o.Red)?.Arg??-1);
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
            case 6: ItemBonus++;PocketBonus++;break;
            case 7: GrantPerk(PerkNotes[o.Arg].Id); break;
            case 8: SealCard=Cards[o.Arg]; break;
            case 9:
                var f=Match.Fighters.Find(x=>x.Kind==o.Arg);
                if(f==null || !f.Alive || f.Kind==FreedKind)return false;
                Signed=f.Kind;SignedName=f.Name;SignedPicks=0;
                break;
            default:
                Clause=o.Arg;
                DealCard=Clause==BloodCard?BloodTarget().Id:-1;
                break;
        }
        // A card raised to the top is no longer for sale.
        for(int i=0;i<Sale.Length;i++) if(Sale[i]>=0 && LevelOf(Sale[i])>=MaxCardLevel) Sale[i]=-1;
        // The desk is drawn again after a pick, so remember places, not notes.
        OfferTaken|=1<<open[index];
        if(NotePicks-BitCount(OfferTaken)<=0 || OpenPlaces(desk).Length==0) OfferDay=Round+1;
        return true;
    }

    // One paid redraw per renewal, before taking a note.
    public bool CanRedial => OffersOpen && Redials==0 && OfferTaken==0;
    public bool Redial()
    {
        if(!CanRedial || !Spend(RedialFee)) return false;
        Redials++;
        return true;
    }
}

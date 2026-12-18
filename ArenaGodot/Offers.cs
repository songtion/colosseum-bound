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
        "한 경기 안에 같은 태그 카드 두 장이 각각 한 번 이상 터짐","같은 태그 카드 세 장이 한 경기 안에 터짐",
        "같은 태그 카드 네 장이 한 경기 안에 터짐","같은 태그 카드 다섯 장이 한 경기 안에 터짐",
        "그날 전투력 꼴찌인 지목 선수가 생존 · 경기 카드 수익 전체에"
    };
    public static readonly int[] ComboStart = {2,3,4,6,2};
    public readonly int[] ComboLevels = (int[])ComboStart.Clone();

    // Fortune tilts the backed fighter's dodge, parry and critical rolls.
    public const int MaxLuck=Battle.MaxFavor, FortuneStep=6, UnderdogLuck=3, UnderdogOdds=16, CharmLuck=8;
    public int Fortune { get; private set; }
    public bool Charm { get; private set; }
    public int LuckFor(Fighter f) => Math.Min(MaxLuck,
        Fortune+(Charm?CharmLuck:0)+(f!=null && BaseOdds(f)>=UnderdogOdds?UnderdogLuck:0));

    // The order of the rack decides which cards can chain.
    public bool SwapCards(int a,int b)
    {
        if(Phase is not (Phase.Betting or Phase.Shop) || a==b || a<0 || b<0 || a>=Cards.Count || b>=Cards.Count ||
           Brands.Count!=Cards.Count) return false;
        (Cards[a],Cards[b])=(Cards[b],Cards[a]);
        (CardLevels[a],CardLevels[b])=(CardLevels[b],CardLevels[a]);
        (Brands[a],Brands[b])=(Brands[b],Brands[a]);
        return true;
    }

    // Kind: 0 card to the top level, 1 every chain, 2 pocket slot, 3 a clause of the next pact, 4 fortune,
    // 5 a larger share of the balance for the wager, 6 one more goods slot.
    public record Offer(int Kind,int Arg,string Name,string Gain,string Cost,bool Red);
    public const int RedialFee=1, MaxPocketBonus=2;
    // The round whose notes were answered, counted from one.
    public int OfferDay { get; private set; }
    public int Redials { get; private set; }
    public int PocketBonus { get; private set; }
    public int PocketCap => PocketSize+PocketBonus;
    // The red note taken with this renewal. It is written into the next pact.
    public int Clause { get; private set; } = -1;
    // The lender slides his three notes across once a pact, when it is paid
    // and the next one is on the table.
    public bool OffersOpen => CanRenew && OfferDay!=Round+1;

    Random OfferDice(int salt) =>
        new(unchecked(seed ^ ((Round+1)*0x1b873593) ^ (Redials*0x632be5ab) ^ salt));

    // The three notes of this renewal. They stay the same until one is taken or redrawn.
    public Offer[] Offers
    {
        get
        {
            if(!OffersOpen) return Array.Empty<Offer>();
            var rng=OfferDice(0x52dce729);
            Offer Chains() => new(1,0,"모든 연계 ×+1",
                $"2줄 ×{ComboLevels[0]+1} · 3줄 ×{ComboLevels[1]+1} · 4줄 ×{ComboLevels[2]+1} · 5줄 ×{ComboLevels[3]+1} · 대이변 ×{ComboLevels[Upheaval]+1}",null,false);
            Offer Luck() => new(4,0,"이변 +"+Math.Min(FortuneStep,MaxLuck-Fortune),
                $"지목 선수의 회피·패링·치명타 +{Math.Min(FortuneStep,MaxLuck-Fortune)*.5f:0.#}%p  ·  지금 이변 {Fortune}",null,false);
            Offer Sleeve() => new(2,0,"안주머니","소모품 주머니 +1칸",null,false);
            // Drawn in a fixed order so the notes do not change when the desk is visited again.
            int card=rng.Next(MaxCards), roll=rng.Next(6);
            var raw=Enumerable.Range(0,Cards.Count).Where(i=>CardLevels[i]<MaxCardLevel).ToArray();
            Offer first;
            if(raw.Length>0)
            {
                int slot=raw[card%raw.Length];
                first=new(0,slot,Traits[Cards[slot]].Name+" 최대 강화",
                    $"Lv{CardLevels[slot]} → Lv{MaxCardLevel}  ·  수당 {CardValue(slot)}G → {CardValue(slot)/LevelRate(CardLevels[slot])*LevelRate(MaxCardLevel)}G",null,false);
            }
            else first=Chains();
            bool luck=Fortune<MaxLuck, sleeve=PocketBonus<MaxPocketBonus, chains=first.Kind!=1;
            var second=roll>=4 && sleeve ? Sleeve() : roll>=2 && luck || !chains ? (luck ? Luck() : Sleeve()) : Chains();
            // Until the all-in is open, the wager limit always sits on the desk.
            if(StakeCap<StakeShares.Length-1)
                second=new(5,StakeCap+1,StakeCap+1==StakeShares.Length-1?"올인 허가":$"판돈 한도 {StakeShares[StakeCap+1]}%",
                    StakeCap+1==StakeShares.Length-1?$"판돈 한도 빚의 {StakeShares[StakeCap]}% → 잔액 전부(올인)"
                        :$"판돈 한도 빚의 {StakeShares[StakeCap]}% → {StakeShares[StakeCap+1]}%",null,false);
            int deal=DealOffer;
            bool rack=ItemCap<MaxItemSlots;
            Offer Rack() => new(6,0,"후원품 칸 +1",$"경기에 들고 가는 후원품 {ItemCap}칸 → {ItemCap+1}칸  ·  최대 {MaxItemSlots}칸",null,false);
            var third=deal>=0 ? new Offer(3,deal,Deals[deal].Name,DealGain(deal),DealCost(deal),true)
                : rack ? Rack() : second.Kind!=4 && luck ? Luck() : second.Kind!=2 && sleeve ? Sleeve() : Chains();
            // With a red note on the desk, the goods slot can still take the middle.
            if(deal>=0 && rack && second.Kind!=5 && roll<3) second=Rack();
            return new[] {first,second,third};
        }
    }

    public bool TakeOffer(int index)
    {
        var offers=Offers;
        if(index<0 || index>=offers.Length) return false;
        var o=offers[index];
        switch(o.Kind)
        {
            case 0: CardLevels[o.Arg]=MaxCardLevel; break;
            case 1: for(int i=0;i<ComboLevels.Length;i++) ComboLevels[i]++; break;
            case 2: PocketBonus++; break;
            case 4: Fortune=Math.Min(MaxLuck,Fortune+FortuneStep); break;
            case 5: StakeCap=Math.Max(StakeCap,o.Arg); break;
            case 6: ItemBonus=Math.Min(MaxItemSlots-BaseItemSlots,ItemBonus+1); break;
            default: Clause=o.Arg; break;
        }
        // A card raised to the top is no longer for sale.
        for(int i=0;i<Sale.Length;i++) if(Sale[i]>=0 && LevelOf(Sale[i])>=MaxCardLevel) Sale[i]=-1;
        OfferDay=Round+1;
        return true;
    }

    // One paid redraw a day.
    public bool CanRedial => OffersOpen && Redials==0;
    public bool Redial()
    {
        if(!CanRedial || !Spend(RedialFee)) return false;
        Redials++;
        return true;
    }
}

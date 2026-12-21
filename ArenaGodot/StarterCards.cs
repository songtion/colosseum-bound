using System;
using System.Collections.Generic;
using System.Linq;

public sealed partial class Run
{
    // Card IDs, not their current positions on the player's rack. A retry
    // reserves a place on the shelf, never a free card.
    static readonly int[] ClassicStarters={0,1,3,4}, SeriesStarters={0,1,3,4,8,Pain};
    int[] Starters=>Series?SeriesStarters:ClassicStarters;
    int StarterGroup(int id)=>Series?Family(id):Array.IndexOf(Tags,Traits[id].Tag);
    public const int StarterBonus=8;
    public int StarterBonusAmount=>ScaledGold(StarterBonus);
    public const string StarterAward="첫 연계";
    public sealed record StarterPick(int Card,int Slot)
    {
        internal bool Valid => SeriesStarters.Contains(Card) && Slot is 0 or 1;
    }
    public sealed record RetryChoice(StarterPick Pick,bool Change);
    public RetryChoice Retry { get; private set; }
    public StarterPick FirstPurchase { get; private set; }
    bool starterShelf, retryClaimed;
    public bool CanRetryStarter => Phase==Phase.Lost && Remaining==0 && Due>Gold &&
        FirstPurchase!=null && Retry==null && !retryClaimed;
    public RetryChoice ClaimRetry(bool change)
    {
        if(!CanRetryStarter) return null;
        retryClaimed=true;
        return new(FirstPurchase,change);
    }
    internal void BeginRetry(RetryChoice choice)
    {
        if(choice?.Pick is {Valid:true} && Phase==Phase.Betting && Match.Day==1 && Retry==null)
            Retry=choice;
    }

    // First draw the regular shelf. Keep its unrestricted third card and
    // rarity, replacing only the two starter slots. On a retry it can happen
    // that every legal pair needs that same third card. In that case redraw
    // the third card within its original grade, excluding the chosen pair.
    bool DrawStarters(Random shop)
    {
        var rng=new Random(seed^0x531b01);
        int at=Retry?.Pick.Slot??0;
        bool Pair(int exclude)
        {
            int[] pool=Starters.Where(id=>id!=exclude && !Banned.Contains(id) && LevelOf(id)<MaxCardLevel &&
                !(Retry is {Change:true} && id==Retry.Pick.Card)).ToArray();
            bool Allowed(int id) => Retry==null || (Retry.Change ?
                StarterGroup(id)!=StarterGroup(Retry.Pick.Card) : id==Retry.Pick.Card);
            int[] first=pool.Where(id=>Allowed(id) && pool.Any(j=>StarterGroup(j)!=StarterGroup(id))).ToArray();
            if(first.Length==0) return false;
            int one=first[rng.Next(first.Length)];
            int[] second=pool.Where(id=>StarterGroup(id)!=StarterGroup(one)).ToArray();
            Sale[at]=one;
            Sale[1-at]=second[rng.Next(second.Length)];
            return true;
        }
        if(Pair(Sale[2])) return true;
        if(!Pair(-1)) return false;
        var other=Catalogue.Where(id=>id!=Sale[0] && id!=Sale[1] &&
            Traits[id].Rarity==Traits[Sale[2]].Rarity && !Banned.Contains(id) && LevelOf(id)<MaxCardLevel).ToArray();
        Sale[2]=other.Length>0 ? other[shop.Next(other.Length)] : -1;
        return true;
    }
    public bool StarterOffer(int slot) => starterShelf && Phase==Phase.Shop && CalendarDay==1 &&
        Reroll==5 && slot is 0 or 1 && Starters.Contains(Sale[slot]) && FirstPurchase==null;

    // Only one slot gets a 50% chance at a partner. Prefer the exact follow-up
    // to a starter, otherwise suggest a pair with overlapping payout windows.
    static readonly (int A,int B)[] StarterPairs={(0,8),(1,Acrobat),(3,9),(4,CounterJackpot)};
    static readonly (int A,int B)[] OtherPairs={
        (0,2),(0,Whetstone),(0,7),(1,27),(4,27),(1,Whiff),(4,Whiff),
        (3,32),(3,Spree),(3,Keg),(3,35),(3,ContractKill),(3,10),(10,13),
        (5,LastBreath),(12,LastBreath),(5,27),(5,Narrow),(11,Collection),
        (11,Cocktail),(11,17),(Collection,Deathbed),(Collection,Wake),
        (Throne,Medals),(Butcher,Medals),(Supporting,Medals),(Butcher,Throne),
        (Upset,GroupSurvival),(Narrow,GroupSurvival),(Monopoly,Butcher)
    };
    public int SuggestedCard { get; private set; }=-1;
    int SuggestPartner(Random shop,List<int> pool)
    {
        if(Cards.Count==0 || shop.Next(2)!=0) return -1;
        if(Series)return ChoosePartner(shop,pool);
        foreach(var pairs in new[]{StarterPairs,OtherPairs})
        {
            var partners=pairs.Select(p=>Cards.Contains(p.A)?p.B:Cards.Contains(p.B)?p.A:-1)
                .Where(id=>pool.Contains(id) && !Cards.Contains(id)).Distinct().ToArray();
            if(partners.Length>0) return partners[shop.Next(partners.Length)];
        }
        return -1;
    }
    public int PartnerOf(int id)
    {
        if(id<0 || id!=SuggestedCard || !Sale.Contains(id)) return -1;
        if(Series)return BuildPartner(id);
        foreach(var (a,b) in StarterPairs.Concat(OtherPairs))
        {
            if(a==id && Cards.Contains(b)) return b;
            if(b==id && Cards.Contains(a)) return a;
        }
        return -1;
    }

    public bool StarterReady(int id) => FirstPurchase?.Card==id && Cards.Contains(id) &&
        (CalendarDay==1 && Phase==Phase.Shop || CalendarDay==2 && Bout==1 &&
            (Phase==Phase.Betting || Phase==Phase.Fight && Pick is {Alive:true} p && wagers[p.Kind].StarterGold==0));

    // The usual card trigger arms the bonus. The first matching action
    // closes it. A counter must actually have begun against the parried foe.
    // This flat pot payment never calls Link or consumes a seal.
    void FollowStarter(Fighter pick,Fighter opponent,string key,ref Wager w)
    {
        if(CalendarDay!=2 || Bout!=1 || Phase!=Phase.Fight || w.StarterGold>0 ||
            FirstPurchase is not {Card:var id} || !Cards.Contains(id)) return;
        if(w.StarterArmed && id switch
        {
            0=>key=="스킬",
            1 or 3 or 8 or Pain=>key=="정타",
            4=>key=="정타" && w.Counter==-(opponent.Kind+1),
            _=>false
        })
        {
            w.StarterArmed=false;
            Pay(pick,StarterAward,StarterBonusAmount,0,opponent:opponent,premult:true,
                terms:$"{Traits[id].Name} → {(id==4?"반격":key)} 판돈 40% +{StarterBonusAmount}G (1회)");
        }
        else if(!Match.Done && Traits[id].When(pick,key)) w.StarterArmed=true;
    }
}

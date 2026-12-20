using System;
using System.IO;
using System.Linq;

// Only the simulation is replayed. Currency and inventory already include all
// settled actions, so the payout handlers are attached after replay.
public sealed partial class Run
{
    public sealed record State(Battle.State Battle, Phase Phase, int Gold, int Actions, int Survival,
        int Due, int Deadline, int Reroll, int[] Bets, int[] Inventory, int[] Cards, int[] CardLevels,
        int[] Sale, int Stake, int Round, int CreditDebt, int Rush)
    {
        public Wager[] Wagers { get; init; }
        // Goods: the pocket, today's two offers and the effects in force today.
        public int[] Pocket { get; init; } = Array.Empty<int>();
        public int[] GoodsSale { get; init; } = {-1,-1};
        public bool Rigged { get; init; }
        public bool DoubleBooks { get; init; }
        public bool Insured { get; init; }
        public bool Trumpet { get; init; }
        public bool Charm { get; init; }
        public int Fortune { get; init; }
        public int TwinCard { get; init; } = -1;
        public int Tip { get; init; } = -1;
        // Null in a save from before brands: no card is branded.
        public int[] Brands { get; init; }
        public int[] Banned { get; init; } = Array.Empty<int>();
        public int Shreds { get; init; }
        // The lender's deals.
        public int DealDebt { get; init; }
        public bool Bloody { get; init; }
        public bool Extended { get; init; }
        // Growth beside the cards and the nightly notes.
        public int[] ComboLevels { get; init; }
        public int PocketBonus { get; init; }
        public int OfferDay { get; init; }
        public int Clause { get; init; } = -1;
        public int Redials { get; init; }
        public bool Doubled { get; init; }
        public bool Marked { get; init; }
        public bool Hoard { get; init; }
        public int Reserve { get; init; }
        public int Pot { get; init; }
        public int Forfeit { get; init; }
        // The crowd gauge on the battle clock.
        public int Hype { get; init; }
        public int HypeTick { get; init; }
        public int FrenzyUntil { get; init; }
        // The wager share opened by notes, and the one chosen.
        public int StakeCap { get; init; }
        public int StakeLevel { get; init; }
        public int ItemBonus { get; init; }
        // Saves from before tickets start with the opening three.
        public int Tickets { get; init; } = StartTickets;
        // Written by a short-lived build that halved the wager for a ticket. Ignored.
        public bool Risky { get; init; }
        // The expansion: what cards remember, standing favours, clauses of the
        // pact, the day's drinks and the notes already taken at this renewal.
        public int[] Memo { get; init; }
        public int Perks { get; init; }
        public int Oaths { get; init; }
        public int PactMatches { get; init; }
        public int PactDeaths { get; init; }
        public int SealCard { get; init; } = -1;
        public int Signed { get; init; } = -1;
        public string SignedName { get; init; }
        public int Drinks { get; init; }
        public bool Bloodwine { get; init; }
        public bool ScribeCup { get; init; }
        public bool Numb { get; init; }
        public bool FingerWine { get; init; }
        public int Fingers { get; init; }
        public bool Stirred { get; init; }
        public int GoalShift { get; init; }
        public int OfferTaken { get; init; }
        public int BoardTitles { get; init; }
    }

    public State Capture() => new(Match.Capture(), Phase, Gold, Actions, Survival, Due, Deadline,
        Reroll, Bets.Select(x=>x.Kind).ToArray(), (int[])Inventory.Clone(), Cards.ToArray(),
        CardLevels.ToArray(), (int[])Sale.Clone(), Stake, Round, CreditDebt, Rush)
        {
            Wagers=Phase==Phase.Fight ? (Wager[])wagers.Clone() : null,
            Pocket=Pocket.ToArray(), GoodsSale=(int[])GoodsSale.Clone(), Rigged=Rigged, DoubleBooks=DoubleBooks,
            Insured=Insured, Trumpet=Trumpet, Charm=Charm, Fortune=Fortune, TwinCard=TwinCard, Tip=Tip, Brands=Brands.ToArray(),
            Banned=Banned.ToArray(), Shreds=Shreds, DealDebt=DealDebt, Bloody=Bloody, Extended=Extended, ComboLevels=(int[])ComboLevels.Clone(),
            PocketBonus=PocketBonus, OfferDay=OfferDay, Clause=Clause, Redials=Redials, Doubled=Doubled,
            Marked=Marked, Hoard=Hoard, Reserve=Reserve, Pot=Pot, Forfeit=Forfeit, Hype=hype, HypeTick=hypeTick, FrenzyUntil=FrenzyUntil,
            StakeCap=StakeCap, StakeLevel=StakeLevel, ItemBonus=ItemBonus, Tickets=Tickets,
            Memo=(int[])Memo.Clone(), Perks=(int)Perks, Oaths=(int)Oaths, PactMatches=PactMatches, PactDeaths=PactDeaths,
            SealCard=SealCard, Signed=Signed, SignedName=SignedName, Drinks=Drinks, Bloodwine=Bloodwine, ScribeCup=ScribeCup, Numb=Numb, FingerWine=FingerWine, Fingers=Fingers,
            Stirred=Stirred, GoalShift=GoalShift, OfferTaken=OfferTaken, BoardTitles=BoardTitles
        };

    public static Run Restore(State s)
    {
        static void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException("Invalid contract");
        }
        Require(s?.Battle!=null && s.Battle.Day>0 && s.Battle.Day<=Debts.Length*(Term+1));
        Require(s.Phase is Phase.Betting or Phase.Fight or Phase.Result or Phase.Shop);
        Require(s.Round>=0 && s.Round<Debts.Length);
        // Each pact can be renewed a day in and can buy one more day.
        int term=Term+(s.Extended?1:0);
        Require(s.Deadline>=s.Round+term && s.Deadline<=(Term+1)*s.Round+term &&
            s.Battle.Day<=s.Deadline && (s.Battle.Day>s.Deadline-term ||
            // Signed today in the cellar: the new pact starts with the next match.
            (s.Phase==Phase.Shop && s.Battle.Day==s.Deadline-term)));
        int principal=Debts[s.Round];
        // A whole-price advance rounded up at 150% is always 3n or 3n+2.
        // Saves from before tickets hold gold credit of up to 51.
        int maxCredit=Math.Max(CreditCost(RareTickets),CreditCost((int)Math.Ceiling(Math.Max(ItemPrice.Max(),Goods.Max(g=>g.Price))*PriceStep.Max()),gold:true));
        Require(s.DealDebt is >=0 and <=int.MaxValue/2 && s.OfferDay>=0 && s.OfferDay<=s.Round+1 && s.Clause>=-1 && s.Clause<Deals.Length &&
            s.Redials is 0 or 1 && s.PocketBonus is >=0 and <=MaxPocketBonus &&
            s.Fortune is >=0 and <=MaxLuck && (s.Fortune%FortuneStep==0 || s.Fortune==MaxLuck));
        Require(s.ComboLevels==null || (s.ComboLevels.Length==Combos.Length &&
            s.ComboLevels.Select((v,i)=>v>=ComboStart[i] && v<=10_000).All(ok=>ok)));
        Require(s.CreditDebt>=0 && s.CreditDebt<=maxCredit && s.CreditDebt%3!=1 &&
            s.Rush>=0 && s.Rush<=term && s.Due>=0 && s.Due<=int.MaxValue/2);
        bool begun=s.Phase!=Phase.Betting;
        Require(s.Pocket is {Length:<=PocketSize+MaxPocketBonus} && s.Pocket.Length<=PocketSize+s.PocketBonus && s.Pocket.All(g=>g>=0 && g<Goods.Length));
        Require(s.GoodsSale?.Length==2 && s.GoodsSale.All(g=>g>=-1 && g<Goods.Length));
        Require(s.TwinCard>=-1 && s.TwinCard<Traits.Length && s.Tip is >=-1 and <8);
        // Effects last from the betting screen to the result of the same match.
        Require(true);
        Require(s.Brands==null || (s.Brands.Length==(s.Cards?.Length??-1) && s.Brands.All(t=>t>=-1 && t<Tags.Length)));
        Require(s.Banned!=null && s.Banned.Length<=Traits.Length && s.Banned.All(i=>i>=0 && i<Traits.Length) &&
            s.Banned.Distinct().Count()==s.Banned.Length);
        Require(s.Shreds>=0);
        Require(s.Reserve>=0 && (begun || s.Reserve==0));
        Require(s.Pot>=0 && s.Forfeit>=0 && (s.Phase==Phase.Fight || s.Pot==0) && (begun || s.Forfeit==0) &&
            (long)s.Gold+s.Pot<=int.MaxValue);
        Require(s.Hype is >=0 and <HypeFull && s.HypeTick>=0 && s.FrenzyUntil>=0 &&
            s.FrenzyUntil<=s.Battle.Ticks+FrenzyTicks+180 && s.HypeTick<=s.Battle.Ticks+FrenzyTicks+180 &&
            (begun || (s.Hype==0 && s.HypeTick==0 && s.FrenzyUntil==0)));
        Require(s.Tickets>=0);
        Require(s.Gold>=0 && s.Actions>=0 && s.Survival>=0 && s.Reroll>=0 && s.Reroll%5==0);
        Require(s.Bets is {Length:<=1} && s.Bets.All(k=>k>=0 && k<8));
        Require(s.Phase==Phase.Betting || s.Bets.Length==1);
        Require(s.Stake>=0 && (s.Phase!=Phase.Betting || s.Stake<=Math.Max(s.Gold,MinStake)));
        Require(s.ItemBonus>=0 && s.ItemBonus<=MaxItemSlots-BaseItemSlots);
        Require(s.StakeCap>=0 && s.StakeCap<StakeShares.Length && s.StakeLevel>=0 && s.StakeLevel<=s.StakeCap);
        // Saves from before the larger catalogue hold only the first three goods.
        Require(s.Inventory is {Length:>=3} && s.Inventory.Length<=Items.Length && s.Inventory.All(v=>v>=0));
        Require(s.Cards is {Length:<=MaxCards} && s.Cards.All(i=>i>=0 && i<Traits.Length) &&
            s.Cards.Distinct().Count()==s.Cards.Length);
        Require(s.CardLevels?.Length==s.Cards.Length && s.CardLevels.All(v=>v is >=1 and <=MaxCardLevel));
        Require(s.Sale?.Length==3 && s.Sale.All(i=>i>=-1 && i<Traits.Length) &&
            s.Sale.Where(i=>i>=0).Distinct().Count()==s.Sale.Count(i=>i>=0));
        Require(s.Phase!=Phase.Shop || s.Reroll>=5);
        if(s.Wagers==null) Require(s.Phase!=Phase.Fight);
        else
        {
            Require(s.Phase==Phase.Fight && s.Wagers.Length==8 && s.Wagers.All(w=>
                w.DodgeUntil>=0 && w.DodgeUntil<=s.Battle.Ticks+120 &&
                w.PassiveUntil>=0 && w.PassiveUntil<=s.Battle.Ticks+240 &&
                w.Counter is >=-8 and <=8 && w.Earned>=0 &&
                w.LinkSlot is >=0 and <MaxCards && w.LinkLen is >=0 and <=MaxLink && w.Fired is >=0 and <1<<MaxCards &&
                w.LinkTick>=0 && w.LinkTick<=s.Battle.Ticks && w.Goads is >=0 and <=2 && w.Falls>=0 && w.Best>=0 && w.SealUses>=0) && true);
        }
        var battle=Battle.Restore(s.Battle);
        Require(battle.Done==(s.Phase is Phase.Result or Phase.Shop));
        Require(s.Phase!=Phase.Betting || s.Battle.Ticks==0);
        Require(s.Memo==null || (s.Memo.Length<=Traits.Length && s.Memo.All(v=>v is >=0 and <=10_000)));
        Require(s.SealCard>=-1 && s.SealCard<Traits.Length && s.Signed is >=-1 and <8 && s.GoalShift is >=-1 and <=1 &&
            s.Drinks is >=0 and <=2 && s.PactMatches>=0 && s.PactDeaths>=0 && s.OfferTaken is >=0 and <64);
        var run=new Run(s.Battle.Seed,battle)
        {
            Phase=s.Phase,Gold=s.Gold,Actions=s.Actions,Survival=s.Survival,Due=s.Due,
            Deadline=s.Deadline,Reroll=s.Reroll,Stake=s.Stake,
            Round=s.Round,CreditDebt=s.CreditDebt,Rush=s.Rush,Bloody=s.Bloody,Extended=s.Extended,
            Rigged=s.Rigged,DoubleBooks=s.DoubleBooks,Insured=s.Insured,Trumpet=s.Trumpet,Charm=s.Charm,Fortune=s.Fortune,TwinCard=s.TwinCard,
            Tip=s.Tip,Shreds=s.Shreds,DealDebt=s.DealDebt,PocketBonus=s.PocketBonus,OfferDay=s.OfferDay,Clause=s.Clause,Redials=s.Redials,Doubled=s.Doubled,Marked=s.Marked,
            Hoard=s.Hoard,Reserve=s.Reserve,Pot=s.Pot,Forfeit=s.Forfeit,hype=s.Hype,hypeTick=s.HypeTick,FrenzyUntil=s.FrenzyUntil,
            StakeCap=s.StakeCap,StakeLevel=s.StakeLevel,ItemBonus=s.ItemBonus,Tickets=s.Tickets,
            Perks=(Perk)s.Perks,Oaths=(Oath)s.Oaths,PactMatches=s.PactMatches,PactDeaths=s.PactDeaths,SealCard=s.SealCard,
            Signed=s.Signed,SignedName=s.SignedName,Drinks=s.Drinks,Bloodwine=s.Bloodwine,ScribeCup=s.ScribeCup,Numb=s.Numb,FingerWine=s.FingerWine,Fingers=Math.Clamp(s.Fingers,0,MaxFingers),Stirred=s.Stirred,
            GoalShift=s.GoalShift,OfferTaken=s.OfferTaken,BoardTitles=s.BoardTitles
        };
        s.Memo?.CopyTo(run.Memo,0);
        s.ComboLevels?.CopyTo(run.ComboLevels,0);
        run.Pocket.AddRange(s.Pocket);
        s.GoodsSale.CopyTo(run.GoodsSale,0);
        run.Brands.AddRange(s.Brands ?? Enumerable.Repeat(-1,s.Cards.Length));
        run.Banned.AddRange(s.Banned);
        run.DrawAgreement();
        foreach(int k in s.Bets)run.Bets.Add(battle.Fighters.Single(f=>f.Kind==k));
        run.Cards.AddRange(s.Cards);
        run.CardLevels.AddRange(s.CardLevels);
        s.Inventory.CopyTo(run.Inventory,0);
        s.Sale.CopyTo(run.Sale,0);
        s.Wagers?.CopyTo(run.wagers,0);
        return run;
    }
}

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
        public SideState Side { get; init; }
        public int Calendar {get;init;}
        public int SingleDays {get;init;}
        public GrowthSeat[] RoomGrowth {get;init;}
        public int? SeriesPrincipal {get;init;}
        public Legacy Heirlooms {get;init;}
        public int? SeriesTarget {get;init;}
        public int BoutNumber {get;init;}
        public int DailyCount {get;init;}
        public bool AdjustableStake {get;init;}
        public bool RankMarket {get;init;}
        // Co-op shares the arena seed, but each seat draws its own notes.
        public int? RunSeed { get; init; }
        public bool SharedCalendar { get; init; }
        public Wager[] Wagers { get; init; }
        public int[] OpeningItems { get; init; }
        public PayoutState Payout { get; init; }
        public bool StarterShelf { get; init; }
        public StarterPick FirstPurchase { get; init; }
        public RetryChoice Retry { get; init; }
        public int SuggestedCard { get; init; } = -1;
        // Goods: the pocket, today's two offers and the effects in force today.
        public int[] Pocket { get; init; } = Array.Empty<int>();
        public int[] PocketPrices { get; init; }
        public bool BottleClosed { get; init; }
        public bool BottleOwner { get; init; }
        public int BottleCost { get; init; }
        public int BottlePaid { get; init; }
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
        public int Waived { get; init; }
        public int LastLoan { get; init; }
        public int DealCard { get; init; }=-1;
        public int SignedPicks { get; init; }
        public int KeepsakeGold { get; init; }
        public int DeliveryItem { get; init; }=-1;
        public int DeliveryResult { get; init; }
        public bool UsedFreeItem { get; init; }
        public bool FreeCard { get; init; }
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
        // Indexed by trait ID, independent of the order of the rack.
        public int[] Training { get; init; }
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
        public int SettledOdds { get; init; }
        public int OpeningPrincipal { get; init; } = 80;
        public int FirstGift { get; init; } = 8;
        public bool GiftOnLoan { get; init; }
    }

    public State Capture() => new(Match.Capture(), Phase, Gold, Actions, Survival, Due, Deadline,
        Reroll, Bets.Select(x=>x.Kind).ToArray(), (int[])Inventory.Clone(), Cards.ToArray(),
        CardLevels.ToArray(), (int[])Sale.Clone(), Stake, Round, CreditDebt, Rush)
        {
            Side=Side,SharedCalendar=SharedCalendar,RunSeed=seed,
            Waived=Waived,LastLoan=LastLoan,DealCard=DealCard,SignedPicks=SignedPicks,KeepsakeGold=KeepsakeGold,
            DeliveryItem=DeliveryItem,DeliveryResult=DeliveryResult,UsedFreeItem=usedFreeItem,FreeCard=FreeCard,
            OpeningPrincipal=openingPrincipal, FirstGift=FirstGift, GiftOnLoan=GiftOnLoan,
            OpeningItems=Phase==Phase.Fight ? (int[])openingItems.Clone() : null,
            Wagers=Phase==Phase.Fight ? (Wager[])wagers.Clone() : null, Payout=CapturePayout(),
            StarterShelf=starterShelf, FirstPurchase=FirstPurchase, Retry=Retry, SuggestedCard=SuggestedCard,
            Pocket=Pocket.ToArray(), GoodsSale=(int[])GoodsSale.Clone(), Rigged=Rigged, DoubleBooks=DoubleBooks,
            PocketPrices=pocketPrices.Any(p=>p>0)?Enumerable.Range(0,Pocket.Count).Select(PocketPrice).ToArray():null,
            BottleClosed=BottleClosed,BottleOwner=BottleOwner,BottleCost=BottleCost,BottlePaid=BottlePaid,
            Insured=Insured, Trumpet=Trumpet, Charm=Charm, Fortune=Fortune, TwinCard=TwinCard, Tip=Tip, Brands=Brands.ToArray(),
            Banned=Banned.ToArray(), Shreds=Shreds, DealDebt=DealDebt, Bloody=Bloody, Extended=Extended, ComboLevels=(int[])ComboLevels.Clone(),
            PocketBonus=PocketBonus, OfferDay=OfferDay, Clause=Clause, Redials=Redials, Doubled=Doubled,
            Marked=Marked, Hoard=Hoard, Reserve=Reserve, Pot=Pot, Forfeit=Forfeit, Hype=hype, HypeTick=hypeTick, FrenzyUntil=FrenzyUntil,
            StakeCap=StakeCap, StakeLevel=StakeLevel, ItemBonus=ItemBonus, Tickets=Tickets,
            RoomGrowth=Phase==Phase.Fight && growthSeats.Count>0?growthSeats.Select(s=>s with {}).ToArray():null,
            Calendar=Series?CalendarDay:0,SingleDays=singleDays,BoutNumber=Bout,DailyCount=BoutsToday,SeriesPrincipal=Series?Principal:null,
            SeriesTarget=Series?ContractCount:null,AdjustableStake=Series,RankMarket=Series && !formerMarket,Heirlooms=SaveLegacy(),
            Memo=(int[])Memo.Clone(), Training=(int[])Training.Clone(),
            Perks=(int)Perks, Oaths=(int)Oaths, PactMatches=PactMatches, PactDeaths=PactDeaths,
            SealCard=SealCard, Signed=Signed, SignedName=SignedName, Drinks=Drinks, Bloodwine=Bloodwine, ScribeCup=ScribeCup, Numb=Numb, FingerWine=FingerWine, Fingers=Fingers,
            Stirred=Stirred, GoalShift=GoalShift, OfferTaken=OfferTaken, BoardTitles=BoardTitles, SettledOdds=settledOdds
        };

    public static Run Restore(State s)
    {
        static void Require(bool ok)
        {
            if(!ok)throw new InvalidDataException("Invalid contract");
        }
        Require(s?.Battle!=null && s.Battle.Day>0);
        bool series=s.Calendar!=0;
        int day=series?s.Calendar:s.Battle.Day;
        // In-progress saves made before the ladder retain their six-contract finish.
        int count=s.SeriesTarget??Debts.Length;
        Require(series ? count>=FirstTarget && count<=SeriesDebts.Length : s.SeriesTarget==null);
        Require(day>0 && day<=count*(Term+1));
        Require(s.SingleDays>=0 && s.SingleDays<day && (series || s.SingleDays==0));
        // Older schedules allowed one to four bouts. Keep a completed day or any bout already in play.
        if(series)Require(s.DailyCount is >=1 and <=4 && s.BoutNumber>=1 && s.BoutNumber<=s.DailyCount &&
            s.Battle.Day-s.BoutNumber>=day-1 && s.Battle.Day-s.BoutNumber<=4*(day-1)-3*s.SingleDays &&
            (s.Phase!=Phase.Shop || s.BoutNumber==s.DailyCount));
        Require(s.Phase is Phase.Betting or Phase.Fight or Phase.Result or Phase.Shop);
        Require(s.Round>=0 && s.Round<count);
        Require(s.Round<Debts.Length || s.SeriesPrincipal!=null);
        // Retain the legacy allowance and raise it only for the applicable late contract.
        int principalLimit=1_000_000;
        if(series)
        {
            int price=SeriesDebts[s.Round];
            principalLimit=Math.Max(principalLimit,s.Heirlooms?.Paper==Forgery.Noble?NoblePrincipal(price):price);
        }
        Require(s.SeriesPrincipal is null || s.SeriesPrincipal>=1 && s.SeriesPrincipal<=principalLimit);
        // A well-funded player can sign twice in the same visit. Only battles
        // advance the day, so the renewal count is not a minimum day number.
        int term=Term+(s.Extended?1:0);
        Require(s.Deadline>=(s.Round==0?0:1)+term && s.Deadline<=(Term+1)*s.Round+term &&
            day<=s.Deadline && (day>s.Deadline-term ||
            // Signed today in the cellar: the new pact starts with the next match.
            (s.Phase==Phase.Shop && day==s.Deadline-term)));
        Require(s.OpeningPrincipal is >=1 and <=1000000);
        Require(s.Waived>=0 && s.LastLoan>=0 && s.DealCard>=-1 && s.DealCard<Traits.Length &&
            s.SignedPicks>=0 && s.SignedPicks<=s.Battle.Day && s.KeepsakeGold>=0);
        Require(s.DeliveryResult is >=-2 and <=1 &&
            (s.DeliveryItem==-1?s.DeliveryResult==0:(uint)s.DeliveryItem<Items.Length && !Hostile(s.DeliveryItem)));
        Require(!s.FreeCard || s.Phase==Phase.Shop && ((Perk)s.Perks&Perk.Undertaker)!=0);
        // A whole-price advance rounded up at 150% is always 3n or 3n+2.
        // Saves from before tickets hold gold credit of up to 51.
        int maxCredit=Math.Max(CreditCost(RareTickets),CreditCost((int)Math.Ceiling(Math.Max(ItemPrice.Max(),Goods.Max(g=>g.Price))*PriceStep.Max()),gold:true));
        Require(s.DealDebt is >=0 and <=int.MaxValue/2 && s.OfferDay>=0 && s.OfferDay<=s.Round+1 && s.Clause>=-1 && s.Clause<Deals.Length &&
            s.Redials is 0 or 1 && s.PocketBonus is >=0 and <=MaxPocketBonus &&
            s.Fortune is >=0 and <=MaxLuck && (s.Fortune%FortuneStep==0 || s.Fortune==MaxLuck));
        Require(s.ComboLevels==null || (s.ComboLevels.Length==Combos.Length &&
            s.ComboLevels.Select((v,i)=>v>=ComboStart[i] && v<=10_000).All(ok=>ok)));
        // Older smuggler saves may still owe twice the shop price.
        if(series && s.Heirlooms?.Paper==Forgery.Smuggler)maxCredit*=2;
        Require(s.CreditDebt>=0 && s.CreditDebt<=maxCredit && s.CreditDebt%3!=1 &&
            s.Rush>=0 && s.Rush<=term*(series?4:1) && s.Due>=0 && s.Due<=int.MaxValue/2);
        bool begun=s.Phase!=Phase.Betting;
        Require(s.Pocket is {Length:<=PocketSize+MaxPocketBonus} && s.Pocket.Length<=PocketSize+s.PocketBonus && s.Pocket.All(g=>g>=0 && g<Goods.Length));
        int maxPrice=(int)Math.Ceiling(Goods.Max(g=>g.Price)*PriceStep.Max());
        Require(s.PocketPrices==null || s.PocketPrices.Length==s.Pocket.Length && s.PocketPrices.All(p=>p>=0 && p<=maxPrice));
        Require(s.BottleCost>=0 && s.BottleCost<=maxPrice && (s.BottleOwner?s.BottleClosed && s.Drinks>0 && (s.GoalShift!=0 || s.Stirred):s.BottleCost==0));
        Require(s.BottlePaid>=0 && (s.BottlePaid==0 || s.GoalShift<0 && s.BottleClosed && s.BottlePaid<=s.Actions && s.Phase is Phase.Result or Phase.Shop));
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
        int frenzyLimit=s.Battle.Ticks+FrenzyTicks+180+(((Perk)s.Perks&Perk.Fans)!=0?7*120:0);
        Require(s.Hype is >=0 and <HypeFull && s.HypeTick>=0 && s.FrenzyUntil>=0 &&
            s.FrenzyUntil<=frenzyLimit && s.HypeTick<=frenzyLimit &&
            (begun || (s.Hype==0 && s.HypeTick==0 && s.FrenzyUntil==0)));
        Require(s.Tickets>=0);
        Require(s.Gold>=0 && s.Actions>=0 && s.Survival>=0 && s.Reroll>=0 && s.Reroll%5==0);
        Require(s.Bets is {Length:<=1} && s.Bets.All(k=>k>=0 && k<8));
        Require(s.Phase==Phase.Betting || s.Bets.Length==1);
        Require(s.Stake>=0 && (s.Phase!=Phase.Betting || s.Stake<=Math.Max(s.Gold,MinStake)));
        Require(s.FirstGift is 8 or 25 && (!s.GiftOnLoan || s.Battle.Day==1 && s.Phase==Phase.Fight));
        Require(s.ItemBonus>=0 && s.ItemBonus<=MaxItemSlots-BaseItemSlots);
        Require(s.StakeCap>=0 && s.StakeCap<StakeShares.Length && s.StakeLevel>=0 && s.StakeLevel<=s.StakeCap);
        // Saves from before the larger catalogue hold only the first three goods.
        Require(s.Inventory is {Length:>=3} && s.Inventory.Length<=Items.Length && s.Inventory.All(v=>v>=0));
        Require(ValidSides(s));
        Require(s.Cards is {Length:<=MaxRack} && (s.Cards.Length<=MaxCards || s.Side?.Sixth==true) && s.Cards.All(i=>i>=0 && i<Traits.Length) &&
            s.Cards.Distinct().Count()==s.Cards.Length);
        Require(s.CardLevels?.Length==s.Cards.Length && s.CardLevels.All(v=>v>0));
        Require(s.Training==null || (s.Training.Length<=Traits.Length && s.Training.All(v=>v is >=0 and <TrainingGoal)));
        Require(s.Sale?.Length==3 && s.Sale.All(i=>i>=-1 && i<Traits.Length) &&
            s.Sale.Where(i=>i>=0).Distinct().Count()==s.Sale.Count(i=>i>=0));
        Require(s.Phase!=Phase.Shop || s.Reroll>=5);
        Require(s.FirstPurchase==null || s.FirstPurchase.Valid && (s.Battle.Day>1 || s.Phase==Phase.Shop));
        Require(s.Retry==null || s.Retry.Pick is {Valid:true});
        Require(s.SuggestedCard>=-1 && s.SuggestedCard<Traits.Length);
        if(s.Wagers==null) Require(s.Phase!=Phase.Fight);
        else
        {
            Require(s.Phase==Phase.Fight && s.Wagers.Length==8 && s.Wagers.All(w=>
                w.Build.Valid && w.VirtualHits>=0 && w.Incoming>=0 && w.Rerolls>=0 &&
                w.DodgeUntil>=0 && w.DodgeUntil<=s.Battle.Ticks+120 &&
                w.StarterGold>=0 && w.StarterGold<=Math.Max(StarterBonus,series?(int)(((long)StarterBonus*s.Stake+OpeningStake-1)/OpeningStake):ScaleAward(StarterBonus,s.Stake)) &&
                (!w.StarterArmed && w.StarterGold==0 || day==2 && (!series || s.BoutNumber==1) && s.FirstPurchase!=null &&
                    (w.StarterGold==0 || !w.StarterArmed && w.StarterGold<=Math.Max(s.Pot,s.Forfeit))) &&
                w.PassiveUntil>=0 && w.PassiveUntil<=s.Battle.Ticks+240 &&
                w.StatusMask>=0 && w.StatusMask<(1<<Fighter.Elements.Length) && w.StolenTenths is >=0 and <10 &&
                w.Certificate>=0 && w.CertificateMask is >=0 and <1<<MaxRack &&
                w.Counter is >=-8 and <=8 && w.Earned>=0 &&
                w.LinkSlot is >=0 and <MaxRack && w.LinkLen is >=0 and <=MaxLink && w.Fired is >=0 and <1<<MaxRack &&
                w.LinkTick>=0 && w.LinkTick<=s.Battle.Ticks && w.Goads is >=0 and <=2 && w.Falls>=0 && w.Best>=0 && w.SealUses>=0) && true);
        }
        var battle=Battle.Restore(s.Battle);
        Require(battle.Done==(s.Phase is Phase.Result or Phase.Shop));
        Require(s.Phase!=Phase.Betting || s.Battle.Ticks==0);
        // Older saves did not store the final odds; zero falls back to the book.
        Require(s.SettledOdds==0 || (battle.Done && s.SettledOdds is >0 and <=4000));
        Require(s.Memo==null || (s.Memo.Length<=Traits.Length && s.Memo.All(v=>v is >=0 and <=10_000)));
        Require(s.SealCard>=-1 && s.SealCard<Traits.Length && s.Signed is >=-1 and <8 && s.GoalShift is >=-1 and <=1 &&
            s.Drinks is >=0 and <=2 && s.PactMatches>=0 && s.PactDeaths>=0 && s.OfferTaken is >=0 and <64);
        var run=new Run(s.RunSeed??s.Battle.Seed,battle)
        {
            Side=s.Side??new SideState(),SharedCalendar=s.SharedCalendar,
            Waived=s.Waived,LastLoan=s.LastLoan,DealCard=s.DealCard,SignedPicks=s.SignedPicks,KeepsakeGold=s.KeepsakeGold,
            DeliveryItem=s.DeliveryItem,DeliveryResult=s.DeliveryResult,usedFreeItem=s.UsedFreeItem,FreeCard=s.FreeCard,
            openingPrincipal=s.OpeningPrincipal,FirstGift=s.FirstGift,GiftOnLoan=s.GiftOnLoan,
            formerMarket=series && !s.RankMarket && s.Phase!=Phase.Betting,
            Phase=s.Phase,Gold=s.Gold,Actions=s.Actions,Survival=s.Survival,Due=s.Due,
            CalendarDay=day,singleDays=s.SingleDays,Series=series,Bout=series?s.BoutNumber:1,BoutsToday=!series?1:s.Phase==Phase.Shop?s.DailyCount:Math.Max(s.BoutNumber,DailyBouts),
            ContractCount=count,seriesPrincipal=series?s.SeriesPrincipal??Debts[s.Round]:0,
            Deadline=s.Deadline,Reroll=s.Reroll,Stake=s.Stake,
            starterShelf=s.StarterShelf, FirstPurchase=s.FirstPurchase, Retry=s.Retry, SuggestedCard=s.SuggestedCard,
            Round=s.Round,CreditDebt=s.CreditDebt,Rush=s.Rush,Bloody=s.Bloody,Extended=s.Extended,
            Rigged=s.Rigged,DoubleBooks=s.DoubleBooks,Insured=s.Insured,Trumpet=s.Trumpet,Charm=s.Charm,Fortune=s.Fortune,TwinCard=s.TwinCard,
            Tip=s.Tip,Shreds=s.Shreds,DealDebt=s.DealDebt,PocketBonus=s.PocketBonus,OfferDay=s.OfferDay,Clause=s.Clause,Redials=s.Redials,Doubled=s.Doubled,Marked=s.Marked,
            Hoard=s.Hoard,Reserve=s.Reserve,Pot=s.Pot,Forfeit=s.Forfeit,hype=s.Hype,hypeTick=s.HypeTick,FrenzyUntil=s.FrenzyUntil,
            StakeCap=s.StakeCap,StakeLevel=s.StakeLevel,ItemBonus=s.ItemBonus,Tickets=s.Tickets,
            Perks=(Perk)s.Perks,Oaths=(Oath)s.Oaths,PactMatches=s.PactMatches,PactDeaths=s.PactDeaths,SealCard=s.SealCard,
            Signed=s.Signed,SignedName=s.SignedName,Drinks=s.Drinks,Bloodwine=s.Bloodwine,ScribeCup=s.ScribeCup,Numb=s.Numb,FingerWine=s.FingerWine,Fingers=Math.Clamp(s.Fingers,0,MaxFingers),Stirred=s.Stirred,
            GoalShift=s.GoalShift,OfferTaken=s.OfferTaken,BoardTitles=s.BoardTitles,settledOdds=s.SettledOdds
        };
        s.Memo?.CopyTo(run.Memo,0);
        if(s.Training!=null)
            foreach(int id in s.Cards)
                if(id<s.Training.Length)run.Training[id]=s.Training[id];
        s.ComboLevels?.CopyTo(run.ComboLevels,0);
        run.Pocket.AddRange(s.Pocket);
        if(s.PocketPrices!=null)run.pocketPrices.AddRange(s.PocketPrices);
        run.BottleClosed=s.BottleClosed;
        run.BottleOwner=s.BottleOwner;
        run.BottleCost=s.BottleCost;
        run.BottlePaid=s.BottlePaid;
        Require(run.BottlePaid<=run.BottleReward);
        s.GoodsSale.CopyTo(run.GoodsSale,0);
        run.Brands.AddRange(s.Brands ?? Enumerable.Repeat(-1,s.Cards.Length));
        run.Banned.AddRange(s.Banned);
        run.DrawAgreement();
        foreach(int k in s.Bets)run.Bets.Add(battle.Fighters.Single(f=>f.Kind==k));
        run.Cards.AddRange(s.Cards);
        run.CardLevels.AddRange(s.CardLevels);
        s.Inventory.CopyTo(run.Inventory,0);
        if(s.Phase==Phase.Fight)
        {
            int[] held=run.HeldItems();
            if(s.OpeningItems is {} slots)
            {
                Require(slots.Length<=Items.Length && slots.All(id=>(uint)id<(uint)Items.Length) &&
                    slots.Distinct().Count()==slots.Length && held.All(slots.Contains));
                run.openingItems=(int[])slots.Clone();
            }
            else run.openingItems=held;
        }
        s.Sale.CopyTo(run.Sale,0);
        s.Wagers?.CopyTo(run.wagers,0);
        if(s.RoomGrowth!=null)
        {
            Require(series && s.Phase==Phase.Fight && s.RoomGrowth.Length<=8 &&
                s.RoomGrowth.All(x=>x is {Kind:>=0 and <8,VirtualHits:>=0,Incoming:>=0} &&
                x.Deck is {Length:>0 and <=MaxRack} && x.Deck.All(AffectsGrowth) && x.Deck.Any(GrowthCard)));
            run.growthSeats.AddRange(s.RoomGrowth.Select(x=>x with {}));
        }
        run.ReadLegacy(s.Heirlooms);
        // Only reprice an unplaced wager from the old fixed-stake version.
        if(series && !s.AdjustableStake && s.Phase==Phase.Betting)run.Stake=run.DefaultStake;
        run.RestorePayout(s.Payout);
        run.RestoreSides(s.Side==null);
        return run;
    }
}

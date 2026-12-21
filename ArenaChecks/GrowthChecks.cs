using System.Text.Json;

static class GrowthChecks
{
    static void Check(bool value,string message)
    {
        if(!value)throw new InvalidOperationException("Growth: "+message);
    }
    static Run Reload(Run r) =>
        Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));

    static Run Equip(int seed,int[] cards,int[] levels) =>
        Run.Restore(new Run(seed).Capture() with {Cards=cards,CardLevels=levels,Brands=null,StakeCap=2});

    static void Emit(Run r,string key) =>
        r.Match.OnEvent(r.Pick,r.Match.Fighters.First(f=>f!=r.Pick),key,0);

    public static void RunAll()
    {
        // Exercise three different matches, including checkpointing and a slot swap.
        // A skill, a stake modifier and an inert shop card share the rack.
        var r=Equip(347,new[]{8,Run.Cautious,61},new[]{6,1,1});
        for(int day=1;day<=Run.TrainingGoal;day++)
        {
            if(day==2)Check(r.SwapCards(0,2),"reorder");
            int slot=r.Cards.IndexOf(8);
            r.Bet(r.Match.Fighters.MinBy(f=>f.Power));
            r.SetStake(r.StakeFloor);
            r.Start();
            Check(r.TrainingMask==0 && r.CardValue(slot)==44,"previous receipt leaked into fight");
            for(int j=0;j<20;j++)Emit(r,"스킬");
            int expectedMask=(1<<slot)|2;
            Check(r.TrainingMask==expectedMask && r.FiredMask==1<<slot &&
                r.Training[8]==day-1 && r.LevelOf(8)==6,"pending must not alter combo or wage");
            r=Reload(r);
            Check(r.TrainingMask==expectedMask,"mid-match resume");
            var control=Reload(r);
            Array.Clear(control.Training);
            control.Step(120);
            r.Step(120);
            int marks=day%Run.TrainingGoal;
            Check(r.Phase==Phase.Result && r.Training[8]==marks && r.Training[Run.Cautious]==marks &&
                r.Training[61]==0 && r.TrainingMask==expectedMask,"distinct activation, inactive card");
            Check(r.RawPot==control.RawPot && r.Gold==control.Gold,"settlement cannot pay at tomorrow's level");
            Check(r.RaisedMask==(marks==0?expectedMask:0),"level-up receipt");
            var saved=Reload(r);
            saved.Step(120);
            Check(saved.RaisedMask==r.RaisedMask && saved.Training.SequenceEqual(r.Training) &&
                saved.CardLevels.SequenceEqual(r.CardLevels),"settlement replay");
            if(day<Run.TrainingGoal){r.OpenShop();r.Advance();}
        }
        Check(r.LevelOf(8)==7 && r.CardValue(r.Cards.IndexOf(8))==52 && r.LevelOf(Run.Cautious)==2,
            "new level past six");

        // Cover both survival and death, including receipt-only and death-only cards.
        bool death=false,survival=false;
        for(int seed=1;seed<=80 && !(death && survival);seed++)
        {
            var a=Equip(seed,new[]{8,21,51,Run.HighRoller,31},new[]{6,5,1,1,1});
            a.Bet(a.Match.Fighters[0]);
            a.SetStake(a.Gold);
            a.Start();
            Emit(a,"스킬");
            a.Step(120);
            Check(a.Training[8]==1 && a.Training[Run.HighRoller]==1 && a.Training[31]==0,"paid slots train once");
            if(!a.Pick.Alive)
            {
                death=true;
                Check(a.Training[21]==1 && a.Training[51]==0 && a.Actions>=a.Forfeit*60L/100+a.TotalStake/10,
                    "death recovery and stake bonus");
            }
            else if(a.TableBonus>0)
            {
                survival=true;
                Check(a.Training[21]==0 && a.Training[51]==1,"settlement multiplier");
            }
        }
        Check(death && survival,"survival and death fixtures");

        // A spent powder keg in front of a leveled card must not steal or shift its seal.
        var keg=Equip(122,new[]{34,8,4,31},new[]{1,6,1,1});
        keg.Training[34]=keg.Training[8]=2;
        keg.Bet(keg.Match.Fighters[0]);keg.Start();
        Emit(keg,"스킬");Emit(keg,"패링");
        for(int i=0;i<5;i++)Emit(keg,"처치");
        keg.Step(120);
        Check(!keg.Cards.Contains(34) && keg.Training[34]==0 && keg.Training[31]==1 &&
            keg.TrainingMask==7 && keg.RaisedMask==1 && keg.LevelOf(8)==7,"consumed card and ticket award");

        // A high all-in modifier must survive the old payout factor validation.
        var high=Equip(720,new[]{8,Run.AllFunds,4},new[]{100,100_000,1});
        high.Bet(high.Match.Fighters[0]);high.SetStake(high.Gold);high.Start();
        Emit(high,"스킬");Emit(high,"패링");
        Check(high.CardValue(0)==796 && high.ChainFactor>10009 && Reload(high).Pot==high.Pot,"high-level factor");
        Check(Run.LevelRate(int.MaxValue)==int.MaxValue && high.CardValueAtLevel(0,int.MaxValue)==int.MaxValue,
            "no overflow");
        Console.WriteLine("Growth OK | 3 matches, defeat, support, wager, ticket and table cards, receipts, restart, high ranks");
    }
}

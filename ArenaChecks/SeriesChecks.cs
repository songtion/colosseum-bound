static class SeriesChecks
{
    public static void RunAll()
    {
        var plans=new HashSet<string>();
        for(int seed=0;seed<400 && plans.Count<10;seed++)
        {
            var r=new Run(seed).BeginSeries();
            if(!plans.Add(r.FixtureList))continue;
            int count=0;
            for(int day=1;day<=3;day++)
            {
                int bouts=r.BoutsToday;
                if(bouts is <2 or >4)throw new Exception("daily bouts");
                for(int i=1;i<=bouts;i++)
                {
                    r=Run.Restore(r.Capture());
                    if(r.CalendarDay!=day || r.Bout!=i || r.Remaining!=3-day ||
                        r.Phase!=Phase.Betting || r.Pick!=null || r.Stake!=1 || r.SetStake(80))
                        throw new Exception("calendar, reset or price");
                    r.Bet(r.Match.Fighters.MaxBy(f=>f.Power));r.Start();r.Step(120);
                    r.OpenShop();count++;
                    if((r.Phase==Phase.Shop)!=(i==bouts))throw new Exception("early shop");
                }
                if(day==1 && !r.StarterOffer(0))throw new Exception("starter missing");
                if(day<3)r.Advance();
            }
            if(count is <10 or >12)throw new Exception("contract length");
        }
        if(plans.Count!=10)throw new Exception("schedule coverage");
        var arena=new Battle(737);
        for(int i=1;i<96;i++)
        {
            arena.Step(120);
            arena.PlanDay(0,-1,-1,-1,-1);
            arena.NextDay();
        }
        if(Battle.Restore(arena.Capture()).Day!=96)throw new Exception("long replay");
        Console.WriteLine("Series OK | 10 schedules, daily shop, next bet, 96-bout replay");
    }
}

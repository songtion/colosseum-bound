using System.Text.Json;

// Drive two independent contracts from the same locked orders and host clock.
static class CoopChecks
{
    static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    static void SameArena(Battle a, Battle b)
    {
        static (int, string, int, System.Numerics.Vector2, int, int, float, int) Row(Fighter f) =>
            (f.Kind, f.Name, f.Hp, f.Pos, f.Kills, f.Survived, f.Root, f.Luck);
        Check((a.CurrentTick, a.Goal, a.Day) == (b.CurrentTick, b.Goal, b.Day)
            && a.Fighters.Select(Row).SequenceEqual(b.Fighters.Select(Row)), "co-op arenas diverged");
    }

    public static void RunAll()
    {
        CellarVotes();
        BottleVotes();
        BottlePayouts();
        var host = Run.ForClassicCoop(1, 347);
        var guest = Run.ForClassicCoop(2, 347);
        var players = new[] { host, guest };
        var orders = new List<(int Kind, int Item)>();
        int trapper = Array.FindIndex(Run.Traits, t => t.Name == "함정꾼");
        guest.Pocket.Add(Run.Bomb);
        Check(!guest.UseGood(0), "a guest bypassed consent");
        var rule=Run.Gate.Merge(host.ContractGate,guest.ContractGate);
        foreach(var player in players)player.PrepareGate(rule);
        Check(guest.ResolveBottle(Run.Bomb,0) && host.ResolveBottle(Run.Bomb) &&
            guest.Drinks==1 && host.Drinks==0 && guest.BottleOwner && !host.BottleOwner &&
            guest.BottleReward==5 && host.BottleReward==5, "one free bottle changes the whole arena");
        foreach (var player in players)
        {
            player.Cards.Add(trapper);
            player.CardLevels.Add(1);
            player.Brands.Add(-1);
            player.Match.Outbox = (kind, item) => orders.Add((kind, item));
            player.Match.TickLimit = 0;
            player.Bet(player.Match.Fighters[player == host ? 0 : 1]);
        }
        int quote = host.OddsQuarters(host.Pick);
        foreach (var player in players) player.Start();
        foreach (var player in players)
        {
            var m = player.Match;
            player.Step(1f / 60);
            Check(Battle.Restore(m.Capture()).CurrentTick == 0, "waiting advanced the clock");
            foreach (var order in orders) m.Apply(order.Kind, order.Item);
            Check(m.Goal == m.OpeningGoal - 1, "shared survival limit");
            m.TickLimit = 10;
            m.Schedule(8, m.Fighters[2].Kind, 10, player == guest);
            player.Step(1f);
        }
        Check(host.OddsQuarters(host.Pick) == quote, "a friend's drink changed the quote");
        SameArena(host.Match, guest.Match);
        Check(host.Match.Fighters[2].Root > 0 && guest.Pot > 0 && host.Pot == 0,
            "only the thrower's card pays for a shared trap");
        foreach (var player in players) player.Match.TickLimit = 10_000;
        host.Step(120);
        for (int i = 0; i < 10_000 && !guest.Match.Done; i++) guest.Step(1f / 60);
        SameArena(host.Match, guest.Match);
        Check(host.Phase == Phase.Result && guest.Phase == Phase.Result, "co-op result");
        foreach(var player in players)
            Check(player.BottlePaid==(player.Pick.Alive?5:0),"per-player hit bonus");
        foreach (var player in players) { player.OpenShop(); player.Advance(); }
        Check(host.Match.Day == 2 && host.BottleReward==0 && !guest.BottleOwner && !guest.BottleClosed, "co-op next day");
        SameArena(host.Match, guest.Match);

        // The hook itself is the last elimination. No extra simulation tick may follow it.
        var pit = new Battle(0);
        pit.Schedule(1039, 1, 20);
        pit.Step(120);
        Check(pit.Done && pit.CurrentTick == 1039, "throw advanced a finished match");
        SameArena(pit, Battle.Restore(pit.Capture()));

        // The result must still quote a one-shot deal after it expires and after a save.
        foreach (bool leash in new[] { false, true })
        {
            var r = Run.Restore(new Run(347).Capture() with
            {
                Doubled = !leash, Oaths = leash ? (int)Run.Oath.Leash : 0
            });
            r.Bet(r.Match.Fighters.First(f => r.BetBlock(f) == null));
            int quoted = r.OddsQuarters(r.Pick);
            r.Start();
            r.Step(120);
            var saved = JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture()));
            var replay = Run.Restore(saved);
            Check(!r.Doubled && !r.Leashed && r.Phase == Phase.Result
                && quoted == r.OddsQuarters(r.Pick) && quoted == replay.OddsQuarters(replay.Pick)
                && replay.Survival == r.Survival && replay.BankedPot == 0, "expired deal changed settlement");
            Check(Run.Restore(saved with { SettledOdds = 0 }).Gold == r.Gold, "old save lost money");
        }
    }

    static void CellarVotes()
    {
        var sample=new SideOffer(-1,3,4,-1);
        Check(SideOffer.Read(sample.Pack(),out var wire) && wire==sample &&
            !SideOffer.Read((sample with {Freed=0}).Pack(),out _) &&
            !SideOffer.Read(new[]{-1,4,4,-1},out _) &&
            !SideOffer.Read(new[]{5,2,-1,-1,-1,-1},out _),"only prisoner orders can be proposed");
        SideBallot Open(int n=2)
        {
            int[] seats=Enumerable.Range(1,n).ToArray();
            var b=new SideBallot(1,2,1,sample,seats,0);
            foreach(int id in seats)b.Confirm(id,true);
            Check(b.TryOpen(10),"all players allow the deal");
            return b;
        }
        var p=new SideBallot(1,1,1,sample,new[]{1,2,3},0);
        p.Confirm(1,true);p.Confirm(2,true);p.Confirm(3,false);
        Check(!p.TryOpen(1) && p.Result(1)==BottleBallot.Decision.Declined,"one personal conflict bars a majority");
        p=Open();
        p.Vote(2,true,5010);
        Check(p.Result(5010)==BottleBallot.Decision.Declined,"late side vote");
        p=Open(4);
        p.Vote(2,false,11);p.Vote(2,true,12);p.Vote(3,false,13);p.Vote(4,true,14);
        Check(p.Result(14)==BottleBallot.Decision.Declined,"tie and duplicate vote");
        p=Open();
        p.Vote(2,true,5009);
        Check(p.Result(5010)==BottleBallot.Decision.Accepted,"owner plus a timely guest");
        p.Leave(1);
        Check(p.Result(5011)==BottleBallot.Decision.Declined,"owner left before decision");
        var last=Run.Gate.Merge(new(1,Run.EventPlan.None,1),new(3,Run.EventPlan.Random));
        Check(last.Goal==1 && last.Incident==Run.EventPlan.None && last.Block(Run.Bomb)!=null &&
            last.Block(Run.Truce)!=null && last.Block(Run.Riot)!=null,"a last survivor ruling cannot be amended");

        static void Renew(Run r)
        {
            Check(r.CoopReceive(r.Due) && r.Repay() && r.Renew(r.RewardDays>=2 && r.BonusNeedsExchange?-2:-1),"renew");
            Check(r.PendingRoyal==0 && Enumerable.Range(0,5).All(i=>r.Unlocked(i)==(i<r.Round)),
                "local renewals unlock only local rooms");
        }
        var host=Run.ForClassicCoop(1,347);
        var guest=Run.ForClassicCoop(2,347);
        foreach(var player in new[]{host,guest})
        {
            player.ResolveBottle();
            player.Bet(player.Match.Fighters[0]);player.Start();player.Step(120);player.OpenShop();
            Check(!player.SideAvailable && !Enumerable.Range(0,5).Any(player.Unlocked),"first cellar is locked");
        }
        Renew(host);
        var live=host.Match.Fighters.Where(f=>f.Alive).ToArray();
        var bribe=new SideOffer(-1,live[0].Kind,live[1].Kind,-1);
        var freed=new SideOffer(live[0].Kind,-1,-1,-1);
        var proposer=Run.Restore(host.Capture() with {Side=host.Side with {
            Left=new Run.Proposal(0,Run.SideKind.Bribe,bribe.Bribe,Fee:10,Name:live[0].Name)}});
        Check(!proposer.CanShareDay(5,-1,-1,-1,-1) &&
            bribe.Allowed(proposer) && bribe.Allowed(guest) &&
            proposer.AcceptSide(proposer.Side.Left,bribe.Target) && proposer.Gold==host.Gold-10,"only the proposer pays");
        int gold=guest.Gold;
        guest.ShareDay(0,-1,bribe.Bribe,bribe.Target,-1);
        Check(!guest.SideAvailable && guest.Gold==gold && !freed.Allowed(guest) &&
            !bribe.Allowed(guest) && !proposer.SideAvailable,"a locked seat receives the order without buying it");
        foreach(var player in new[]{proposer,guest})
        {
            player.Advance();
            Check(player.Match.Royal==0 && player.Match.Bribed==bribe.Bribe &&
                player.Match.BribeTarget==bribe.Target && player.ResolveBottle(),"bribery shared before betting");
            player.Bet(player.Match.Fighters[0]);player.Start();player.Step(120);player.OpenShop();
        }
        SameArena(proposer.Match,guest.Match);
        var calendar=new RoomCalendar(347);
        for(int day=2;day<=6;day++)
        {
            if(day<=5)Renew(proposer);
            Renew(guest);
            Check(proposer.Match.Day==day && guest.Match.Day==day && guest.Round==day-1,"staggered renewals");
            if(day==2)
            {
                var receipt=proposer.ProposalAt(1);
                Check(receipt!=null && proposer.AcceptSide(receipt,5),"private side bet");
                Check(!proposer.CanShareDay(0,receipt.Person,-1,-1,-1),"respect existing private bet");
            }
            if(day==5)guest=Run.Restore(guest.Capture() with {Oaths=(int)Run.Oath.BeastNight});
            int common=Math.Min(proposer.Round,guest.Round);
            int options=proposer.RoyalOptions & guest.RoyalOptions;
            bool edict=calendar.Update(day,common,options);
            Check(edict==(common>=4) && !calendar.Update(day,common,options),"only common renewals trigger a decree");
            if(edict)
            {
                Check(day!=5 || calendar.Rule==3,"one guest's beast contract binds the arena");
                foreach(var player in new[]{proposer,guest})
                {
                    Check(player.SyncRoyal(calendar.Round,calendar.Rule) && !player.SyncRoyal(calendar.Round,calendar.Rule) &&
                        player.SideAvailable && player.Rings==day-4,"one shared decree leaves private deal intact");
                    int who=player.Match.Fighters.First(f=>f.Alive).Kind;
                    Check(player.CanShareDay(0,who,-1,-1,-1),"a decree permits prisoner business");
                    player.ShareDay(0,who,-1,-1,-1);
                }
            }
            proposer.Advance();guest.Advance();
            var rules=Run.Gate.Merge(proposer.ContractGate,guest.ContractGate);
            foreach(var player in new[]{proposer,guest})
            {
                Check(player.Match.Bribed<0 && player.Match.Royal==calendar.Rule,"orders last one actual match");
                Check(!edict || !player.ResolveBottle(Run.Riot),"an edict replaces ordinary incidents");
                player.PrepareGate(rules);player.ResolveBottle();
                player.Bet(player.Match.Fighters[0]);player.Start();
                if(day==3)
                {
                    Check(proposer.Unlocked(2) && !guest.Unlocked(2),"only one cart is unlocked");
                    player.Match.Schedule(8,player.Match.Fighters[1].Kind,Battle.RelicStart+6,player==proposer);
                    player.Step(.25f);
                    Check(player.Match.Fighters[1].Relic==Battle.RelicStart+6,"shared relic at a locked seat");
                }
                player.Step(120);player.OpenShop();
            }
            SameArena(proposer.Match,guest.Match);
        }
        Check(!calendar.Update(18,5,RoomCalendar.All),"calendar cannot trigger on elapsed time");
        Console.WriteLine("Cellar OK | staggered renewals, locked seats, common decrees, bribe, relic and mandatory beasts");
    }

    static void BottleVotes()
    {
        static BottleBallot Poll(int count=4)=>new(2,Enumerable.Range(1,count)
            .ToDictionary(i=>i,i=>new Run.Gate(i==2?3:4,i==3?Run.EventPlan.Beast:Run.EventPlan.None)));
        var p=Poll();
        Check(p.Rules==new Run.Gate(3,Run.EventPlan.Beast) && p.Needed==3 && !p.Offer(1,Run.Riot,15,1),
            "contract incident must block riot before a volunteer is selected");
        Check(!p.Offer(5,Run.Bomb,20,1) && !p.Offer(3,Run.Bomb,-2,1) && p.Offer(2,Run.Bomb,20,10) &&
            !p.Offer(1,Run.Bomb,20,10) && !p.Offer(4,Run.Truce,20,11) && p.Owner==2 && p.Price==20,
            "only the first eligible volunteer is selected");
        Check(!p.Vote(2,false,20) && !p.Vote(6,true,20) && p.Vote(4,true,20) && !p.Vote(4,true,21) &&
            p.Result(5009)==BottleBallot.Decision.Waiting && p.Vote(3,true,5009) &&
            p.Result(5010)==BottleBallot.Decision.Accepted,"strict majority within five seconds");
        p=Poll(2);
        Check(p.Offer(1,Run.Truce,20,10) && p.Vote(2,false,20) && p.Result(21)==BottleBallot.Decision.Declined,"tie");
        p=Poll(2);
        Check(p.Offer(1,Run.Bomb,20,10) && !p.Vote(2,true,5010) && p.Result(5010)==BottleBallot.Decision.Declined,"late vote");
        p=Poll(3);
        Check(p.Offer(1,-1,0,0) && p.Offer(2,-1,0,0) && p.Offer(3,-1,0,0) &&
            p.Result(0)==BottleBallot.Decision.Skipped,"skip the ballot if nobody volunteers");
        p=Poll(3);
        p.Offer(3,Run.Bomb,20,0);
        p.Leave(3);
        Check(!p.Vote(1,true,1) && p.Result(2)==BottleBallot.Decision.Declined,"owner left before decision");
    }

    static Run Resume(Run run)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(run.Capture())));
    static Run BottleShop(int goal,bool credit=false,bool regular=false)
    {
        int seed=Enumerable.Range(1,999).First(s=>new Battle(s).GoalOn(2)==goal);
        var r=new Run(seed);
        r.Bet(r.Match.Fighters[0]);r.Start();r.Step(120);r.OpenShop();
        return Run.Restore(r.Capture() with { Gold=credit?10:250, GoodsSale=new[]{Run.Policy,Run.Bomb},
            Perks=regular?(int)Run.Perk.Regular:0 });
    }
    static void BottlePayouts()
    {
        foreach(var (goal,basic,paid) in new[]{(4,5,35),(3,10,50),(2,25,85)})
        {
            var r=BottleShop(goal);
            Check(r.GoodCost(Run.Policy)==0 && r.BuyGood(0) && r.BuyGood(1) && r.Gold==230 &&
                r.PocketPrice(1)==20 && r.DropGood(0) && r.PocketPrice(0)==20,"receipt after moving pocket slot");
            r=Resume(r);r.Advance();
            var f=r.Match.Fighters[0];
            int odds=r.OddsQuarters(f);
            Check(r.UseGood(0) && r.BottleCost==20 && r.Match.Goal==goal-1 && r.BottleReward==paid &&
                r.OddsQuarters(f)==odds && r.Drinks==1 && r.Gold==230,"bomb changes cutoff, not odds or wallet");
            var owner=Resume(r);
            Check(owner.BottleOwner && owner.BottleReward==paid && owner.Match.Goal==goal-1,"restore active receipt");
            var friend=BottleShop(goal);friend.Advance();friend.Pocket.Add(Run.Bomb);
            Check(friend.ResolveBottle(Run.Bomb) && friend.BottleReward==basic && friend.Drinks==0 &&
                friend.Pocket.Count==1 && !friend.UseGood(0),"friend keeps bottle and receives only the shared bonus");
            foreach(var a in new[]{owner,friend})
            {
                // Find one hit and one miss by playing each seat on a private copy.
                var cases=new HashSet<bool>();
                foreach(var fighter in a.Match.Fighters)
                {
                    var game=Resume(a);
                    game.Bet(game.Match.Fighters.Single(f=>f.Kind==fighter.Kind));
                    int expected=game.BottleReward,cash=game.Gold-game.Stake;
                    game.Start();game.Step(.5f);game=Resume(game);
                    var payments=new List<Run.Payment>();
                    game.OnPayment=payments.Add;
                    game.Step(120);
                    bool hit=game.Pick.Alive;
                    int amount=hit?expected:0;
                    Check(game.Phase==Phase.Result && game.BottlePaid==amount && game.Actions==amount &&
                        game.Gold==cash+game.Survival+amount && payments.Where(p=>p.Key=="폭탄주" && !p.Pending).Sum(p=>p.Gold)==amount,
                        "bottle must settle outside survival and pot once, without a second charge");
                    game=Resume(game);
                    int settled=game.Gold;
                    game.SettleBottle(game.Pick);
                    Check(game.BottlePaid==amount && game.Gold==settled,"resume must not settle the same bottle twice");
                    cases.Add(hit);
                    if(cases.Count==2)break;
                }
                Check(cases.Count==2,"missing hit or miss");
            }
        }
        var credit=BottleShop(3,credit:true,regular:true);
        int debt=credit.Due;
        Check(credit.BuyGood(1,true) && credit.Gold==10 && credit.Due==debt+21,"credit with 30% discount");
        credit=Run.Restore(credit.Capture() with {Perks=0});
        credit.Advance();
        Check(credit.UseGood(0) && credit.BottleCost==14 && credit.BottleReward==38 && credit.CreditDebt==21 &&
            credit.Due==debt+21,"keep original discounted principal and outstanding interest");
        Check(Run.BombReward(3,19)==33 && Run.BombReward(2,0)==10,"floor fractional bottle return, free bottle");
        var last=BottleShop(1);last.Advance();last.Pocket.Add(Run.Bomb);
        Check(!last.UseGood(0) && last.Drinks==0 && last.Pocket.Count==1,"one survivor bomb");
        foreach(int id in new[]{Run.Truce,Run.Painkiller,Run.FingerJar,Run.Cup,Run.Books})
        {
            var none=new Run(5);none.Pocket.Add(id);
            Check(none.GoodBlock(0)!=null && !none.UseGood(0) && none.Drinks==0 && none.Pocket.Count==1,
                $"no effect bottle {id}");
        }
        var both=Run.Restore(new Run(5).Capture() with {Oaths=(int)Run.Oath.Bloodbath,Perks=(int)Run.Perk.Tolerance,
            Pocket=new[]{Run.Bomb,Run.Truce}});
        var other=Resume(both);
        Check(both.UseGood(0) && !both.UseGood(0) && both.Drinks==1 && both.Match.Goal==2 &&
            Resume(both).Match.Goal==2 && both.BottleReward==10,"contract then bomb, one public slot");
        Check(other.UseGood(1) && other.Match.Goal==4 && Resume(other).Match.Goal==4 && other.BottleReward==0,
            "truce restores one contracted seat");
        var riot=Run.Restore(new Run(7).Capture() with {Oaths=(int)Run.Oath.BeastNight,Pocket=new[]{Run.Riot}});
        Check(!riot.UseGood(0) && riot.Drinks==0,"riot before contracted beast incident");
        var x=Run.ForClassicCoop(18,7);var y=Run.ForClassicCoop(27,7);
        x.Pocket.Add(Run.Riot);
        Check(x.ResolveBottle(Run.Riot,0) && y.ResolveBottle(Run.Riot) && x.Match.Incident!=null &&
            x.Match.Incident==y.Match.Incident && y.Drinks==0,"public riot uses the shared arena seed");
        Console.WriteLine("Bottles OK | majority, cutoff, shop receipts, credit, save/load, owner and peer settlement");
    }
}

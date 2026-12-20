using System.Text.Json;
using K=Run.SideKind;
using P=Run.Proposal;

static class SideChecks
{
    static void Check(bool ok,string why)
    {
        if(!ok)throw new InvalidOperationException(why);
    }
    static Run Reload(Run r)=>Run.Restore(JsonSerializer.Deserialize<Run.State>(JsonSerializer.Serialize(r.Capture())));
    static void Open(Run r,int id=-1)
    {
        r.Bet(id<0?r.Match.Fighters.MaxBy(f=>f.Power):r.SideFighter(id));
        r.SetStake(80);
        r.Start();
        Check(r.Phase==Phase.Fight,"fight starts");
    }
    static void Play(Run r,int id=-1)
    {
        Open(r,id);r.Step(120);
        Check(r.Phase==Phase.Result,"fight ends");
        r.OpenShop();
    }
    static void CheckRooms(Run r,int round)
    {
        Check(r.Round==round,$"expected renewal {round}, got {r.Round}");
        for(int i=0;i<5;i++)
        {
            Check(r.Unlocked(i)==(i<round),$"room {i} on renewal {round}, day {r.Match.Day}");
            if(i>=round || i==3 || !r.SideAvailable)
                Check(r.ProposalAt(i)==null,$"unexpected offer at {i} on renewal {round}");
        }
        Check(round>0 || !r.SideAvailable,"no trade before first signature");
        Check(round>=4 || r.PendingRoyal==0 && r.Rings==0,"no early decree");
    }
    // Fund the repayment, but never inject a round, a day or a room flag.
    // Signing at the deadline also keeps bonus cards out of the payout tests.
    static Run[] TestProgression()
    {
        Check(Run.Debts.Length==6 && Run.Loans.Length==6,"six contracts");
        // The later duel checks need two distinct surviving targets.
        int seed=Enumerable.Range(347,64).First(i=>new Battle(i).GoalOn(2*Run.Term)>=2);
        var r=Run.Restore(new Run(seed).Capture() with {Gold=500});
        var visits=new Run[6];
        CheckRooms(r,0);
        for(int round=0;round<6;round++)
        {
            for(int game=0;game<Run.Term;game++)
            {
                int rule=r.PendingRoyal;
                if(r.Phase==Phase.Shop)r.Advance();
                CheckRooms(r,round);
                Check(r.Match.Royal==rule && r.PendingRoyal==0 && (game==0 || rule==0),
                    $"one decree on first actual match of pact {round}");
                if(round==2 && game==Run.Term-1)
                {
                    // Buy a fallen rival's relic even when our own pick lived.
                    int survivor=r.Match.Fighters.First(f=>{
                        var preview=Reload(r);Play(preview,f.Kind);return preview.Pick.Alive;
                    }).Kind;
                    Play(r,survivor);
                    Check(r.Pick.Alive,"relic fallback needs a surviving pick");
                }
                else Play(r);
                CheckRooms(r,round);
                Check(r.PendingRoyal==0 && r.Rings==Math.Max(0,round-3),"no daily re-announcement");
                if(game==0)
                {
                    r=Reload(r);
                    CheckRooms(r,round);
                    if(round==0)visits[0]=Reload(r);
                }
            }
            Check(r.Remaining==0 && !r.SideAvailable,"no trade at the deadline");
            r=Run.Restore(r.Capture() with {Gold=r.Due+500});
            int today=r.Match.Day;
            Check(r.Repay() && r.Due==0,"payment");
            CheckRooms(r,round);
            if(round==5)
            {
                Check(r.Phase==Phase.Won && !r.CanRenew && !r.Renew(),"sixth debt is final");
                break;
            }
            Check(r.Renew() && r.Match.Day==today && r.Remaining==Run.Term,"sign without simulating a day");
            int next=round+1;
            CheckRooms(r,next);
            Check(r.SideAvailable && r.ProposalAt(0)!=null,"prison opens immediately");
            if(next>=2)Check(r.ProposalAt(1)?.Kind==K.Neighbor,"neighbor stays open");
            if(next>=3 && r.PendingRoyal!=4)
                Check(r.ProposalAt(2) is {Kind:K.Relic} gift && !r.SideFighter(gift.Person).Alive,"cart stays open");
            if(next==5)Check(r.ProposalAt(4)?.Cuts>0,"cutter opens last");
            Check((r.PendingRoyal>0)==(next>=4) && r.Rings==Math.Max(0,next-3),"decree on fourth and fifth renewals");
            var restored=Reload(r);
            CheckRooms(restored,next);
            Check(restored.Side==r.Side && restored.Match.Day==today,"saved proposals and edict");
            visits[next]=restored;
        }
        return visits;
    }
    static Run Force(Run r,P proposal)
    {
        Check(r.Unlocked(proposal.Place),"fixture requires an open room");
        var side=proposal.Place switch
        {
            0=>r.Side with{Left=proposal},
            1=>r.Side with{Right=proposal},
            4=>r.Side with{Cutter=proposal},
            _=>throw new InvalidOperationException("unsupported fixture")
        };
        return Run.Restore(r.Capture() with {Side=side});
    }
    static void Emit(Run r,string action)=>r.Match.OnEvent(r.Pick,r.Match.Fighters.First(f=>f!=r.Pick),action,0);
    public static void RunAll()
    {
        var visits=TestProgression();
        var first=visits[0];
        var early=Run.Restore(first.Capture() with {Gold=2000});
        for(int n=1;n<=3;n++)
        {
            Check(early.Repay() && early.Renew(),"early signature");
            early=Reload(early);
            Check(early.Match.Day==first.Match.Day,"signing must not advance the day");
            CheckRooms(early,n);
        }
        var old=Run.Restore(first.Capture() with{Side=null,Inventory=new int[27]});
        CheckRooms(old,0);
        Check(!old.SideAvailable && old.Gold==first.Gold && old.Inventory.Length==35,"v8 migration");
        var original=visits[2];
        var ticket=original.ProposalAt(1);
        var stale=Run.Restore(first.Capture() with{Side=first.Side with{
            Right=ticket,NextRoyal=5,Rings=1,BellRound=0}});
        CheckRooms(stale,0);
        Check(stale.Side.Right==null && !stale.AcceptSide(ticket,5),"stale locked offers removed");
        int face=original.Match.Fighters.First(f=>f.Alive).Kind;
        int second=original.Match.Fighters.First(f=>f.Alive && f.Kind!=face).Kind;
        Check(!original.AcceptSide(ticket,original.MaxSideStake+5) && !original.AcceptSide(ticket,6),"limit & step");
        var control=Reload(original);
        control.Advance();Open(control,face);control.Step(120);
        var offer=new P(0,K.Promise,face,Name:original.SideFighter(face).Name);
        var poor=Force(Run.Restore(original.Capture() with {Gold=original.PromisePrice+Run.MinStake-1}),offer);
        Check(!poor.AcceptSide(offer,1) && poor.SideAvailable && poor.AcceptSide(offer),
            "leave room for a wager, free promise still available");
        foreach(bool regular in new[]{false,true})
        foreach(int mode in new[]{-1,1})
        {
            var r=Force(original,offer);
            if(regular)r=Run.Restore(r.Capture() with {Perks=(int)Run.Perk.Prison});
            Check(r.PromiseTickets==(regular?3:1),"free promise quote");
            int before=r.Gold,tickets=r.Tickets;
            bool paid=mode==1;
            Check(r.AcceptSide(offer,mode) && !r.AcceptSide(offer,1) && !r.AcceptSide(ticket,5),
                "one choice consumes one visit");
            r=Reload(r);
            Check(r.Tickets==tickets+(paid?1:0) && r.Gold==before-(paid?r.PromisePrice:0) && r.Side.PaidPromise==paid,
                "promise purchase pays now, free bet waits for result");
            r.Advance();Open(r,face);r.Step(120);
            int extra=paid?1:control.Pick.Alive && control.Pick.Kills>=2?(regular?3:1):0;
            Check(r.Tickets==control.Tickets+extra && Reload(r).Tickets==r.Tickets &&
                !r.Side.PaidPromise && r.Side.Result.Length>0,"settle promise exactly once");
            var other=offer with {Person=second,Name=original.SideFighter(second).Name};
            r=Force(original,other);
            Check(r.AcceptSide(other,mode),"promise on another fighter");
            r.Advance();Open(r,face);r.Step(120);
            Check(r.Tickets==control.Tickets+(paid?1:0),"only a purchased ticket survives switching fighters");
        }
        foreach(Run.SideBet type in Enum.GetValues<Run.SideBet>())
        {
            var t=ticket with{Event=type,Person=face,Rival=second,Factor=8};
            var r=Force(original,t);
            int gold=r.Gold;
            Check(r.AcceptSide(t,10) && !r.AcceptSide(t,10) && r.Gold==gold-10,"one charge per visit");
            r=Reload(r);
            Check(!r.SideAvailable && r.Side.Accepted==t && !r.AcceptSide(original.ProposalAt(0)) &&
                r.Gold==gold-10,"no second trade in another room after reload");
            r.Advance();Open(r,face);r.Step(120);
            var a=r.SideFighter(face);
            int T(int k)=>r.Match.DeathTicks[k]<0?int.MaxValue:r.Match.DeathTicks[k];
            var firstDeath=r.Match.Fighters.Where(f=>T(f.Kind)==T(r.Match.FirstDeath)).ToArray();
            int due=type switch
            {
                Run.SideBet.Death=>a.Alive?0:20,Run.SideBet.Dry=>a.Kills==0?20:0,
                Run.SideBet.Duel=>10+T(second).CompareTo(T(face))*10,Run.SideBet.DuelKills=>10,
                _=>firstDeath.All(x=>x.Fallen)?20:firstDeath.Any(x=>x.Fallen)?10:0
            };
            Check(r.Side.Paid==due && r.Survival==control.Survival && r.Gold==control.Gold-10+due,$"independent payout {type} · side {r.Side.Paid}/{due}, survival {r.Survival}/{control.Survival}, gold {r.Gold}/{control.Gold}, bet {r.Stake}/{control.Stake}");
            var loaded=Reload(r);loaded.Step(120);Check(loaded.Gold==r.Gold,"no double settlement");
        }
        var bet=ticket with {Event=Run.SideBet.Cliff};
        var omen=Force(original,bet);
        Check(omen.AcceptSide(bet,10),"cliff ticket");
        omen.Advance();int purse=omen.Gold;omen.Pocket.Add(Run.Tipoff);
        Check(omen.UseGood(0) && omen.Gold==purse+10 && !omen.HasOmenBet,"refund on foresight");
        var cart=Reload(visits[3]);
        Check(cart.Pick.Alive && cart.ProposalAt(2) is {Kind:K.Relic} rival && rival.Person!=cart.Pick.Kind,"fallen rival on cart");
        cart.Advance();
        int casualty=cart.Match.Fighters.First(f=>{
            var preview=Reload(cart);Play(preview,f.Kind);return !preview.Pick.Alive;
        }).Kind;
        Play(cart,casualty);
        var relic=cart.ProposalAt(2);
        Check(relic?.Person==cart.Pick.Kind,"fallen pick takes priority");
        Check(!cart.BuyItem(27) && cart.ItemStock.All(id=>id<27),"no retail relics");
        int[] bag=new int[35];bag[0]=bag[1]=1;
        cart=Run.Restore(cart.Capture() with{Inventory=bag,Gold=cart.Due+500});int cash=cart.Gold;
        Check(!cart.AcceptSide(relic) && cart.Gold==cash && cart.Inventory[1]>0,"item swap requires consent");
        int token=Run.RelicStart+cart.Pick.Kind;
        Check(cart.AcceptSide(relic,exchange:1) && cart.Inventory[token]==1 && cart.Inventory[1]==0,"relic swap");
        int tradeDay=cart.Match.Day;
        Check(cart.Repay() && cart.Renew() && cart.Unlocked(3) && cart.PendingRoyal is >0 and not 4,
            "first decree cannot block a paid relic");
        Check(cart.Match.Day==tradeDay && !cart.SideAvailable && cart.Side.Accepted==relic &&
            cart.ProposalAt(1)==null,"early renewal cannot grant a second trade");
        cart=Reload(cart);cart.Advance();Open(cart);cart.Step(.5f);
        cart=Reload(cart);
        Check(cart.Inventory[token]==1 && cart.ItemLabel(token)==relic.Title,"owner saved");
        cart.Step(120);Check(cart.Inventory[token]==0,"expires after fight");

        var pact=visits[4];
        Check(pact.PendingRoyal>0 && pact.SideAvailable && pact.ProposalAt(3)==null,"automatic bell on fourth renewal");
        foreach(bool seal in new[]{false,true})
        for(int n=1;n<=6;n++)
        {
            var r=Run.Restore(pact.Capture() with{Side=pact.Side with{NextRoyal=n,Cart=n==4?null:pact.Side.Cart},
                Perks=seal?(int)Run.Perk.Emperor:0,
                Cards=new[]{1,4},CardLevels=new[]{1,1},Brands=null});
            Check(r.Rings==1 && r.ProposalAt(3)==null && r.AcceptSide(r.ProposalAt(1),5) &&
                r.PendingRoyal==n,"a decree consumes no personal deal");
            r=Reload(r);r.Advance();
            Check(r.Match.Royal==n && (n==3?r.Match.Incident?.Kind==Battle.HazardKind.Beast:r.Match.Incident==null) && !r.CanShareDay(n,-1,-1,-1,-1),"royal plan");
            Check(n!=1 || r.Match.Goal==1,"last fighter");
            Check(n!=2 || r.Match.Fighters.All(f=>f.Hp<=f.MaxHp*.3f+1),"blood start");
            Check(n!=5 || r.Match.Fighters.All(f=>f.Coating>=0),"arsenal");
            int tickets=r.Tickets;
            Open(r);
            if(n==4)
            {
                Emit(r,"회피");Emit(r,"회피");r=Reload(r);Emit(r,"패링");Emit(r,"패링");
                Check(!r.CanThrow && r.RawPot==76 && r.Pot==76*r.MatchCombo(2) && r.Side.GoldHits==3,"golden first three");
            }
            r.Step(4.5f);r=Reload(r);r.Step(120);
            int bonus=(n==4?0:1)+(seal?3:0);
            Check(r.Match.Done && r.Match.Royal==n && r.RoyalTickets==bonus &&
                r.Tickets==tickets+(r.Pick.Alive?bonus:0),"royal ticket");
            r.OpenShop();
            Check(r.PendingRoyal==0 && r.Rings==1 && r.SideAvailable && r.ProposalAt(0)!=null,
                "next day restores trade without repeating decree");
            r.Advance();Check(r.Match.Royal==0,"no repeat");
        }
        var last=visits[5];
        var caller=Reload(last);
        caller.Advance();Play(caller);
        caller.Advance();Open(caller);caller.Step(120);
        caller=Run.Restore(caller.Capture() with {Gold=20});caller.OpenShop();
        var delay=caller.ProposalAt(4);
        int debt=caller.Due;
        Check(delay?.Kind==K.Delay && caller.AcceptSide(delay) && caller.Due==debt && caller.Remaining==2 &&
            caller.RewardDays==1 && caller.Side.Ban==2,"emergency extension");
        caller=Reload(caller);
        Check(caller.Side.Ban==2 && caller.Remaining==2 && !caller.CanThrow && !caller.SideAvailable,
            "extension saved without another trade");
        Check(caller.CoopReceive(400),"fund final matches");
        for(int i=1;i>=0;i--){caller.Advance();Play(caller);Check(caller.Side.Ban==i,"personal ban countdown");}

        // The cutter first opens in the last contract, so its own ban
        // can coincide with the final automatic decree, but no later renewal.
        var overlap=Run.Restore(last.Capture() with {Side=last.Side with {NextRoyal=4,Cart=null}});
        var embargo=Force(overlap,new P(4,K.Note,A:2));
        Check(embargo.AcceptSide(embargo.ProposalAt(4)) && embargo.Side.Ban==1,"personal ban before gold");
        embargo=Reload(embargo);embargo.Advance();Play(embargo);
        Check(embargo.Match.Royal==4 && embargo.Side.Ban==1,"global ban cannot consume personal ban");
        embargo.Advance();Play(embargo);
        Check(embargo.Side.Ban==0,"ban expires after one regular match");

        var rare=new P(4,K.RareCard,A:6,B:10);
        var cutter=Force(last,rare);
        Check(cutter.AcceptSide(rare,6),"rare card");
        cutter=Reload(cutter);int at=cutter.Cards.IndexOf(6);
        Check(at>=0 && !cutter.CanSell(at) && !cutter.CanPawn(at),"unsellable pledge");
        var note=new P(4,K.Note,A:2);
        cutter=Force(last,note);
        Check(cutter.AcceptSide(note) && Reload(cutter).Has(Run.Perk.Regular),"note");
        var sixth=new P(4,K.Sixth);
        cutter=Force(last,sixth);
        cutter=Run.Restore(cutter.Capture() with{Cards=new[]{1,4,8,2,12},CardLevels=new[]{1,1,1,1,1},
            Sale=new[]{3,-1,-1},Brands=null,Tickets=10});
        Check(cutter.AcceptSide(sixth) && cutter.BuyTrait(0) && cutter.Cards.Count==6,"sixth slot");
        cutter=Reload(cutter);cutter.Advance();Open(cutter);
        foreach(string key in new[]{"회피","패링","스킬","치명타","패시브","처치"})Emit(cutter,key);
        Check(cutter.FiredMask==63 && cutter.ChainLength==5 && Reload(cutter).ChainFactor==cutter.MatchCombo(5),"six cards five links");
        TestRelease();
        Console.WriteLine("Cellar OK | six contracts, five unlocks, one daily trade, five bets, relic expiry, release, six royals, four pledges, six cards and v8 saves");
    }
    static void TestRelease()
    {
        for(int seed=3;seed<70;seed++)
        {
            var r=Run.Restore(new Run(seed).Capture() with{Cards=new[]{1,4,3},CardLevels=new[]{1,1,1},Brands=null});
            Play(r);
            if(!r.Pick.Alive)continue;
            Check(r.CoopReceive(r.Due) && r.Repay() && r.Renew() && r.Unlocked(0),"unlock prison before release");
            int person=r.Pick.PersonId,id=r.Pick.Kind;
            r.Advance();Play(r,id);
            if(r.ProposalAt(0) is not {Kind:K.Release} p)continue;
            int card=r.Cards.First(r.CanHonor),level=r.LevelOf(card);
            Check(r.AcceptSide(p,card) && r.LevelOf(card)==level+1,"honor a triggered card");
            r=Reload(r);r.Advance();
            Check(r.Match.Fighters.Count==8 && r.SideFighter(id).PersonId!=person &&
                Reload(r).SideFighter(id).PersonId!=person,"release and refill");
            return;
        }
        throw new InvalidOperationException("no real release offer");
    }
}

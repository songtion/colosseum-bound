using Godot;
using System;
using System.Linq;

// --checkpoint-probe=royal uses a dedicated contract. The fixtures vary
// starting funds; fights, offers, votes, receipts and day changes are real.
public partial class Game
{
    Run SideFixture(bool win,int renewals=0)
    {
        for(int i=0;i<8;i++)
        {
            var r=new Run(347);
            for(int round=0;round<=renewals;round++)
            {
                r=Run.Restore(r.Capture() with {Gold=200+Run.Debts[round]});
                r.Bet(r.SideFighter(i));r.Start();r.Step(120);r.OpenShop();
                if(round==renewals)break;
                r=Run.Restore(r.Capture() with {Gold=r.Due+200});
                Verify(r.Repay() && r.Renew(),"signature "+(round+1));
                r.Advance();
            }
            if(r.Pick.Alive==win)return Run.Restore(r.Capture() with {Gold=r.Due+200});
        }
        throw new InvalidOperationException();
    }
    void CheckLocks(int count)
    {
        Verify(run.Round==count && Enumerable.Range(0,5).All(id=>run.Unlocked(id)==(id<count)),"sequential unlocks");
        Verify(Enumerable.Range(count,5-count).All(id=>!SideLit(id)),"no locked offer");
        Verify(station==Station.Walk && deal==null && visitingCell<0,"no automatic panel");
    }
    void SideHall(Run fixture)
    {
        if(cellar!=null)LeaveHall();
        run=fixture;title=pauseMenu=loanNote=false;
        BindRun();loanNote=false;arena.Visible=false;
        foreach(var a in actors)a.Show(false);
        EnterHall();mouse=Vector2.Zero;clock=curtain=0;
    }
    void MoveTestSteps(Vector2 d,int count)
    {
        for(int i=0;i<count;i++)
        {
            MoveFeet(d,1f/60);
            Verify(ValidHallPosition(feet.X,feet.Z),"legal walk");
        }
        PlaceCamera();
    }
    void CheckRoyal()
    {
        if(clock<.22f)return;
        switch(step)
        {
            case -1:
                SideHall(SideFixture(true));
                CheckLocks(0);
                step++;break;
            case 0:
                Capture("cellar");
                yaw=-Mathf.Pi/2;MoveTestSteps(Vector2.Right,85);
                Verify(feet.X<=5.2f && CellInReach()<0,"locked corridor");
                MoveTestSteps(Vector2.Left,22);step=19;break;
            case 19:
                Capture("locked");Verify(run.Repay(),"pay initial loan");
                CheckLocks(0);
                Verify(run.Renew(),"open prison without leaving hall");
                TickSideRooms(0);CheckLocks(1);
                Verify(SideLit(0) && prisoners[0]!=null,"prison opens on signature");
                break;
            case 20:
                Capture("passage");MoveTestSteps(Vector2.Right,65);
                Verify(feet.X>8.4f && station==Station.Walk,"walk through arch");
                step=21;break;
            case 21:
                Capture("wing");MoveTestSteps(Vector2.Right,19);yaw=0;
                Verify(CellInReach()==1,"side door");
                EnterStation();Verify(visitingCell==1,"talk to another survivor");step=22;break;
            case 22:
                Capture("visitor");ReturnToWalk();
                Verify(SaveNow(),"save inside prison");ReadProgress();LoadContract();
                Verify(feet.X>9.5f && phase==Phase.Shop && prisoners[1]!=null,"reload wing");
                ReturnToWalk();MoveTestSteps(Vector2.Right,30);yaw=-Mathf.Pi/2;
                Verify(CellInReach()==0,"approach dealer");EnterStation();
                Verify(deal?.Place==0,"business at bars");step=1;break;
            case 1:
                Capture("prison");
                Verify(deal.Kind==Run.SideKind.Promise,"first visit offers a promise");
                int purse=run.Gold, tickets=run.Tickets;
                Tap(PromisePay.GetCenter());
                Verify(dealArg==1 && run.Gold==purse,"select ticket purchase without paying");
                Tap(PromiseBet.GetCenter());
                Verify(dealArg!=1 && run.Gold==purse,"switch back to free promise");
                Tap(PromisePay.GetCenter());Tap(DealOk.GetCenter());
                Verify(armedDeal && run.Tickets==tickets,"wait for ticket confirmation");
                step=24;break;
            case 24:
                SnapshotView("prison-ticket");
                int previous=run.Gold, previousTickets=run.Tickets, price=run.PromisePrice;
                Tap(DealOk.GetCenter());
                Verify(run.Tickets==previousTickets+1 && run.Gold==previous-price && run.Side.PaidPromise && !run.SideAvailable,
                    "paid ticket applies once at the cell");
                MoveTestSteps(Vector2.Left,141);
                Verify(feet.X<3 && ValidHallPosition(feet.X,feet.Z),"walk back");
                SideHall(SideFixture(true,1));
                CheckLocks(1);
                Verify(run.Repay() && run.Renew(),"second signature");
                TickSideRooms(0);CheckLocks(2);
                foreach(var key in new[]{Key.Key1,Key.Key2})
                    HandlePlayInput(new InputEventKey{Keycode=key,Pressed=true});
                LookSide(1);CheckLocks(2);
                Verify(feet.X==0 && yaw==0 && SideLit(1),"no remote entry");
                MoveTestSteps(Vector2.Left,46);
                MoveTestSteps(Vector2.Up,90);
                yaw=Mathf.Pi;Verify(Nearest()!=Station.Neighbor,"must face counter");
                yaw=0;HallInput(new InputEventKey{Keycode=Key.E,Pressed=true});
                Verify(deal?.Place==1 && SaveNow(),"counter dialog");
                var savedFeet=feet;
                ReadProgress();LoadContract();CheckLocks(2);
                Verify(feet==savedFeet && Nearest()==Station.Neighbor,"load beside counter with no popup");
                HallInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true});
                Verify(deal?.Place==1,"talk again after load");step=2;break;
            case 2:
                Capture("neighbor");
                Tap(DealMore.GetCenter());
                Verify(dealArg==15,"neighbor stake changes");
                step=25;break;
            case 25:
                SnapshotView("neighbor-15");
                Tap(DealLess.GetCenter());
                Verify(dealArg==10,"neighbor restores stake");
                var counter=feet;
                int before=run.Gold,fee=dealArg;
                Tap(DealOk.GetCenter());
                Verify(run.Gold==before && armedDeal,"cash stays during confirmation");
                Tap(DealOk.GetCenter());
                Verify(run.Gold==before-fee && !run.SideAvailable && feet==counter,"cash once, remain at counter");
                Verify(SaveNow(),"neighbor receipt save");
                var next=Run.Restore(run.Capture());
                next.Advance();next.Bet(next.Match.Fighters[0]);next.Start();next.Step(120);
                Verify(next.Side.Result!="" && Run.Restore(next.Capture()).Gold==next.Gold,"side settlement");
                var cart=SideFixture(false,2);
                Verify(cart.Repay() && cart.Renew(),"third signature");
                SideHall(cart);CheckLocks(3);step=23;break;
            case 23:
                Capture("open-cellar");step=3;
                Verify(SideLit(0) && SideLit(1) && SideLit(2),"three open locations");
                yaw=Mathf.Pi/2;MoveTestSteps(Vector2.Left,39);
                EnterStation();Verify(deal?.Place==2,"visit cart");break;
            case 3:
                Capture("cart");Tap(DealOk.GetCenter());Tap(DealOk.GetCenter());
                int item=Run.RelicStart+run.Pick.Kind;
                Verify(run.Inventory[item]==1,"relic received");
                Primary();loanNote=false;FinishEntry();run.Bet(match.Fighters[0]);Primary();
                Supply(Array.IndexOf(Enumerable.Range(0,run.PouchSlots).Select(run.ItemSlot).ToArray(),item));
                Verify(aim==item,"relic equip");break;
            case 4:
                Verify(match.Royal==0 && !royalBox.Visible,"ordinary fight has no imperial balcony");
                Capture("heirloom");CancelAim();
                var bell=SideFixture(true,3);
                Verify(bell.Repay() && bell.Renew() && bell.ProposalAt(3)==null && bell.SideAvailable && bell.PendingRoyal>0,"automatic decree");
                SideHall(bell);CheckLocks(4);yaw=-.4f;break;
            case 5 when clock>.71f:
                Capture("bell");Verify(run.AcceptSide(run.ProposalAt(1),5),"personal deal still open");
                Verify(run.PendingRoyal>0 && Run.Restore(run.Capture()).PendingRoyal==run.PendingRoyal,"order locked");
                Primary();loanNote=false;
                Verify(match.Royal>0 && !royalBox.Visible,"seat hidden before the proclamation");
                FinishEntry();break;
            case 6 when RoyalShot && royalAge>1.62f:
                Verify(royalBox.Visible,"seat revealed with the new rules");
                Capture("emperor");break;
            case 7 when !RoyalIntro && clock>1.7f:
                Capture("edict");run.Bet(match.Fighters[0]);Primary();break;
            case 8 when phase==Phase.Fight && match.CurrentTick>174:
                Verify(royalBox.Visible,"seat present during the special fight");
                Capture("royal-fight");run.Step(120);
                Verify(phase==Phase.Result && match.Done,"special ended");break;
            case 9 when clock>1.12f:
                Capture("royal-score");
                Primary();Primary();loanNote=false;FinishEntry();
                Verify(phase==Phase.Betting && match.Royal==0 && !royalBox.Visible,"seat cleared on return to normal play");
                step=26;break;
            case 26 when clock>.65f:
                Verify(!royalBox.Visible,"seat remains hidden after the next camera update");
                SnapshotView("ordinary-after-edict");
                var cut=SideFixture(false,4);
                Verify(cut.Repay() && cut.Renew() && cut.ProposalAt(4)!=null,"fifth signature");
                for(int i=0;i<2;i++)
                {
                    cut.Advance();cut.Bet(cut.Match.Fighters[0]);cut.Start();cut.Step(120);
                    cut=Run.Restore(cut.Capture() with {Gold=20});cut.OpenShop();
                }
                SideHall(cut);step=10;CheckLocks(5);yaw=Mathf.Pi;MoveTestSteps(Vector2.Right,19);EnterStation();Verify(deal?.Kind==Run.SideKind.Delay,"last reprieve");
                Tap(DealOk.GetCenter());break;
            case 10:
                Capture("cutter");CommitSide();
                Verify(run.Side.Ban==2 && run.Fingers>=2 && run.Remaining==2 && run.RewardDays==1,"delay & ban");
                Primary();loanNote=false;FinishEntry();run.Bet(match.Fighters[0]);Primary();Supply(0);
                Verify(aim<0 && !run.CanThrow,"ban enforced");
                GD.Print("ROYAL OK · five signatures / locked passage / walk to trade / automatic decree / private receipt preserved");
                Forget();GetTree().Quit();break;
        }
    }
}

using Godot;
using System;
using System.Linq;

// --checkpoint-probe=recap. Live settlement, sponsorship, and restoration.
public partial class Game
{
    bool recapLoss;
    Run RecapFixture(int kind,int stake,bool play)
    {
        int cash=Array.FindIndex(Run.Traits,c=>c.Name=="수금");
        var r=Run.Restore(new Run(347).Capture() with {
            Cards=new[]{cash,1,0,4,3},CardLevels=new[]{1,1,1,1,1},Brands=null,Insured=true,
            Doubled=recapLoss,Pocket=new[]{Run.Bomb},PocketPrices=new[]{20}
        });
        r.PrepareGate(r.ContractGate);
        Verify(r.ResolveBottle(Run.Bomb,0),"bomb consumed once");
        r.Bet(r.Match.Fighters.Single(f=>f.Kind==kind));
        r.SetStake(stake);
        if(!play)return r;
        r.Start();
        r.Match.Give(r.Pick,8);
        r.Match.Schedule(8,kind,14,false,2);
        r.Step(120);
        return r;
    }
    static Run StakeRecapFixture(int kind,int stake,bool play)
    {
        var r=Run.Restore(new Run(347).Capture() with {
            Cards=new[]{0,Run.HighRoller,Run.HeadPrice,Run.AllFunds,Run.Cautious},
            CardLevels=new[]{1,1,1,1,1},Brands=null,StakeCap=2
        });
        r.Bet(r.Match.Fighters.Single(f=>f.Kind==kind));
        r.SetStake(stake);
        if(play){r.Start();r.Step(120);}
        return r;
    }

    void CheckStakeReceipt()
    {
        var expected=StakeRecapFixture(run.Pick.Kind,80,true);
        Verify(run.SettledPot==expected.SettledPot && run.Gold==expected.Gold &&
            run.Survival==expected.Survival && run.Due==expected.Due,"receipt matches replay");
    }

    void CheckRecap()
    {
        string label=recapLoss?"out":"win";
        switch(step)
        {
            case -1:
                title=false;
                int chosen=Enumerable.Range(0,8).First(i=>RecapFixture(i,25,true).Pick.Alive!=recapLoss);
                run=RecapFixture(chosen,25,false);
                BindRun();loanNote=false;mouse=Vector2.Zero;speed=4;
                step=0;clock=0;break;
            case 0 when clock>.45f:
                Primary();
                Verify(phase==Phase.Fight && run.Insured && run.InsuranceFee==7,"insured wager");
                localPeer=1;lockedBets=new[]{new Coop.Wager(1,"방장",run.Pick.Kind),new Coop.Wager(2,"동료",(run.Pick.Kind+1)%8)};
                int gift=run.ItemSlot(0);
                var at=run.Pick.Pos;
                LogThrow(gift);run.Inventory[gift]--;
                SpawnShot(new Shot{Item=gift,Pos=at,From=Pos(at,.4f),Time=.11f,Duration=.12f,Scale=1});
                UpdateShots(.015f);
                Verify(journal.Any(r=>r.Kind==Moment.Delivery && r.Mine && r.Amount==10),"pickup changed the pot");
                match.Schedule(8,run.Pick.Kind,14,false,2);
                step++;break;
            case 1 when match.Time>.3f:
                Verify(journal.Any(r=>r.Tick==8 && r.Kind==Moment.Delivery && !r.Mine && r.Title.StartsWith("동료")),"confirmed thrower");
                if(!recapLoss)SnapshotView("delivery");
                step++;break;
            case 2 when phase==Phase.Result && SettleT>SettleEnd+.16f:
                Verify(run.Pick.Alive!=recapLoss && journal.Any(r=>r.Kind==Moment.Out)==recapLoss,"outcome");
                Verify(journal.Where(r=>r.Kind==Moment.Pot).Sum(r=>r.Amount)==run.Forfeit+run.BankedPot,"all pot changes recorded");
                Verify(run.RawPot*run.ChainFactor+run.FlatPot==run.Forfeit+run.BankedPot,"single final chain");
                Verify(RecapTabs.SequenceEqual(new[]{"점수판","정산"}) && recapTab==BoardTab && Sponsors.Length==2,
                    "sponsorship under receipt, no duplicate launches");
                Verify(CashDetail().Contains(recapLoss?"보험 환급":"폭탄주"),"cash sources");
                if(run.FlatPot>0)Verify(!FlatDetail().Contains("이월 팟"),"rewards identified");
                SnapshotView(recapLoss?"out-scoreboard":"scoreboard");
                Tap(RecapButton(ReceiptTab).GetCenter());mouse=Vector2.Zero;step++;clock=0;break;
            case 3 when clock>.1f:
                Verify(recapTab==ReceiptTab,"receipt second");
                SnapshotView(label+"-summary");
                Tap(RecapButton(BoardTab).GetCenter());mouse=new(480,195);step++;clock=0;break;
            case 4 when clock>.1f:
                Verify(recapTab==BoardTab,"scoreboard first");
                if(!recapLoss)SnapshotView("scoreboard-hover");
                var savedRows=journal.ToArray();
                int gold=run.Gold,due=run.Due;
                Verify(SaveNow(),"receipt saved");
                // Add one unsaved miss to exercise pagination, then reload the saved two rows.
                LogMiss(8,"경기장 밖");
                Tap(RecapButton(ReceiptTab).GetCenter());
                Tap(SponsorNext.GetCenter());
                Verify(SponsorPages==2 && sponsorPage==1,"next sponsor page");
                HandlePlayInput(new InputEventMouseButton{Pressed=true,ButtonIndex=MouseButton.WheelUp,Position=SponsorBand.GetCenter()});
                Verify(sponsorPage==0,"scroll back through sponsorship");
                ReadProgress();Verify(restored!=null,"result resume");
                LoadContract();
                Verify(recapTab==BoardTab && Sponsors.Length==2 && savedRows.SequenceEqual(journal) && run.Gold==gold && run.Due==due,
                    "receipt survives resume without second payment");
                Forget();
                if(!recapLoss){recapLoss=true; step=-1;break;}
                run=new Run(347);BindRun();loanNote=false;
                run.Bet(match.Fighters.OrderByDescending(f=>f.Power).First());
                Primary();speed=4;
                Verify(run.Inventory[8]==1,"free smoke");
                LogThrow(8);run.Inventory[8]--;
                SpawnShot(new Shot{Item=8,Pos=new(20,20),From=Pos(run.Pick.Pos,.4f),Time=.11f,Duration=.12f,Scale=1});
                UpdateShots(.015f);
                Verify(journal.Count(r=>r.Kind==Moment.Miss)==1 && !journal.Any(r=>r.Kind==Moment.Delivery),"miss does not name a recipient");
                step=7;clock=0;break;
            case 7 when phase==Phase.Result && SettleT>SettleEnd+.16f:
                Verify(run.BankedPot==0 && run.Forfeit==0 && run.Actions==0 && strongest!=null,"cardless opening");
                Verify(recapTab==BoardTab && Sponsors is [{Kind:Moment.Miss}],"one visible missed throw");
                SnapshotView("opener-scoreboard");
                Tap(RecapButton(ReceiptTab).GetCenter());mouse=Vector2.Zero;step=70;clock=0;break;
            case 70 when clock>.1f:
                SnapshotView("opener-summary");
                mouse=new(920,484);step=8;clock=0;break;
            case 8 when clock>.1f:
                SnapshotView("opener-miss");
                Forget();
                int winner=Enumerable.Range(0,8).First(i=>{
                    var f=StakeRecapFixture(i,80,true);
                    return f.Pick.Alive && f.Pick.Kills>0 && f.Pick.Hits>=3;
                });
                run=StakeRecapFixture(winner,80,false);
                BindRun();loanNote=false;mouse=Vector2.Zero;speed=4;step++;clock=0;break;
            case 9 when clock>.45f:
                Primary();step++;break;
            case 10 when phase==Phase.Result && resultTime>.7f:
                Verify(recapTab==BoardTab,"every fight opens on scoreboard");
                Tap(RecapButton(ReceiptTab).GetCenter());mouse=Vector2.Zero;
                Verify(recapTab==ReceiptTab && Settling,"opening receipt preserves tally");
                step=100;break;
            case 100 when SettleT>MultiplyAt+.43f:
                Verify(run.ChainFactor==4 && run.SettledPot==run.RawPot*run.ChainFactor,"all-in and two paid cards");
                SnapshotView("wager-chain");step=11;break;
            case 11 when phase==Phase.Result && SettleT>SumAt+.5f:
                SnapshotView("wager-stake");step++;break;
            case 12 when phase==Phase.Result && SettleT>StampAt+.21f:
                SnapshotView("wager-odds");step++;break;
            case 13 when phase==Phase.Result && SettleT>SettleEnd+.16f:
                CheckStakeReceipt();
                SnapshotView("wager-paid");
                Verify(Sponsors.Length==0,"empty sponsorship on all-in match");
                HandlePlayInput(new InputEventKey{Pressed=true,Keycode=Key.Tab});
                Verify(recapTab==BoardTab,"tab to scoreboard");
                HandlePlayInput(new InputEventKey{Pressed=true,Keycode=Key.Tab,ShiftPressed=true});
                Verify(recapTab==ReceiptTab,"reverse tab to receipt");
                Verify(SaveNow(),"stake receipt saved");
                ReadProgress();LoadContract();
                Verify(recapTab==BoardTab && !Settling && run.ChainFactor==4,"settled replay does not restamp");
                CheckStakeReceipt();
                Forget();GD.Print("RECAP OK");GetTree().Quit();step++;break;
        }
        Verify(clock<80,"recap step "+step);
    }
}

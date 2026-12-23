using Godot;
using System;
using System.Linq;

// Opt-in deterministic screenshot and input smoke test. No changes to normal sessions.
public partial class Game
{
    bool IsCheck;
    string proof,checkMode,checkName;
    int firstStock, goldAfterBuy;
    int proofStock, proofTrait, proofItem;
    int step;
    bool caughtUlt, caughtFall, caughtPay, caughtSpend, caughtArt, caughtPassive, caughtStatus;
    float clock;
    void InitCheck()
    {
        var flag=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--proof="));
        if(flag==null)return;
        proof=flag[8..];
        System.IO.Directory.CreateDirectory(proof);
        checkMode=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--checkpoint-probe="))?[19..] ?? "flow";
        checkName=checkMode is "icons" or "throw-input" or "chain" or "flow" or "rewards" or "stream" or "recap" or "royal" or "starter" or "notedesk" or "inspect" or "builds" or "series"?checkMode:"restart";
        sound.Muted=true;
        IsCheck=true;
        step=-1;
    }
    void Capture(string name)
    {
        SnapshotView(name);
        step++;clock=0;
    }
    void SnapshotView(string name)
    {
        string path=System.IO.Path.Combine(proof,name+".png");
        RenderingServer.ForceDraw(false);
        using var image=GetViewport().GetTexture().GetImage();
        var err=image.SavePng(path);
        GD.Print($"[props {Gladiator.MeshPart.Spent:0} ms, {Gladiator.MeshPart.Built} built {Gladiator.MeshPart.Missed} missed; frame {Engine.GetFramesPerSecond()} fps, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} tris, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draws, {Time.GetTicksMsec()/1000}s] "+name+" "+err+" "+(title?"Title":phase+" "+run.Gold+"G"));
    }
    void Tap(Vector2 where){ mouse=where;Click(); }
    void Verify(bool condition,string subject)
    {
        if(condition)return;
        GD.PrintErr("Failed: "+subject);
        GetTree().Quit(1);
        throw new InvalidOperationException(subject);
    }

    // Isolated shop fixtures. Only the day and opening cash are synthetic.
    // Purchases, signatures and gate choices go through the same controls as play.
    static Run EmptyProofShop(int day)
    {
        var fixture=new Run(347);
        for(int i=1;i<=day;i++)
        {
            fixture.Bet(fixture.Match.Fighters[0]);
            fixture.Start();
            fixture.Step(120);
            fixture.OpenShop();
            if(i<day)fixture.Advance();
        }
        return Run.Restore(fixture.Capture() with { Gold=0, Tickets=0 });
    }

    void ProofStation(Run fixture,Station destination)
    {
        run=fixture;
        BindRun();
        arena.Visible=false;
        EnterHall();
        feet=destination switch
        {
            Station.Machine=>new Vector3(-3.3f,0,-.8f),
            Station.Ledger=>new Vector3(0,0,-2.4f),
            _=>new Vector3(3.8f,0,-.8f)
        };
        EnterStation();
        Verify(station==destination && phase==Phase.Shop,"fixture reaches "+destination);
        mouse=Vector2.Zero;
        clock=0;
    }

    void CheckCreditPurchase()
    {
        Verify(creditOffer==null && run.Tickets==0 && run.CreditDebt==0 &&
            run.LevelOf(proofStock)==0 && run.Sale[0]==proofStock,
            "ticket purchases cannot be put on credit");
        proofItem=run.ItemStock[0];
        int cost=run.ItemCost(proofItem);
        Tap(GoodsBtn(0).GetCenter());
        Verify(creditOffer is { Gold:true } && creditOffer.Price==cost && run.Inventory[proofItem]==0 &&
            run.CreditDebt==0 && run.Due==Run.Debts[0],"credit requires explicit consent before goods or debt change");
        SnapshotView("28-credit");
        Tap(CreditOk.GetCenter());
        Verify(creditOffer==null && run.Gold==0 && run.Tickets==0 && run.CreditDebt==Run.CreditCost(cost,true) &&
            run.Due==Run.Debts[0]+run.CreditDebt && run.Inventory[proofItem]==1,
            "credit confirmed once, item delivered and debt recorded");
        int debt=run.Due;
        int other=run.ItemStock[1];
        Tap(GoodsBtn(1).GetCenter());
        Verify(creditOffer==null && run.Due==debt && run.Inventory[other]==0 && run.ItemKindsHeld==1,
            "a second purchase on credit is unavailable in the same contract");
        ProofStation(Run.Restore(run.Capture() with { Tickets=run.CardPrice(proofStock) }),Station.Machine);
        Tap(SaleBtn(0).GetCenter());
        Verify(run.Tickets==0 && run.Due==debt && run.Inventory[proofItem]==1,"tickets remain spendable after credit");
        ProofStation(Run.Restore(run.Capture() with { Gold=debt+7 }),Station.Ledger);
        Verify(run.Due==debt && run.CreditDebt==debt-Run.Debts[0] && run.Sale[0]==-1 &&
            run.LevelOf(proofStock)==1 && creditOffer==null,"credit and sold stock survive restore");
        Tap(HallOk.GetCenter());
        Verify(run.Gold==7 && run.Due==0 && run.CanRenew && match.Day==1 && run.Remaining==2,
            "pay the entire first contract including credit, with two matches left");
        step=32;
    }

    // A signed pact leaves the player in the cellar; the match starts only at the gate.
    void ProofGateOut()
    {
        Verify(phase==Phase.Shop && cellar!=null && !loanNote && !PactModal && station==Station.Walk,
            "renewal stays in the cellar until the gate");
        feet=new Vector3(3.8f,0,-.8f);EnterStation();
        Verify(phase==Phase.Shop,"the gate waits for the player");
        Tap(HallOk.GetCenter());
        Verify(leaving,"the gate opens on request");
        leaving=false;Primary();
    }
    void CheckRenewal()
    {
        ProofGateOut();
        Verify(!PactModal && phase==Phase.Betting && match.Day==2 && match.Time==0 && run.Round==1 &&
            run.Gold==7+run.Loan && run.Tickets==Run.RoundTickets+2*Run.EarlyTickets && run.CreditDebt==0 && run.Remaining==Run.Term-1 && run.Bets.Count==0 &&
            run.Due==Run.Debts[1],
            "renewal advances one match and opens the next pact");
        Verify(run.Cards.Count==1 && run.LevelOf(proofStock)==1,
            "early renewal keeps purchases and hands out no card");
        var replay=Run.Restore(run.Capture());
        Verify(replay.Match.Day==2 && replay.Round==1 && replay.Due==run.Due &&
            replay.Cards.SequenceEqual(run.Cards) &&
            replay.CardLevels.SequenceEqual(run.CardLevels) && replay.Gold==run.Gold,"renewed contract survives restore");
        SnapshotView("31-renewed");
        GD.Print("CREDIT, EARLY REPAYMENT, RENEWAL OK");
        // A full rack signs straight away and stays as it was.
        ProofStation(Run.Restore(EmptyProofShop(1).Capture() with
            {Gold=Run.Debts[0],Cards=new[]{0,1,2,3,4},
             CardLevels=new[]{1,1,1,1,1},Brands=null}),Station.Ledger);
        Tap(HallOk.GetCenter());Tap(RenewButton.GetCenter());ProofNotes();
        Verify(PactModal && run.Round==0 && run.Gold==0,"full rack reaches the signature");
        step=35;clock=0;
    }
    void CheckPactBranches()
    {
        SnapshotView("32-full-rack");
        Tap(SignButton.GetCenter());
        Verify(!PactModal && run.Round==1 && run.Cards.SequenceEqual(new[]{0,1,2,3,4}) &&
            run.CardLevels.All(l=>l==1) && run.Gold==run.Loan && run.Tickets==Run.RoundTickets+2*Run.EarlyTickets,"renewal leaves a full rack alone");
        ProofStation(Run.Restore(EmptyProofShop(3).Capture() with {Gold=Run.Debts[0]}),Station.Ledger);
        Tap(HallOk.GetCenter());Tap(HallBack.GetCenter());
        feet=new Vector3(3.8f,0,-.8f);EnterStation();Tap(HallOk.GetCenter());ProofNotes();
        Verify(PactModal && !leaving,"paid deadline requires a signature before leaving");
        Tap(SealBack.GetCenter());Tap(HallOk.GetCenter());ProofNotes();
        Tap(SignButton.GetCenter());
        ProofGateOut();
        Verify(phase==Phase.Betting && run.Round==1 && match.Day==4 &&
            run.Cards.Count==0 && run.Gold==run.Loan,"on-time renewal");
        GD.Print("FULL HAND, ON-TIME RENEWAL OK");
        ProofStation(EmptyProofShop(3),Station.Exit);
        Tap(HallOk.GetCenter());
        Verify(phase==Phase.Lost && Executing,"gate default");
        step=24;
    }
    void CheckTitle()
    {
        if(clock<.45f)return;
        if(step==-1)
        {
            if(checkMode=="load")
            {
                Verify(saved?.Contract.Phase==Phase.Fight,"process restart record");
                Tap(TitleRow(0).GetCenter());
                Verify(phase==Phase.Fight && paused && match.Time>=1.4f && run.Bets.Count==1 &&
                    shots.Count==1 && run.Inventory[0]==0,"mid-flight restore");
                GD.Print("RESTORED at "+match.Time+"s with projectile, continuing");
                Primary();speed=1;step=25;clock=0;
                return;
            }
            Capture("00-title");Tap(TitleRow(0).GetCenter());
            return;
        }
        if(step==9)
        {
            Verify(saved!=null && restored?.Phase==Phase.Shop,"shop save");
            Capture("12-continue");
            Tap(TitleRow(1).GetCenter());
            Verify(prompt==Prompt.Overwrite,"overwrite warning");
            Tap(CancelButton.GetCenter());
            Tap(TitleRow(0).GetCenter());
            Verify(phase==Phase.Shop && station==Station.Machine && run.Gold==goldAfterBuy &&
                run.Sale[0]==-1 && run.Sale[2]==-1 && run.Cards.Count==2 && run.LevelOf(firstStock)==1,
                "purchased cards and sold slots after resume");
            Tap(DoneShop.GetCenter());
            step=9;clock=0;
            return;
        }
        if(step==14)
        {
            Tap(TitleRow(2).GetCenter());
            Verify(prompt==Prompt.Erase,"reset warning");
            Tap(CancelButton.GetCenter());
            Verify(saved!=null && System.IO.File.Exists(savePath),"cancel reset");
            Tap(TitleRow(2).GetCenter());
            Tap(ConfirmButton.GetCenter());
            Verify(!HasRecord && !System.IO.File.Exists(savePath),"reset");
            GD.Print("MENU, SALES, RESUME, RESET OK");
            GetTree().Quit();
        }
    }
    // Scripted runs wager the whole purse on day one, so later amounts are winnings only.
    // The scripted fights were written for the untiered roster; keep them on it.
    static Run ProofRun(int seed)
    {
        var s=new Run(seed).Capture();
        return Run.Restore(s with {Gold=Run.OpeningStake,Stake=Run.OpeningStake,StakeCap=2,StakeLevel=2,
            Battle=s.Battle with {TierDay=99}});
    }
    // Isolated test with deterministic paid strikes, a parry and a multi-hit kill.
    void CheckRewardCamera()
    {
        if(step==-1)
        {
            title=false;run=ProofRun(2);
            BindRun();
            // Every third hit, kills, parries, and the hits after the first kill.
            run.Cards.AddRange(new[]{0,3,4,9});
            run.CardLevels.AddRange(new[]{1,1,1,1});
            run.Bet(match.Fighters.Single(f=>f.Kind==0));
            run.Inventory[0]=1;
            mouse=Vector2.Zero;
            speed=1;Primary();step=0;return;
        }
        var actor=run.Bets[0];
        var r=rewards[actor.Kind];
        if(step==0 && match.Time>1.75f)
        {
            Verify(focusMix<.04f && ImpactRate==1,"return from first paid hit");
            SnapshotView("33-before");step++;
        }
        if(step==1 && r?.Action=="패링")
        {
            Verify(ImpactRate==1,"payments keep full combat speed");
        }
        if(step==1 && r?.Action=="패링" && r.Age>=.15f)
        {
            Verify(r.Actor==actor && r.Opponent!=null && ImpactRate==1 && focusMix>.7f &&
                cam.Fov>29 && run.Gold==0 && run.Pot>0 && r.Gold==Run.Traits[4].Gain,"paid parry moment");
            SnapshotView("34-parry");step++;
        }
        if(step==2 && beatAge>=SlowSeconds)
        {
            Verify(ImpactRate==1,"parry resumes after one second");
            SnapshotView("35-coin-fall");step++;
        }
        if(step==3 && r?.Action=="정타" && r.Age>=.13f)
        {
            Verify(ImpactRate==1 && run.Gold==0 && run.Pot>0 && r.Gold>=1 && focusMix>.7f,"paid hit focus");
            SnapshotView("36-strike");step++;
        }
        if(step==4 && r is {Age:>=.15f} && r.Label.Contains("처치"))
        {
            Verify(r.Gold>Run.Traits[3].Gain && run.Gold==0 && run.Pot>0,"one receipt for hit and kill");
            SnapshotView("37-finisher");step++;
        }
        if(step==5 && match.Time>15.2f)
        {
            Verify(ImpactRate==1 && spotlight==null,"clear after combo");
            Supply(0);mouse=Screen(new(-10,-4));StartCharge();
            step++;
        }
        if(step==6 && match.Time>15.92f)
        {
            Verify(charging && charge>.5f && ImpactRate==1 && spotlight==null &&
                run.Gold==0 && run.Pot>0 && r?.Action=="정타","paid hit keeps throw in real time");
            ReleaseThrow();
            Verify(shots.Count==1 && System.Numerics.Vector2.Distance(shots[0].Pos,new(-10,-4))<.001f,
                "paid hit during charge does not shorten the throw");
            GD.Print("REWARD CAMERA, PARRY, HIT, STACK AND THROW OK");
            Forget();GetTree().Quit();
        }
        Verify(clock<24,"reward camera step "+step);
    }
    // The notes come before the signature. The second one never touches the rack.
    void ProofNotes()
    {
        if(desk!=Desk.Notes)return;
        Tap(NoteBtn(1).GetCenter());Tap(DeskOk.GetCenter());
        Verify(renewing && !run.OffersOpen,"note answered before signing");
    }
    // A new contract opens at the lender's desk, not in a window.
    // Screenshots of the machine: plain, a shelf card, an owned card, a gift.
    void CheckVendor()
    {
        switch(step)
        {
            case -1:
                title=false;
                ProofStation(Run.Restore(EmptyProofShop(1).Capture() with { Tickets=12, Gold=300, Cards=new[]{3,0,2}, CardLevels=new[]{2,1,1}, Brands=null }),Station.Machine);
                mouse=new(800,300);step=0;clock=0;break;
            case 0 when clock>.6f: SnapshotView("60-vendor");mouse=SaleBtn(1).GetCenter();step++;clock=0;break;
            case 1 when clock>.4f: SnapshotView("61-vendor-shelf-tip");mouse=CardBtn(1).GetCenter();step++;clock=0;break;
            case 2 when clock>.4f: SnapshotView("62-vendor-own-tip");mouse=GoodsBtn(2).GetCenter();step++;clock=0;break;
            case 3 when clock>.4f: SnapshotView("63-vendor-goods-tip");mouse=SellBtn(0).GetCenter();Click();step++;clock=0;break;
            case 4 when clock>.4f:
                SnapshotView("64-vendor-sell-armed");
                int before=run.Cards.Count;Click();
                Verify(run.Cards.Count==before-1,"sell from the rack");
                GD.Print("VENDOR OK");Forget();GetTree().Quit();break;
        }
        Verify(clock<30,"vendor step "+step);
    }
    // The advance: the hand on the desk, the cleaver, the finger on the wood.
    int cutShot;
    void CheckCut()
    {
        if(step==-1)
        {
            title=false;BeginNew();
            int n=int.TryParse(System.Environment.GetEnvironmentVariable("CUT_FINGERS"),out int v)?v:1;
            for(int i=0;i<n;i++)run.ForceRush();
            loanRun=null;OfferLoan();
            Verify(loanNote && run.Rushed,"the advance opens in the cellar");
            step=0;clock=0;return;
        }
        float[] at={.95f,1.75f,2.06f,2.2f,2.5f,3.1f};
        if(cutShot==0 && cutTime>=.99f && clock>3){SnapshotView("60-cut-hand");cutShot=1;if(loanLine==0){lineTime=1000;NextLoanLine();}return;}
        if(cutShot>=1 && cutShot<at.Length && cutTime>=at[cutShot]){SnapshotView("6"+cutShot+"-cut");cutShot++;return;}
        if(cutShot==at.Length && loanLine==2 && LineDone)
        {
            SnapshotView("66-cut-terms");
            Verify(loanPaid,"paid after the cut");
            Tap(new(800,450));
            Verify(!loanNote && arena.Visible,"back to the arena");
            GD.Print("CUT OK");
            Forget();GetTree().Quit();return;
        }
        Verify(clock<40,"cut step "+cutShot);
    }
    void CheckLoan()
    {
        switch(step)
        {
            case -1:
                title=false;BeginNew();
                Verify(loanNote && !arena.Visible && cellar!=null && phase==Phase.Betting && CashNumber==0,"the cellar opens the contract");
                step=0;clock=0;break;
            case 0 when clock>1.6f:
                SnapshotView("50-loan-greeting");
                Verify(loanLine==0 && !loanPaid,"first line");
                Tap(new(800,450));Tap(new(800,450));
                Verify(loanLine==1,"a click moves to the next line");
                step++;clock=0;break;
            case 1 when clock>1.1f:
                SnapshotView("51-loan-money");
                Verify(loanPaid && CashNumber>0,"money on the counter");
                step++;clock=0;break;
            case 2 when loanLine==2 && LineDone && clock>.5f:
                SnapshotView("52-loan-terms");
                Verify(CashNumber==run.Gold,"balance counted up");
                Tap(new(800,450));
                Verify(!loanNote && arena.Visible && cellar==null && phase==Phase.Betting && !PactModal,"back to the arena");
                step++;clock=0;break;
            case 3 when clock>.6f:
                SnapshotView("53-loan-arena");
                GD.Print("LOAN OK");
                Forget();GetTree().Quit();break;
        }
        Verify(clock<30,"loan step "+step);
    }
    // Sign a real red note and compare the terms at the desk and after reload.
    void CheckNoteDesk()
    {
        switch(step)
        {
            case -1:
                title=false;
                ProofStation(Run.Restore(EmptyProofShop(1).Capture() with
                    {Gold=300,Tickets=10,Cards=new[]{0,1,3},CardLevels=new[]{1,1,1},Brands=null}),Station.Ledger);
                step=0;break;
            case 0 when clock>.4f:
                Tap(HallOk.GetCenter());Tap(RenewButton.GetCenter());
                Verify(desk==Desk.Notes && run.Offers is {Length:3} && run.Offers[2].Red,"red note present");
                proofTrait=run.Offers[2].Arg;
                Tap(NoteBtn(2).GetCenter());
                step++;clock=0;break;
            case 1 when clock>.45f:
                SnapshotView("01-red-note");
                Tap(DeskOk.GetCenter());
                Verify(renewing && run.Clause==proofTrait && !run.OffersOpen,"red note selected");
                goldAfterBuy=run.NextLoan+run.Gold;
                proofStock=run.NextDue;
                mouse=SignButton.GetCenter();
                step++;clock=0;break;
            case 2 when clock>.45f:
                SnapshotView("02-terms");
                Tap(SignButton.GetCenter());
                Verify(run.Round==1 && run.Due==proofStock && run.Gold==goldAfterBuy,"red note signed");
                var copy=Run.Restore(run.Capture());
                Verify(copy.Clause==-1 && copy.Due==proofStock && copy.Gold==goldAfterBuy &&
                    copy.Oaths==run.Oaths && copy.Cards.SequenceEqual(run.Cards),"restored signed terms");
                step++;clock=0;break;
            case 3 when clock>.45f:
                SnapshotView("03-signed");
                GD.Print("NOTE DESK OK "+Run.Deals[proofTrait].Name);
                Forget();GetTree().Quit();break;
        }
        Verify(clock<15,"note desk step "+step);
    }
    // Goods, shredding, the desk notes, pawning, and a second day with its incident.
    void CheckExtras()
    {
        switch(step)
        {
            case -1:
                title=false;
                ProofStation(Run.Restore(EmptyProofShop(1).Capture() with
                    {Gold=300,Tickets=30,Cards=new[]{3,0,2},CardLevels=new[]{1,1,1},Brands=null}),Station.Machine);
                step=0;break;
            case 0 when clock>.4f:
                SnapshotView("40-blackmarket");
                Tap(BlackBtn(0).GetCenter());Tap(BlackBtn(1).GetCenter());
                Verify(run.Pocket.Count==2 && run.GoodsSale.All(g=>g<0),"two goods in the pocket");
                int gone=run.Sale[1];
                Tap(ShredBtn(1).GetCenter());
                Verify(run.Sale[1]==-1 && run.Banned.Contains(gone) && run.Cards.Count==3,"shredded shelf card");
                Tap(PanelTab.GetCenter());mouse=PocketBtn(0).GetCenter();
                step++;clock=0;break;
            case 1 when clock>.3f:
                SnapshotView("41-pocket");
                Tap(PanelTab.GetCenter());Tap(DoneShop.GetCenter());
                feet=new Vector3(0,0,-2.4f);EnterStation();
                Verify(station==Station.Ledger && desk==Desk.None,"desk");
                Tap(NotesOpen.GetCenter());
                Verify(desk==Desk.None && !run.OffersOpen,"no notes before the pact is paid");
                Tap(PawnOpen.GetCenter());
                Verify(desk==Desk.Pawn,"pawn counter");
                Tap(PawnBtn(1).GetCenter());
                step++;clock=0;break;
            case 2 when clock>.3f:
                SnapshotView("43-pawn");
                int due=run.Due;
                Tap(DeskOk.GetCenter());
                Verify(run.Cards.Count==2 && run.Due<due && desk==Desk.None,"card pawned against the debt");
                Tap(HallOk.GetCenter());
                Verify(run.Due==0 && run.CanRenew && run.OffersOpen,"paid in full");
                Tap(RenewButton.GetCenter());
                Verify(desk==Desk.Notes && PactModal && run.Offers.Length==3 && !renewing,"three notes before the signature");
                mouse=NoteBtn(2).GetCenter();
                step++;clock=0;break;
            case 3 when clock>.3f:
                SnapshotView("42-notes");
                Tap(NoteBtn(0).GetCenter());Tap(DeskOk.GetCenter());
                Verify(desk==Desk.None && !run.OffersOpen && renewing,"one note taken, the pact is on the table");
                Tap(SealBack.GetCenter());
                Verify(!PactModal && run.Round==0,"signature can wait");
                var next=Run.Restore(run.Capture() with {Pocket=new[]{Run.Scale,Run.TwinSeal}});
                next.Advance();
                run=next;BindRun();
                step++;clock=0;break;
            case 4 when clock>.5f:
                Verify(phase==Phase.Betting && match.Day==2 && match.Incident!=null && !PactModal,"second day");
                run.Bet(match.Fighters[0]);
                Tap(PocketBtn(0).GetCenter());
                Verify(run.Rigged && run.Pocket.Count==1,"scale used");
                Tap(PocketBtn(0).GetCenter());
                Verify(goodAim==0,"seal waits for a card");
                Tap(CardBtn(0).GetCenter());
                Verify(run.TwinCard==run.Cards[0] && run.Pocket.Count==0 && goodAim<0,"seal on a card");
                int left=run.Cards[0],right=run.Cards[1];
                Tap(CardBtn(0).GetCenter());Tap(CardBtn(1).GetCenter());
                Verify(run.Cards[0]==right && run.Cards[1]==left && swapFrom<0,"cards swapped on the rack");
                mouse=Vector2.Zero;
                step++;clock=0;break;
            case 5 when clock>.3f:
                SnapshotView("44-betting");speed=1;Primary();step++;clock=0;break;
            case 6 when match.CurrentTick>=match.Incident.Tick-50:
                SnapshotView("45-warning");step++;break;
            case 7 when match.CurrentTick>=match.Incident.Tick+10 || phase!=Phase.Fight:
                SnapshotView("46-strike");step++;break;
            case 8 when run.Frenzy || run.Pick is {Alive:false} || phase!=Phase.Fight:
                SnapshotView("47-frenzy-or-loss");step++;break;
            case 9 when resultTime>.95f:
                SnapshotView("48-result");
                Verify(run.Pot==0 && (run.Pick.Alive ? run.Forfeit==0 : run.Survival==0),"pot settled");
                GD.Print("EXTRAS OK");
                Forget();GetTree().Quit();break;
        }
        Verify(clock<90,"extras step "+step);
    }
    // The expansion on screen: illustrated cards, the goad button, drops, the board and the shelf.
    // The staged count on the result sheet, caught at a few moments.
    void CheckSettle()
    {
        switch(step)
        {
            case -1:
                title=false;
                run=Run.Restore(new Run(347).Capture() with
                    {Gold=300,Tickets=30,Cards=new[]{23,33,50,57,3},CardLevels=new[]{1,1,2,1,1},Brands=null});
                BindRun();
                var order=match.Fighters.OrderByDescending(f=>f.Power);
                run.Bet(checkMode=="settledead"?order.Last():order.First());
                run.SetStake(120);
                mouse=Vector2.Zero;loanNote=false;
                step=0;clock=0;break;
            case 0 when clock>.5f:
                speed=1;Primary();
                Verify(phase==Phase.Fight,"match started");
                step++;clock=0;break;
            case 1 when match.Time>6:
                SnapshotView("79-settle-fight");step=9;break;
            case 9 when phase==Phase.Result && resultTime>.7f:
                Tap(RecapButton(ReceiptTab).GetCenter());mouse=Vector2.Zero;step=10;break;
            case 10 when phase==Phase.Result && SettleT>LineAt(Math.Max(0,Math.Min(2,PotLines.Count)-1))+.1f:
                SnapshotView("80-settle-lines");step=2;break;
            case 2 when phase==Phase.Result && SettleT>SumAt+.45f+(StampAt-SumAt-.45f)*.7f:
                SnapshotView("81-settle-sum");step++;break;
            case 3 when phase==Phase.Result && SettleT>StampAt+.08f:
                SnapshotView("82-settle-stamp");step=11;break;
            case 11 when phase==Phase.Result && SettleT>StampAt+.1f+RollTime*.5f:
                SnapshotView("82b-settle-roll");step=4;break;
            case 4 when phase==Phase.Result && SettleT>SettleEnd+.3f:
                SnapshotView("83-settle-done");
                Verify(run.Pick.Alive ? run.Survival==(run.TotalStake+run.BankedPot)*run.OddsQuarters(run.Pick)/4 : run.Survival==0,"stake and pot paid at the odds");
                GD.Print("SETTLE OK alive="+run.Pick.Alive+" lines="+PotLines.Count+" banked="+run.BankedPot+" survival="+run.Survival);
                GetTree().Quit();step++;break;
        }
    }
    // Several white notes and red clauses at once: the seal row, its tip, and the fight.
    void CheckSeals()
    {
        switch(step)
        {
            case -1:
                title=false;
                run=Run.Restore(new Run(347).Capture() with
                    {Gold=300,StakeCap=1,ItemBonus=1,PocketBonus=1,Fortune=Run.FortuneStep*2,
                     Perks=(int)(Run.Perk.Scribe|Run.Perk.Fans|Run.Perk.Tamer),
                     Oaths=(int)(Run.Oath.FirstBlood|Run.Oath.Bloodbath),Hoard=true,Extended=true,Deadline=4});
                BindRun();
                run.Bet(match.Fighters.OrderByDescending(f=>f.Power).First());
                mouse=Vector2.Zero;
                step=0;clock=0;break;
            case 0 when clock>.6f:
                SnapshotView("70-seals");
                mouse=SealAt(2);
                step++;clock=0;break;
            case 1 when clock>.4f:
                SnapshotView("71-seal-tip");
                mouse=Vector2.Zero;speed=1;loanNote=false;
                Primary();
                step++;clock=0;break;
            case 2 when clock>3:
                SnapshotView("72-seals-fight");
                GD.Print("SEALS OK");
                GetTree().Quit();
                step++;break;
        }
    }
    void CheckExpansion()
    {
        switch(step)
        {
            case -1:
                title=false;
                var inv=new int[Run.Items.Length];
                inv[17]=inv[24]=1;
                run=Run.Restore(new Run(347).Capture() with
                    {Gold=300,Tickets=30,Cards=new[]{23,33,50,57,3},CardLevels=new[]{1,1,2,1,1},Brands=null,
                     Inventory=inv,ItemBonus=2,Pocket=new[]{Run.Bloodwine_,Run.Cup}});
                BindRun();
                run.Bet(match.Fighters.OrderByDescending(f=>f.Power).First());
                run.SetStake(120);
                mouse=CardBtn(0).GetCenter();
                step=0;clock=0;break;
            case 0 when clock>.6f:
                SnapshotView("60-betting");
                mouse=Vector2.Zero;speed=1;
                loanNote=false;
                Primary();
                Verify(phase==Phase.Fight,"match started");
                step++;clock=0;break;
            case 1 when match.Time>6:
                match.Give(run.Pick,24);
                step++;clock=0;break;
            case 2 when clock>1.2f:
                SnapshotView("61-fight");
                step++;clock=0;break;
            case 3 when phase==Phase.Result && resultTime>1.2f:
                SnapshotView("62-board");
                Primary();
                step++;clock=0;break;
            case 4 when clock>1:
                if(phase==Phase.Shop)
                {
                    feet=new Vector3(-3.3f,0,-.8f);EnterStation();
                }
                step++;clock=0;break;
            case 5 when clock>.8f:
                SnapshotView("63-machine");
                GD.Print("expansion ok");
                GetTree().Quit();
                step++;break;
        }
    }
    // --checkpoint-probe=arts<id>: one fighter carries the art and is photographed
    // late in the windup and at set moments after release. Nobody else has an art.
    bool artWas;
    float artAt=-1;
    int artShot;
    void CheckArts()
    {
        int id=int.Parse(checkMode[4..]);
        if(step==-1)
        {
            title=false;run=ProofRun(1821+id);
            BindRun();
            foreach(var g in match.Fighters)g.ForceArt(g.Kind==Fighter.ArtUser(id)?id:-1);
            run.Bet(match.Fighters[0]);
            mouse=Vector2.Zero;
            speed=1;Primary();step=0;
            return;
        }
        var f=match.Fighters.First(g=>g.Kind==Fighter.ArtUser(id));
        void Shot(string tag)
        {
            // Crop around the caster and the target, enlarged for reading.
            artShot++;
            RenderingServer.ForceDraw(false);
            using var image=GetViewport().GetTexture().GetImage();
            Vector2 scale=new Vector2(image.GetWidth(),image.GetHeight())/new Vector2(1600,900);
            Vector2 mid=(actors[f.Kind].Base+actors[f.Target.Kind].Base)*.5f*scale-new Vector2(0,70);
            var box=new Rect2I((int)mid.X-300,(int)mid.Y-200,600,400).Intersection(new Rect2I(0,0,image.GetWidth(),image.GetHeight()));
            if(box.Size.X<40 || box.Size.Y<40)return;
            using var cut=image.GetRegion(box);
            cut.SavePng(System.IO.Path.Combine(proof,id+"-"+tag+".png"));
        }
        if(f.ArtCasting && f.Windup<.07f && artShot==0)Shot("a");
        if(artWas && !f.ArtCasting && artShot==1 && f.Alive && f.Stun<=0){ artAt=match.Time;artShot=2; }
        artWas=f.ArtCasting;
        float since=artAt<0?-1:match.Time-artAt;
        float[] when={.06f,.22f,.5f,.85f,1.4f};
        if(artShot>=2 && artShot<7 && since>=when[artShot-2])Shot(((char)('b'+artShot-2)).ToString());
        if(match.Done || clock>30 || artShot==7 || !f.Alive){ Forget();GetTree().Quit(); }
    }
    // Natural day-two payments at ticks 117, 323, 729, 801, 1075 and 1149.
    // No masks or combat events are injected. Only the rack is pre-equipped.
    void CheckMatchChain()
    {
        switch(step)
        {
            case -1:
                title=false;
                var first=new Run(45);
                first.Bet(first.Match.Fighters.MaxBy(f=>f.Power));first.SetStake(20);
                first.Start();first.Step(120);first.OpenShop();first.Advance();
                run=Run.Restore(first.Capture() with {Cards=new[]{1,4,3},CardLevels=new[]{1,1,1},Brands=null});
                BindRun();
                run.Bet(match.Fighters.MaxBy(f=>f.Power));run.SetStake(20);
                mouse=Vector2.Zero;loanNote=false;FinishEntry();
                step=0;clock=0;break;
            case 0 when clock>.45f:
                speed=1;Primary();
                Verify(phase==Phase.Fight,"started second match");
                step++;break;
            case 1 when match.CurrentTick>=540:
                Verify(run.FiredMask==2 && run.ChainFactor==1,"one card held after idle gap");
                step++;break;
            case 2 when match.CurrentTick>=730:
                Verify(run.FiredMask==6 && run.ChainFactor==2 && run.Pot==60 && run.SurvivalReturn(run.Pick)==180,"two distinct cards after long gap");
                step++;break;
            case 3 when match.CurrentTick>=812:
                Verify(run.RawPot==36 && run.Pot==108 && recent?.Revalued==30,"all earlier wages repriced");
                SnapshotView("chain-jump");
                step=30;break;
            case 30 when match.CurrentTick>=1010:
                Verify(run.FiredMask==7 && run.ChainFactor==3,"three cards remain lit after three seconds");
                SnapshotView("chain-three");
                Verify(SaveNow(),"save chain");ReadProgress();
                Verify(restored?.FiredMask==7 && restored.ChainFactor==3 && restored.RawPot==36 && restored.Pot==108 &&
                    restored.SurvivalReturn(restored.Pick)==288,"restore chain");
                restored.Step(120);
                Verify(restored.Survival==396,"loaded match at final odds");
                step=4;break;
            case 4 when match.CurrentTick>=1080:
                Verify(run.ChainFactor==3 && recent?.Factor==3,"repeat pays at held tier");
                step=40;break;
            case 40 when phase==Phase.Result && resultTime>.7f:
                Tap(RecapButton(ReceiptTab).GetCenter());mouse=Vector2.Zero;step=5;break;
            case 5 when phase==Phase.Result && SettleT>MultiplyAt+.25f:
                Verify(run.RawPot==52 && run.ChainFactor==3 && run.BankedPot==156 && run.Survival==396 &&
                    run.Gold==436 && run.Actions==0,"(20+52*3)*2.25 at settlement");
                SnapshotView("chain-multiply");step++;break;
            case 6 when phase==Phase.Result && SettleT>StampAt+.18f:
                SnapshotView("chain-stamp");step++;break;
            case 7 when phase==Phase.Result && !Settling:
                SnapshotView("chain-paid");
                Verify(SaveNow(),"save result");ReadProgress();
                Verify(restored?.SettledPot==156 && restored.RawPot==52 && restored.ChainFactor==3 &&
                    restored.Gold==436 && restored.Survival==396,"no double payment");
                GD.Print("MATCH CHAIN OK (20 + 52 * 3) * 2.25 = 396, balance 436");
                var fixture=new Run(45);
                run=Run.Restore(fixture.Capture() with {Gold=80,StakeCap=2,
                    Cards=new[]{Run.HighRoller,Run.HeadPrice,Run.AllFunds,Run.Cautious,3},
                    CardLevels=new[]{1,1,1,1,1},Brands=null});
                BindRun();run.Bet(match.Fighters.MaxBy(f=>f.Power));run.SetStake(80);
                FinishEntry();mouse=Vector2.Zero;step++;clock=0;break;
            case 8 when clock>.85f:
                Verify(run.StakeActive(Run.HighRoller) && run.StakeActive(Run.AllFunds) &&
                    !run.StakeActive(Run.Cautious),"all in statuses");
                SnapshotView("all-in");mouse=CardBtn(2).GetCenter();
                step++;clock=0;break;
            case 9 when clock>.65f:
                SnapshotView("stake-tip");
                run.SetStake(run.StakeFloor);mouse=Vector2.Zero;step++;clock=0;break;
            case 10 when clock>.5f:
                Verify(!run.StakeActive(Run.HighRoller) && !run.StakeActive(Run.AllFunds) &&
                    run.StakeActive(Run.Cautious),"minimum statuses");
                SnapshotView("minimum-bet");
                GD.Print("STAKE CARDS OK");
                Forget();GetTree().Quit();break;
        }
    }

    // Exercise the real texture regions, including icons not in today's random shop.
    void DrawIconProof()
    {
        int page=Math.Clamp(step,0,2);
        pen.DrawRect(new Rect2(0,0,1600,900),new Color("100e13"));
        string group=page switch
        {
            0=>"특성 카드   /   능력치 · 직업 무기 · 기술 · 패시브",
            1=>"성격 · 상태이상 · 무기술 · 마법   /   후원품 · 암거래 · 칭호",
            _=>"재계약 · 붉은 쪽지   /   경기장 효과"
        };
        Text(group,32,32,24,Brass,-1);
        Text($"콜로세움 바운드    {page+1} / 3",1568,32,20,Soft,1);
        int count=page==2?64:128;
        for(int i=0;i<count;i++)
        {
            var frame=page==2?new Rect2(240+i%8*143,67+i/8*102,88,88):
                new Rect2(29+i%16*97,67+i/16*102,88,88);
            PaintIcon(page*128+i,frame,Bronze);
        }
    }
    void CheckIconSheet()
    {
        if(step<0)
        {
            var cards=Enumerable.Range(0,Run.Traits.Length).Select(CardIconIndex).ToHashSet();
            Verify(cards.Count==91 && cards.SetEquals(Enumerable.Range(0,96).Where(i=>i<StatStart || i>=StatStart+5)),"card icon mapping");
            Verify(SupplyStart+Run.Items.Length==GoodsStart && GoodsStart+Run.Goods.Length==TitleStart &&
                TitleStart+Run.TitleNames.Length==DebtIcon,"market icon mapping");
            Verify(PerkStart+Run.PerkNotes.Length==ContractStart && ContractStart+Run.Deals.Length==ForgedIcon &&
                IconSheets.Length*16==ThrowIcon+1,"contract icon mapping");
            for(int i=0;i<IconSheets.Length;i++)
                Verify(IconSheet(i) is {} t && t.GetWidth()==t.GetHeight() && t.GetWidth()>=768,IconSheets[i]);
            step=0;clock=0;return;
        }
        if(clock<.25f)return;
        Capture("icons-"+(step+1));
        if(step==3){GD.Print("ICON ATLAS OK");GetTree().Quit();}
    }
    void CheckBuildView()
    {
        if(step<0)
        {
            title=false;
            run=Run.Restore(new Run(347).BeginSeries(8).Capture() with {
                Cards=new[]{4,11,10,46,12},CardLevels=new[]{2,2,5,1,3},Brands=null});
            run.Inventory[0]=run.Inventory[2]=1;
            BindRun();FinishEntry();
            mouse=CardBtn(2).GetCenter();step=0;clock=0;return;
        }
        if(clock<.7f)return;
        if(step==0)
        {
            Capture("build-bet");mouse=CardBtn(3).GetCenter();return;
        }
        if(step==1)
        {
            Capture("build-narrow");
            Tap(SupplyBtn(1).GetCenter());
            Verify(queuedSupply==2 && run.Inventory[2]==1,"prepare second slot");
            run.Bet(match.Fighters[0]);Primary();
            Verify(phase==Phase.Fight && aim==2 && !charging,"build combat with shield");
            Supply(1);
            match.OnEvent(run.Pick,match.Fighters[1],"패링",0);
            match.OnEvent(run.Pick,match.Fighters[2],"상태이상",0);
            Verify(run.BuildMarks(match.Fighters[1])==1 && run.BuildMarks(match.Fighters[2])==2,"build targets");
            mouse=Vector2.Zero;
        }
        else { Capture("build-fight");GD.Print("BUILD HUD OK");GetTree().Quit(); }
    }
    void CheckSeries()
    {
        if(clock<.45f)return;
        if(step>=28){CheckVault();return;}
        if(step>=20)
        {
            int target=5+(step-20)/2;
            if(step%2==0)
            {
                Verify(title && SeriesGoal==target && !HasRecord,"persistent series goal");
                Capture($"title-{target}");
                BeginNew();
                Verify(run.ContractCount==target && run.Series,"new series target");
                var fixture=new Run(347).BeginSeries(target);
                while(fixture.Phase==Phase.Betting)
                {
                    fixture.Bet(fixture.Match.Fighters.MinBy(f=>f.Power));fixture.Start();fixture.Step(120);fixture.OpenShop();
                }
                run=Run.Restore(fixture.Capture() with {Gold=Run.SeriesDebts.Sum(),Cards=new[]{0,3},CardLevels=new[]{3,4},Brands=null});
                BindRun();arena.Visible=false;FinishEntry();
                while(!run.FinalContract)
                {
                    Verify(run.Repay() && run.CanRenew,"paid before final");
                    Verify(!string.IsNullOrEmpty(NextSiteLabel),"renewal preview");
                    Verify(run.Renew(),"renew through goal");
                    Verify(LoanLines().Length==3,"loan lines");
                }
                Verify(SaveNow(),"save last pact");
                Verify(run.Repay() && phase==Phase.Won,"last payment");
            }
            else
            {
                Verify(bestSeries==target,"victory autosave");
                Capture($"clear-{target}");
                Primary();
                Verify(title && bestSeries==target && SeriesGoal==Math.Min(8,target+1),"one unlock per win");
                if(target==8)
                {
                    GD.Print("SERIES OK | 5 -> 6 -> 7 -> 8 -> 8");
                    OpenVault(0);
                }
            }
            return;
        }
        if(step>=10)
        {
            Capture($"trait-{step-10}");
            if(step==14)
            {
                Forget();ShowTitle();step=20;
            }
            else mouse=CardBtn(step-10).GetCenter();
            return;
        }
        if(step<0)
        {
            Verify(seriesTrial,"series trial launch");
            System.IO.File.Delete(SeriesRecordPath);
            System.IO.File.Delete(VaultFile);ReadVault();
            ReadSeriesRecord();
            title=false;
            run=new Run(347).BeginSeries();
            BindRun();FinishEntry();mouse=Vector2.Zero;
            step=0;clock=0;return;
        }
        if(step==0)
        {
            Verify(phase==Phase.Betting && run.Stake==20 && run.Bets.Count==0,"independent 20G bet");
            Tap(StakePlus.GetCenter());Verify(run.Stake==25,"raise stake");
            Tap(StakeMinus.GetCenter());Verify(run.Stake==20,"lower stake");
            Tap(StakeAll.GetCenter());Verify(run.Stake==40,"maximum stake");
            Tap(StakeBox.GetCenter());Verify(run.Stake==20,"restore default");
            run.Bet(match.Fighters.MaxBy(f=>f.Power));
            step++;clock=0;return;
        }
        if(step==1)
        {
            Capture($"bet-{run.CalendarDay}-{run.Bout}");
            if(run.CalendarDay==2)
            {
                Verify(run.Bout==1 && run.Remaining==1,"next calendar day");
                run=Run.Restore(run.Capture() with
                    {Cards=new[]{Run.HighRoller,Run.HeadPrice,Run.AllFunds,Run.Cautious},CardLevels=new[]{1,1,1,1},Brands=null});
                BindRun();FinishEntry();
                mouse=CardBtn(0).GetCenter();step=10;clock=0;return;
            }
            Tap(MainBtn.GetCenter());mouse=Vector2.Zero;
            Verify(phase==Phase.Fight,"start bout");
            run.Step(120);SkipSettle();return;
        }
        if(step==2 && resultTime>.9f && run.RoundedSurvival && recapTab!=ReceiptTab)
        {
            Tap(RecapButton(ReceiptTab).GetCenter());mouse=Vector2.Zero;clock=0;return;
        }
        if(step==2 && resultTime>.9f)
        {
            Capture($"result-{run.Bout}");
            Verify(SaveNow(),"series save");ReadProgress();
            Verify(restored?.Bout==run.Bout && restored.Series && restored.FixtureList==run.FixtureList,"resume schedule");
            bool more=run.MoreBouts;
            int previous=run.Bout;
            Tap(MainBtn.GetCenter());mouse=Vector2.Zero;
            if(more)Verify(phase==Phase.Betting && run.CalendarDay==1 && run.Bout==previous+1,"same day");
            else
            {
                Verify(phase==Phase.Shop && run.StarterOffer(0),"first day shop");
                Primary();
            }
            FinishEntry();step=0;clock=0;
        }
    }
    void UpdateCheck()
    {
        if(!IsCheck)return;
        clock+=.016667f;
        if(checkMode=="icons"){CheckIconSheet();return;}
        if(checkMode=="builds"){CheckBuildView();return;}
        if(checkMode=="series"){CheckSeries();return;}
        if(checkMode=="inspect"){CheckInspector();return;}
        if(checkMode=="royal"){CheckRoyal();return;}
        if(checkMode=="throw-input"){CheckThrowInput();return;}
        if(checkMode=="chain"){CheckMatchChain();return;}
        if(checkMode=="stream"){CheckAudience();return;}
        if(checkMode=="recap"){CheckRecap();return;}
        if(checkMode=="rewards"){CheckRewardCamera();return;}
        if(checkMode.StartsWith("arts")){CheckArts();return;}
        if(checkMode=="extras"){CheckExtras();return;}
        if(checkMode=="notedesk"){CheckNoteDesk();return;}
        if(checkMode=="expansion"){CheckExpansion();return;}
        if(checkMode=="seals"){CheckSeals();return;}
        if(checkMode is "settle" or "settledead"){CheckSettle();return;}
        if(checkMode=="items"){CheckItems();return;}
        if(checkMode=="toss"){CheckToss();return;}
        if(checkMode=="blows"){CheckBlows();return;}
        if(checkMode=="loan"){CheckLoan();return;}
        if(checkMode=="cut"){CheckCut();return;}
        if(checkMode=="vendor"){CheckVendor();return;}
        if(checkMode=="starter"){CheckStarter();return;}
        if(title){CheckTitle();return;}
        if(!caughtUlt && ultTime is >.7f and <1.42f)
        {
            SnapshotView("11-reversal");
            caughtUlt=true;
        }
        if(!caughtFall && match.Fighters.Any(a=>a.Fallen && actors[a.Kind].Death is >.31f and <.6f) && match.Time>4.7f)
        {
            SnapshotView("13-abyss");caughtFall=true;
        }
        if(!caughtPay && cashChange>0 && cashAge is >.28f and <.44f)
        {
            SnapshotView("14-payout");caughtPay=true;
        }
        if(!caughtSpend && cashChange<0 && cashAge is >.26f and <.45f)
        {
            SnapshotView("15-purchase");caughtSpend=true;
        }
        var f=match.Fighters.First(f=>f.Kind==6);
        var g=match.Fighters.First(f=>f.Kind==5);
        if(!caughtArt && match.Fighters.Any(s=>s.ArtCasting))
        { SnapshotView("17-art");caughtArt=true; }
        if(!caughtPassive && match.Fighters.Any(s=>s.PassiveUsed))
        { SnapshotView("18-passive");caughtPassive=true; }
        if(!caughtStatus && match.Time>5.2f && match.Fighters.Any(s=>s.Ailments.Any(t=>t>0)))
        { SnapshotView("19-status");caughtStatus=true; }
        Vector2 Center(Fighter a)=>actors[a.Kind].Base-new Vector2(0,44);
        switch(step)
        {
            case 0 when clock>.6:
                Verify(run.Gold==Run.OpeningStake && run.Cards.Count==0 && run.Inventory.Sum()==0 && run.TotalStake==Run.OpeningStake,"opening purse");
                Capture("01-arena"); Tap(Center(g));Tap(Center(f));mouse=Center(f);break;
            case 1 when clock>.36:
                Tap(StakePlus.GetCenter());
                Verify(run.Bets.Count==1 && run.Bets[0]==f && run.Stake==run.Gold,"one pick, nothing beyond the purse");
                Capture("02-bet");Tap(MainBtn.GetCenter());mouse=Vector2.Zero;break;
            case 2 when match.Time>1.4f:
                if(checkMode=="save")
                {
                    // Test only. A new run never starts with a potion.
                    run.Inventory[0]=1;Tap(SupplyBtn(0).GetCenter());mouse=actors[f.Kind].Base;
                    Click();UpdateHand(.62f);ReleaseThrow();Verify(shots.Count==1 && SaveNow(),"write probe");
                    GD.Print("SAVED at "+match.Time+"s with projectile");GetTree().Quit();return;
                }
                Verify(run.Gold==0 && run.Actions==0 && SaveNow(),"no starting credits");
                step++;clock=0;break;
            case 3 when match.Time>2.35f:
                Verify(cam.Position.X==0,"seat view");
                Capture("04-fight");mouse=new Vector2(481,295);break;
            case 4 when match.Time>2.83f:
                Verify(cam.Position.X==0 && (focusMix>0 || cam.Fov>29),"mouse does not move the view");
                SnapshotView("16-gaze");mouse=Vector2.Zero;speed=match.Time<9?2:1;step++;break;
            case 25 when clock>1:
                Verify(shots.Count==0 || shots[0].Time>.89f,"resumed flight advances");
                GD.Print("RESTART OK");GetTree().Quit();break;
            case 5 when resultTime>.95f:
                Verify(caughtFall && caughtArt && caughtPassive && caughtStatus && caughtUlt,"combat evidence");
                Verify(run.Actions==0 && run.Survival==(run.Stake+run.BankedPot)*run.OddsQuarters(f)/4 && run.Gold==run.Survival && run.Gold>=51,"survival only");
                Capture("05-result"); Tap(MainBtn.GetCenter());break;
            case 6 when clock>.4f: Capture("08-hall");break;
            case 7:
                MoveFeet(new(-.78f,-1),1f/60);
                if(feet.Z<-.32f) {EnterStation();step++;clock=0;}break;
            case 8 when clock>.23f:
                // A stocked ticket purse, so the tour can buy two cards and a gift.
                ProofStation(Run.Restore(run.Capture() with { Tickets=12 }),Station.Machine);
                Capture("06-shop");firstStock=run.Sale[0];
                int gold=run.Gold;
                Tap(SaleBtn(0).GetCenter());int ticketsAfterBuy=run.Tickets;
                Tap(SaleBtn(0).GetCenter());
                Verify(run.Sale[0]==-1 && run.Tickets==ticketsAfterBuy && run.LevelOf(firstStock)==1 &&
                    ticketsAfterBuy==12-run.CardPrice(firstStock),"one purchase per slot, paid in tickets");
                int price=run.CardPrice(run.Sale[2]);
                Tap(SaleBtn(2).GetCenter());
                Verify(run.Cards.Count==2 && run.Tickets==ticketsAfterBuy-price && run.Gold==gold,"second card from the same shelf");
                // The first vending slot always holds a gift for the fighters.
                proofItem=run.ItemStock[0];
                Verify(!Run.Hostile(proofItem) && Run.Hostile(run.ItemStock[1]),"a gift and a trap in stock");
                Tap(GoodsBtn(0).GetCenter());
                goldAfterBuy=run.Gold;
                Verify(run.Cards.Count==2 && run.Inventory[proofItem]==1 && run.Gold>0,"two cards and a gift");
                step=19;clock=0;break;
            case 19 when clock>.37f:
                mouse=SaleBtn(1).GetCenter(); step=28;clock=0;break;
            case 28 when clock>.34f:
                Verify(ShowCardTips && run.Sale[1]>=0,"shop card tooltip");
                SnapshotView("25-shop-tip");
                step=9;clock=0;EnterPause();Tap(PauseRow(1).GetCenter());break;
            case 9:
                MoveFeet(new(1,-.58f),1f/60);
                if(feet.X>-.16f){EnterStation();step++;clock=0;}break;
            case 10 when clock>.25f:
                Capture("09-debt");Tap(HallOk.GetCenter());Tap(HallBack.GetCenter());break;
            case 11:
                MoveFeet(new(1,.32f),1f/60);
                if(feet.X>3.68f){EnterStation();step++;clock=0;}break;
            case 12 when clock>.28f:
                Capture("10-exit");Tap(HallOk.GetCenter());break;
            case 13 when phase==Phase.Betting && clock>1.5f:
                Capture("07-next");
                Verify(match.Day==2 && run.Inventory[proofItem]==1 && run.LevelOf(firstStock)==1
                    && run.Cards.Count==2 && run.Due<Run.Debts[0],"next match");
                Tap(Center(g));Tap(Center(f));
                Verify(run.Bets.Count==1 && run.Pick==f,"the second click moves the pick");
                speed=1;Tap(MainBtn.GetCenter());step=20;break;
            case 20 when match.Time>1.4f:
                // Press on the slot, let go over the panel: the item stays in hand.
                Tap(SupplyBtn(0).GetCenter());ReleaseThrow();
                Verify(hand.Visible && aim==proofItem && !charging && shots.Count==0,"hand first");
                mouse=new Vector2(699,279);
                Click();
                Verify(charging && run.Inventory[proofItem]==1,"hold without spending");
                clock=0;step++;break;
            case 21 when clock>.61:
                SnapshotView("03-throw");
                var plan=PlanThrow();
                Verify(match.Time>2 && charge>.46f && plan.OnStone,"real time charge");
                ReleaseThrow();
                Verify(shots.Count==1 && run.Inventory[proofItem]==0 && shots[0].Pos==plan.Pos,"charge and release");
                clock=0;step++;break;
            case 22 when clock>.27:
                SnapshotView("20-flight");
                Verify(shots.Count==1 && shots[0].Time>.22f,"in flight");
                // An isolated visual check of an enchant on the current weapon.
                var wearer=match.Fighters.First(s=>s.Alive && s.Kind==6);
                match.Give(wearer,1);
                clock=0;step++;break;
            case 23 when clock>.98f:
                SnapshotView("21-flame");
                Verify(f.Fire && f.WeaponElement==3,"fire sword");
                // Test the same payout path with a full hand. No items or
                // allowances are ever awarded this way in a normal session.
                run=Run.Restore(new Run(347).Capture() with {
                    Cards=new[]{0,16,6,17,22}, CardLevels=new[]{1,1,1,1,1}, Brands=null
                });
                BindRun(); mouse=CardBtn(1).GetCenter();
                step=29;clock=0;break;
            case 29 when clock>.55f:
                Verify(ShowCardTips && IconSheet(0)?.GetWidth()>=768,"illustrated card tooltip");
                SnapshotView("27-cardtip");
                run.Bet(g);run.Bet(f);
                Verify(run.Cards.Count==5 && run.Bets.Count==1 && run.Bets[0]==f,
                    "a full rack still allows exactly one pick");
                Primary();match.Give(f,1);
                mouse=Vector2.Zero;clock=0;step++;break;
            case 30 when cardPulse[0] is >.26f and <.41f && cardPulse[3]>.26f:
                Verify(run.Pot>0 && run.Actions==0 && receiptGold.Sum()>0 && receiptGold.Sum()<=run.Pot,
                    "single gold amount on a stacked proc");
                SnapshotView("26-chain");
                ProofStation(EmptyProofShop(1),Station.Machine);
                proofStock=run.Sale[0];
                Verify(proofStock>=0 && run.Tickets<run.CardPrice(proofStock),"too few tickets for the first card");
                Tap(SaleBtn(0).GetCenter());step=31;break;
            case 31 when clock>.45f:
                CheckCreditPurchase();break;
            case 32 when clock>2.04f:
                SnapshotView("29-repay");
                Tap(RenewButton.GetCenter());ProofNotes();
                Verify(PactModal && match.Day==1 && phase==Phase.Shop && run.Round==0,
                    "the next pact is shown without signing");
                mouse=SignButton.GetCenter();
                step=33;clock=0;break;
            case 33 when clock>.32f:
                SnapshotView("30-relics");
                Tap(SignButton.GetCenter());
                mouse=Vector2.Zero;step=34;clock=0;break;
            case 34 when clock>.94f:
                CheckRenewal();break;
            case 35 when clock>.46f:
                CheckPactBranches();break;
            case 24 when deathClock>1.99f:
                SnapshotView("22-default");step=26;break;
            case 26 when deathClock>2.97f:
                SnapshotView("23-fall");step++;break;
            case 27 when deathClock>4.21f:
                SnapshotView("24-end");
                Verify(!HasRecord && !System.IO.File.Exists(savePath),"loss clears active contract");
                Tap(DeathMenu.GetCenter());
                Verify(title,"death menu");
                BeginNew();SaveNow();step=14;clock=0;Tap(MenuButton.GetCenter());Tap(PauseRow(1).GetCenter());break;
        }
        if(clock>47){GD.PrintErr("proof failed at "+step);GetTree().Quit(1);}
    }
}

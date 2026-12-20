using Godot;

public partial class Game
{
    // Show the actual machine before and after a retry, including the
    // transition from default to a new saved contract.
    void CheckStarter()
    {
        switch(step)
        {
            case -1:
                title=false;
                ProofStation(Run.Restore(EmptyProofShop(1).Capture() with {Tickets=2,Gold=60}),Station.Machine);
                firstStock=run.Sale[1];
                Verify(firstStock==1 && run.StarterOffer(1),"smoke card on starter shelf");
                step=0;break;
            case 0 when clock>.62f:
                Capture("01-machine");mouse=SaleBtn(1).GetCenter();break;
            case 1 when clock>.35f:
                Capture("02-starter");
                Tap(SaleBtn(1).GetCenter());mouse=Vector2.Zero;
                Verify(run.Tickets==0 && run.StarterReady(firstStock) && !run.StarterOffer(0),"starter bought once");
                break;
            case 2 when clock>1.25f:
                Capture("03-bought");Primary();FinishEntry();mouse=CardBtn(0).GetCenter();break;
            case 3 when clock>.9f:
                Capture("04-next-bet");mouse=Vector2.Zero;
                run.Bet(match.Fighters[0]);Primary();
                var pick=run.Pick;
                var foe=match.Fighters[1];
                match.OnEvent(pick,foe,"회피",0);
                match.OnEvent(pick,foe,"정타",1);
                Verify(run.Pot==6+run.StarterBonusAmount && recent?.Key==Run.StarterAward && !run.StarterReady(firstStock),"first link paid and prompt removed");
                break;
            case 4 when clock>.96f:
                Capture("05-paid");
                ProofStation(Run.Restore(EmptyProofShop(3).Capture() with {FirstPurchase=run.FirstPurchase}),Station.Exit);
                Tap(HallOk.GetCenter());
                Verify(Executing && run.CanRetryStarter,"default made a retry available");
                SkipExecution();break;
            case 5 when clock>.7f:
                Capture("06-retry");
                Tap(RetrySame.GetCenter());
                Verify(phase==Phase.Betting && run.Retry?.Pick.Card==firstStock && run.Tickets==2 && run.Cards.Count==0,"reservation, no free copy");
                ReadProgress();
                Verify(restored?.Retry==run.Retry,"new save has the reservation");
                restored.Bet(restored.Match.Fighters[0]);
                restored.Start();restored.Step(120);restored.OpenShop();
                ProofStation(restored,Station.Machine);
                Verify(run.Sale[1]==firstStock && run.StarterOffer(1),"reservation on the same shelf");
                break;
            case 6 when clock>.62f:
                SnapshotView("07-reserved");
                Tap(SaleBtn(1).GetCenter());
                Verify(run.StarterReady(firstStock) && run.Tickets==0,"reservation paid for");
                GD.Print("STARTER CARDS OK");Forget();GetTree().Quit();return;
        }
        Verify(clock<12,"starter step "+step);
    }
}

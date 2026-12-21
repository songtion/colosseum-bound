using Godot;
using System.Linq;

public partial class Game
{
    void CheckVault()
    {
        switch(step)
        {
            case 28:
                Verify(vaultOpen && vault.Deck.Length>0 && vault.Wall[0]!=null,"wallet and masks on victory");
                Capture("wallet");VaultClick(WalletRow(0).GetCenter());VaultClick(VaultTab(1).GetCenter());
                VaultClick(RecallBtn.GetCenter());break;
            case 29:
                Capture("masks");VaultClick(VaultTab(2).GetCenter());VaultClick(PaperRow(2).GetCenter());break;
            case 30:
                Capture("forgery");VaultClick(VaultTab(3).GetCenter());break;
            case 31:
                Capture("seal");VaultClick(FinalDoor.GetCenter());break;
            case 32:
                if(escapeAge<2.6f)return;
                Capture("door");LeaveVault();ShowTitle();
                Verify(vault.Free && vault.Selected==0 && vault.Wallet==vault.Deck[0] && vault.Paper==Run.Forgery.Noble,"vault persistence");
                StartWithVault();VaultClick(VaultGo.GetCenter());
                Verify(run.ImperialSeal && run.Tickets==7 && run.Due==119 && run.Match.Recalled==vault.Wall[0].Face,"next run prepared");
                while(run.Phase==Phase.Betting)
                {
                    run.Bet(run.Match.Fighters[0]);run.Start();run.Step(120);run.OpenShop();
                }
                Verify(run.Sale.Contains(vault.Wallet),"inherited card on first shelf");
                arena.Visible=false;EnterHall();feet=new(Cellar.VaultX,0,1.45f);yaw=Mathf.Pi;PlaceCamera();break;
            case 33:
                Capture("hall-vault");
                feet.Z=3.15f;PlaceCamera();EnterStation();
                Verify(vaultOpen && vaultPage==1,"walk to vault");break;
            case 34:
                Capture("gallery");LeaveVault();
                run=Run.Restore(run.Capture() with {Gold=1000000});
                while(run.Round<4)
                {
                    Verify(run.Repay() && run.Renew(run.BonusNeedsExchange?-2:-1),"renew for veto");
                }
                feet=new(4,0,-.8f);EnterStation();
                Verify(run.CanVeto && station==Station.Exit,"seal at arena gate");break;
            case 35:
                Capture("veto");
                int was=run.PendingRoyal;
                Tap(SealGate.GetCenter());
                Verify(run.PendingRoyal!=was && !run.CanVeto,"imperial rule changed");
                run=new Run(347).BeginSeries(8);
                run.TakeHeirlooms(-1,null,Run.Forgery.Mad,true);
                BindRun();FinishEntry();mouse=Vector2.Zero;loanNote=false;
                run.Bet(match.Fighters.Where(f=>run.BetBlock(f)==null && run.MadBonus(f)).MaxBy(f=>f.Power));
                break;
            case 36:
                Verify(run.MadBonus(run.Pick),"mad bonus on selected fighter");
                Capture("mad");
                run=Run.Restore(new Run(347).BeginSeries(8).Capture() with
                    {Cards=new[]{1,Run.Image,0,Run.Spellblade,8},CardLevels=new[]{1,1,1,1,1},Brands=null});
                BindRun();FinishEntry();loanNote=false;
                run.Bet(match.Fighters.Single(f=>f.Kind==3));
                mouse=CardBtn(3).GetCenter();break;
            case 37:
                Capture("build-deck");
                mouse=Vector2.Zero;Primary();break;
            case 38:
                Verify(phase==Phase.Fight,"series build started");
                // One real dodge with two prior hits tests both conversions.
                var hero=run.Pick;
                hero.Hits=2;
                match.OnEvent(hero,match.Fighters.First(f=>f!=hero),"회피",0);
                Verify(run.ChainLength==5 && run.LastRoute=="회피 → 정타 → 스킬","mixed chain");
                step++;clock=0;break;
            case 39:
                Capture("build-chain");
                Forget();
                GD.Print("VAULT OK");GetTree().Quit();break;
        }
    }
}

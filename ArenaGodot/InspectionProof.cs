using Godot;
using System.Linq;

// Drive the actual arena controls. Only the initial collection and seals are seeded.
public partial class Game
{
    Fighter previewA,previewB;
    void CheckInspector()
    {
        if(clock<.34f)return;
        if(step==-1)
        {
            title=false;
            int[] ids={0,1,4,8,Run.HighRoller};
            run=Run.Restore(new Run(347).Capture() with
                {Cards=ids,CardLevels=new[]{6,2,1,1,2},Brands=null});
            run.Training[0]=run.Training[8]=run.Training[Run.HighRoller]=2;
            run.Training[1]=1;
            run.SetStake(run.StakeLimit);
            Verify(run.StakeActive(Run.HighRoller),"qualifying stake");
            BindRun();FinishEntry();loanNote=false;
            mouse=Vector2.Zero;
            step=0;clock=0;
            return;
        }
        Vector2 Target(Fighter f)=>new(actors[f.Kind].Base.X,OddsY(f)-24);
        switch(step)
        {
            case 0:
                previewA=match.Fighters.MinBy(f=>actors[f.Kind].Base.X);
                previewB=match.Fighters.First(f=>f.Group!=previewA.Group && !InspectRect(previewA).HasPoint(Target(f)));
                mouse=Target(previewA);
                step++;clock=0;break;
            case 1:
                Verify(hover==previewA && run.Pick==null,"hover previews without wagering");
                Capture("01-preview");
                Tap(mouse);mouse=Target(previewB);break;
            case 2:
                Verify(hover==previewA && pinnedFighter==previewA && run.Pick==previewA,"click holds scout through pointer motion");
                Capture("02-pinned");
                Tap(mouse);mouse=Vector2.Zero;break;
            case 3:
                Verify(hover==previewB && pinnedFighter==previewB && run.Pick==previewB,"switch scout and wager");
                Capture("03-switched");
                Tap(new Vector2(800,535));break;
            case 4:
                Verify(pinnedFighter==null && hover==null && run.Pick==previewB,"outside clears scout only");
                var third=match.Fighters.First(f=>f.Group!=previewA.Group && f.Group!=previewB.Group);
                Tap(Target(third));mouse=Vector2.Zero;
                Verify(pinnedFighter==third,"third class");
                step++;clock=0;break;
            case 5:
                Capture("04-third");
                var pick=run.Pick;
                Tap(InspectClose(pick).GetCenter());
                Verify(pinnedFighter==null && run.Pick==pick,"close without bet change");
                mouse=CardBtn(0).GetCenter();break;
            case 6:
                Capture("05-training");
                var trial=Run.Restore(run.Capture());
                trial.Start();trial.Step(120);
                run.Bet(match.Fighters.First(f=>f.Kind==trial.Match.Fighters.Where(g=>g.Alive).MaxBy(g=>g.Hits).Kind));
                Tap(MainBtn.GetCenter());mouse=Vector2.Zero;
                Verify(phase==Phase.Fight && pinnedFighter==null,"fight clears inspection");
                break;
            case 7 when match.Time>.5f:
                Primary();
                mouse=actors[run.Pick.Kind].Base.Lerp(actors[run.Pick.Kind].Top,.5f);
                Tap(mouse);mouse=Vector2.Zero;
                Verify(paused && pinnedFighter!=null,"inspect paused fighter");
                step++;clock=0;break;
            case 8:
                Verify(hover==pinnedFighter,"pause pin");
                Capture("06-paused");
                mouse=actors[hover.Kind].Base.Lerp(actors[hover.Kind].Top,.5f);
                using(var esc=new InputEventKey{Keycode=Key.Escape,Pressed=true})HandlePlayInput(esc);
                UpdateInspection();
                Verify(hover==null && pinnedFighter==null && !pauseMenu,"Escape dismisses even under pointer");
                mouse=Vector2.Zero;
                Primary();
                Verify(!paused && pinnedFighter==null,"resume removes scout");break;
            case 9 when phase==Phase.Result && !Settling:
                Verify(run.RaisedMask!=0 && run.Training[Run.HighRoller]==0 && run.LevelOf(Run.HighRoller)==3,"growth at settlement");
                Capture("07-settled");
                Verify(SaveNow(),"save growth");
                ReadProgress();
                Verify(restored!=null && restored.Training.SequenceEqual(run.Training) &&
                    restored.RaisedMask==run.RaisedMask && restored.CardLevels.SequenceEqual(run.CardLevels),"growth receipt restored");
                GD.Print("INSPECT AND TRAINING OK");
                Forget();GetTree().Quit();break;
        }
        Verify(clock<65,"inspector timeout "+step);
    }
}

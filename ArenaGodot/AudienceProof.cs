using Godot;
using System.Linq;

// Standalone streamer-mode regression. Uses the normal UI handlers and a separate test save.
public partial class Game
{
    void CheckAudience()
    {
        void Press(Vector2 p,MouseButton b=MouseButton.Left)
        {
            mouse=p;
            HandlePlayInput(new InputEventMouseButton{Pressed=true,ButtonIndex=b,Position=p});
        }
        switch(step)
        {
            case -1:
                title=false;run=new Run(347);BindRun();mouse=Vector2.Zero;
                viewerGoal=52;
                step=0;clock=0;break;
            case 0 when clock>4.5f:
                Verify(!streamerMode && viewerBets.Count==0,"stream mode defaults off without demo bets");
                SnapshotView("stream-default-off");
                run.Bet(match.Fighters.OrderByDescending(f=>f.Power).First());
                Press(StreamButton.GetCenter());
                Verify(streamerMode,"enable from default");
                Press(StreamButton.GetCenter());
                Verify(!streamerMode,"stream toggle off");
                Press(StreamButton.GetCenter());
                Verify(streamerMode,"stream toggle on");
                step++;break;
            case 1 when viewerBets.Count==viewerGoal && viewerBets[^1].Age>.5f:
                Verify(room==null && viewerBets.Select(b=>b.Id).Distinct().Count()==viewerGoal,"one mock pick per viewer");
                SnapshotView("stream-betting");
                mouse=AudienceRow(viewerBets.GroupBy(b=>b.Pick.Kind).MaxBy(g=>g.Count()).Key).GetCenter();
                step++;clock=0;break;
            case 2 when clock>.35f:
                SnapshotView("stream-names");
                int stake=run.Stake;
                Press(mouse,MouseButton.WheelDown);
                Verify(run.Stake==stake,"viewer list scroll must not change stake");
                Press(ViewerButton.GetCenter());
                Verify(viewerPanel,"viewer panel opens");
                step++;clock=0;break;
            case 3 when clock>.3f:
                SnapshotView("stream-invite");Press(ViewerBack.GetCenter());
                Verify(!viewerPanel,"viewer panel closes");
                Primary();mouse=Vector2.Zero;speed=2;step++;clock=0;break;
            case 4 when phase==Phase.Result && resultTime>4:
                Verify(viewerScored && viewerRecord.Count==viewerGoal && viewerBets.All(b=>RecordOf(b.Id).Total==1 && RecordOf(b.Id).Hit==(b.Pick.Alive?1:0)),"score each viewer exactly once");
                SnapshotView("stream-results");
                Press(ViewerList.GetCenter());Press(ViewerNext.GetCenter());
                Verify(showEveryone && viewerPage==1 && ViewerCount==viewerGoal,"page through all viewers");
                Verify(SaveNow(),"viewer results saved");
                ReadProgress();Verify(restored!=null,"viewer restore");
                LoadContract();ScoreAudience();
                Verify(viewerBets.Count==52 && viewerBets.All(b=>RecordOf(b.Id).Total==1 && RecordOf(b.Id).Hit==(b.Pick.Alive?1:0)),"no double credit on resume");
                Forget();
                GD.Print("STREAM VIEWERS OK");
                GetTree().Quit();step++;break;
        }
        Verify(clock<120,"viewer proof timeout");
    }
}

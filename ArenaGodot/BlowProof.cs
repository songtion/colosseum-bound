using Godot;

// --checkpoint-probe=blows films the first seconds of a real fight, for judging how hits read.
// Run with --fixed-fps 30 so the pictures are evenly spaced.
public partial class Game
{
    int blowFrame;
    void CheckBlows()
    {
        if(blowFrame==0)
        {
            title=false;mouse=Vector2.Zero;paused=false;
            run=Run.Restore(new Run(347).Capture());
            BindRun();FinishEntry();speed=1;
            run.Bet(match.Fighters[0]);
            using var key=new InputEventKey{Keycode=Key.Space,Pressed=true};
            HandlePlayInput(key);
            Verify(phase==Phase.Fight,"blows fight");
        }
        if(++blowFrame<75)return;
        RenderingServer.ForceDraw(false);
        using var image=GetViewport().GetTexture().GetImage();
        image.SavePng(System.IO.Path.Combine(proof,$"blow-{blowFrame:000}.png"));
        if(blowFrame<195)return;
        GD.Print("BLOWS OK");GetTree().Quit();
    }
}

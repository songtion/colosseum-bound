using Godot;
using System;
using System.Linq;
using NV=System.Numerics.Vector2;

// --proof=<folder> --checkpoint-probe=toss. Throws every good once on bare stone
// and once at a fighter, and photographs the landing up close. TOSS_ITEMS=1,2 picks some.
public partial class Game
{
    int tossCase=-1,tossBody=2,tossShot;
    float tossClock,tossZero;
    int[] tossItems;
    Fighter tossWho;
    Shot tossed;
    static readonly NV TossSpot=new(0,2.4f);
    static readonly float[] TossBare={-.1f,.05f,.17f,.42f,1f}, TossBody={-.08f,.1f,.24f,.42f,1.1f};
    static readonly bool tossFilm=System.Environment.GetEnvironmentVariable("TOSS_FILM")=="1";
    int tossFrame;
    void TossPhoto(string name)
    {
        RenderingServer.ForceDraw(false);
        using var image=GetViewport().GetTexture().GetImage();
        float px=image.GetWidth()/1600f;
        var c=Screen(TossSpot,.6f);
        using var cut=image.GetRegion(new Rect2I((int)((c.X-170)*px),(int)((c.Y-150)*px),(int)(340*px),(int)(255*px)));
        cut.SavePng(System.IO.Path.Combine(proof,name));
    }
    void CheckToss()
    {
        const float dt=1/60f;
        if(tossItems==null)
        {
            tossItems=System.Environment.GetEnvironmentVariable("TOSS_ITEMS") is {} only?only.Split(',').Select(int.Parse).ToArray():Enumerable.Range(0,28).ToArray();
            Modulate=Colors.Transparent; // Only the arena, no panels.
        }
        int item=tossed?.Item ?? 0;
        if(tossBody>1 || tossShot>=TossBody.Length)
        {
            if(++tossBody>1)
            {
                tossBody=0;
                if(++tossCase>=tossItems.Length){GD.Print("TOSS OK");GetTree().Quit();return;}
                title=false;mouse=Vector2.Zero;paused=false;
                run=Run.Restore(new Run(347).Capture());
                BindRun();FinishEntry();speed=1;
                run.Bet(match.Fighters[0]);
                using var key=new InputEventKey{Keycode=Key.Space,Pressed=true};
                HandlePlayInput(key);
                Verify(phase==Phase.Fight,"toss fight");
                paused=true;
            }
            item=tossItems[tossCase];
            ClearThrows();itemBlasts.Clear();scars.Clear();
            foreach(var f in match.Fighters){f.Pos=new NV(1.9f*f.Kind-6.6f,-3.4f);f.Shield=f.Guard=f.Crown=f.Bounty=false;f.Hex=f.Flag=f.Root=0;}
            tossWho=match.Fighters[(item*3+1)%8];
            if(tossBody==1)tossWho.Pos=TossSpot;
            tossed=new Shot{GroundScale=match.FloorScale,Item=item,Pos=TossSpot,From=Pos(new NV(.7f,8.6f),3.2f),Duration=.62f,Scale=1};
            // Gifts are caught on contact; bombs and traps go off once they come to rest.
            tossZero=Run.ItemMode[item]==0 || tossBody==0 && tossed.Rest-tossed.Duration>.05f?tossed.Duration:tossed.Rest;
            SpawnShot(tossed);
            tossShot=0;tossClock=0;tossFrame=0;
            RefreshActors(1);
            return;
        }
        if(tossClock>=tossZero+(tossBody==0?TossBare:TossBody)[tossShot])
        {
            TossPhoto($"toss-{item:00}-{tossBody}-{tossShot}.png");
            if(++tossShot==TossBody.Length && tossBody==1)GD.Print($"TOSS {item} {Run.Items[item]}");
        }
        // TOSS_FILM=1 also keeps every second frame, for a moving picture.
        if(tossFilm && tossClock>.2f && ++tossFrame%2==0)TossPhoto($"film-{item:00}-{tossBody}-{tossFrame/2:000}.png");
        UpdateShots(dt);RefreshActors(dt);TickCombatFx(dt);
        tossClock+=dt;
    }
}

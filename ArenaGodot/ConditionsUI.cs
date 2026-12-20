using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    static readonly Color ArtTint=new("a0cafa"),PassiveTint=new("ebafef");
    static readonly string[] AilmentCues={"venom","rend","frost","scorch","shock","venom"};
    static readonly string[] ArtCues={"edge","edge","metal","keys","edge","edge","rend","rend",
        "shock","frost","scorch","awakening","skill","venom","awakening","frost",
        "skill","metal","edge","metal","metal","edge","edge","skill",
        "awakening","metal","hit","edge","edge","shock","edge","metal",
        "frost","awakening","shock","scorch","frost","frost","scorch","shock",
        "scorch","awakening","rend","rend","venom","skill","shock","scorch"};
    float feedTime;
    string feedText="";
    Color feedTint;

    // Never replace the central payment calculation with a combat notification.
    void Note(Fighter owner,string what,Color ink,float seconds=.95f)
    {
        if(!run.Bets.Contains(owner) || feedTime>seconds-.36f)return;
        feedTime=seconds;feedText=owner.Name+"   /   "+what;feedTint=ink;
    }

    void StatusMarks(Fighter f,V left,float width,bool picked)
    {
        int most=-1,active=0;
        for(int i=0;i<Fighter.Elements.Length;i++)
        {
            if(f.Ailments[i]>0)active++;
            if(f.Buildup[i]>3 && (most<0 || f.Buildup[i]>f.Buildup[most]))most=i;
        }
        if(most>=0)
        {
            float size=(width-4)*Math.Min(1,f.Buildup[most]/100);
            pen.DrawRect(new Rect2(left+new V(0,11),new V(width,6)),Ink);
            pen.DrawRect(new Rect2(left+new V(2,12),new V(size,3)),AilmentFxColors[most]);
        }
        float x=left.X+width/2;
        float y=left.Y-(picked || f==lookTarget?37:14);
        string buff=f.UltTimer>0?(f.Kind==1?"무적":"흡혈"):f.PassiveTime>0?f.PassiveName:"";
        if(f.Fire||f.Shield)buff+=(f.Fire?" 화염검":"")+(f.Shield?" 방패":"");
        if(buff.Length>0)
        {
            if(y>=81)
            {
                Text(buff,x,y,16,f.UltTimer>0?Red:PassiveTint,0,123);
                occupied.Add(new(x-61,y-10,122,20));
            }
            y-=21;
        }
        if(active==0 || y<81)return;
        occupied.Add(new(x-active*19,y-11,active*38,22));
        float px=x-(active-1)*19;
        for(int i=0;i<Fighter.Elements.Length;i++)
        {
            if(f.Ailments[i]<=0)continue;
            pen.DrawRect(new(px-18,y-10,36,21),new Color(Ink,.88f));
            Text(Fighter.Elements[i],px,y,15,AilmentFxColors[i],0,34);
            px+=38;
        }
    }
}

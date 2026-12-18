using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using NV=System.Numerics.Vector2;

// Seen from the seat: before the betting starts the portcullises are winched
// up, a plank drawbridge swings down over the chasm, every gladiator walks
// across from their own gate, the bridge winches back up and the bars drop. When the crowd gauge bursts the lens tips up to the stands.
public partial class Game
{
    // Per fighter: bars rise, the bridge swings down, the fighter crosses and
    // walks to the spot, the bridge swings back up, then the bars drop.
    const float GateOpen=.45f, BridgeFrom=.3f, BridgeTime=.55f, WalkFrom=.9f, WalkTime=1.7f, Stagger=.11f,
        BridgeUp=.6f, GateDrop=.45f;
    float entry=99, crowdHeat;
    readonly int[] entryGate=new int[8];
    readonly float[] entryDelay=new float[8];
    float EntryEnd=>WalkFrom+WalkTime+Stagger*7+BridgeUp+GateDrop+.05f;
    bool EntryLive=>entry<EntryEnd && phase==Phase.Betting && arena.Visible;

    void BeginEntry()
    {
        entry=0;
        var free=Enumerable.Range(0,arena.Gates.Count).ToList();
        // Fighters furthest from any gate choose first so nobody crosses the whole sand.
        var order=match.Fighters.OrderBy(f=>Gap(f,Nearest(f,free))).Reverse().ToList();
        int k=0;
        foreach(var f in match.Fighters.OrderBy(f=>f.Kind))entryDelay[f.Kind]=Stagger*(k++);
        foreach(var f in order)
        {
            int g=Nearest(f,free);
            entryGate[f.Kind]=g;free.Remove(g);
        }
        LiftGates();
    }
    int Nearest(Fighter f,List<int> free)=>free.Count==0?0:free.MinBy(g=>Gap(f,g));
    float Gap(Fighter f,int g)
    {
        var d=arena.Gates[g].Door;var p=match.DisplayPos(f);
        return new Vector2(d.X-p.X,d.Z-p.Y).Length();
    }
    void FinishEntry(){entry=99;LiftGates();}

    void TickEntry(float dt)
    {
        if(entry<EntryEnd){entry+=dt;LiftGates();}
        // The crowd stirs with the gauge and goes wild in a frenzy.
        float want=phase==Phase.Fight?(run.Frenzy?1:.22f*run.Hype/Run.HypeFull):0;
        crowdHeat+=(want-crowdHeat)*Math.Min(1,dt*(want>crowdHeat?7:2));
        arena.SetCrowd(crowdHeat);
    }
    void LiftGates()
    {
        foreach(var g in arena.Gates)
        {
            g.Bars.Position=Vector3.Zero;
            g.Bridge.Visible=false;
            g.Bridge.Rotation=new(-MathF.PI/2,g.Bridge.Rotation.Y,0);
        }
        if(!EntryLive)return;
        foreach(var f in match.Fighters)
        {
            var g=arena.Gates[entryGate[f.Kind]];
            float t=entry-entryDelay[f.Kind];
            float done=WalkFrom+WalkTime;
            float up=Mathf.SmoothStep(0,1,t/GateOpen);
            float raise=Mathf.Clamp((t-done)/BridgeUp,0,1);
            float down=Mathf.SmoothStep(0,1,(t-done-BridgeUp)/GateDrop);
            g.Bars.Position=Vector3.Up*2.35f*up*(1-down);
            // The bridge drops with a small bounce, then winches back up.
            float lower=Math.Clamp((t-BridgeFrom)/BridgeTime,0,1);
            float flat=lower*lower*(1+.25f*MathF.Sin(MathF.PI*lower))*(1-Mathf.SmoothStep(0,1,raise));
            g.Bridge.Visible=t>0 && raise<1;
            g.Bridge.Rotation=new(-MathF.PI/2*(1-Math.Min(1,flat)),g.Bridge.Rotation.Y,0);
        }
    }
    // Where a fighter stands while walking in; false once they have arrived.
    bool Entering(Fighter f,ref NV at,ref float hop,ref float move,ref float facing)
    {
        if(!EntryLive)return false;
        float t=entry-entryDelay[f.Kind];
        var gate=arena.Gates[entryGate[f.Kind]];
        var door=new NV(gate.Door.X,gate.Door.Z);
        var land=new NV(gate.Landing.X,gate.Landing.Z);
        var to=at;
        if(t<WalkFrom){at=door;facing=MathF.Atan2(land.X-door.X,land.Y-door.Y);move=0;return true;}
        float u=Math.Clamp((t-WalkFrom)/WalkTime,0,1);
        if(u>=1)return false;
        // Across the planks, then on to the starting spot at an even pace.
        float a=NV.Distance(door,land), b=NV.Distance(land,to);
        float s=(1-(1-u)*(1-u)*.35f-(1-u)*.65f)*(a+b);
        NV from,dest;float k;
        if(s<a){from=door;dest=land;k=s/a;}else{from=land;dest=to;k=b<.001f?1:(s-a)/b;}
        at=NV.Lerp(from,dest,k);
        var d=dest-from;
        if(d.LengthSquared()>.0001f)facing=MathF.Atan2(d.X,d.Y);
        hop=s<a?.06f:0;
        move=1;
        return true;
    }
    bool Arrived(Fighter f)=>!EntryLive || entry-entryDelay[f.Kind]>=WalkFrom+WalkTime;

    // 0..1: the lens tips up to the stands for the first moments of a frenzy.
}

using Godot;
using System;
using System.Linq;
using static System.MathF;
using V=Godot.Vector3;

// Keyed weapon work for the arena, in the manner of GladiatorCleave.cs. An act has two
// halves that meet at the blow: `Up` runs over the windup and `Down` over the recovery,
// both from 0 to 1. Pose() blends its own stance towards the act before the limbs are solved,
// so walking, being hit and dying still work on top of it.
public partial class Gladiator
{
    sealed record Key(float T,V Hip,float Twist,float Lean,float Tilt,V Hand,V Axis,V Edge,V Off,V OffAxis,float Nod=0,V FootR=default,V FootL=default,float Heel=0);
    sealed record Act(Key[] Up,Key[] Down);

    static readonly V In=new(0,0,1);
    static readonly Act Stab=MakeStab(false), Lunge2=MakeStab(true), Slash=MakeSlash(), Cross=MakeCross(), Invoke=MakeInvoke(), Sweep=MakeSweep(), Chop=MakeChop();

    static Act MakeStab(bool spear)
    {
        V H(float x,float y,float z,V two)=>spear?two:new(x,y,z);
        var hit=new Key(1,new(.03f,-.13f,.30f),spear?.5f:.78f,.42f,.02f,H(.02f,.40f,1.0f,new(-.02f,.36f,1.0f)),new(0,.03f,1),V.Up,new(.52f,.22f,-.24f),new(.3f,.6f,.2f),-.12f,default,new(.02f,0,.36f),.42f);
        return new(new[]
        {
            new Key(0,V.Zero,.125f,.10f,0,H(-.43f,.10f,.41f,new(-.23f,.25f,.46f)),spear?new(-.7f,.4f,.7f):new(-.10f,.30f,1),V.Up,new(.42f,.1f,.42f),V.Up),
            new Key(.3f,new(.02f,-.05f,.05f),.34f,.22f,.02f,H(-.34f,.12f,.5f,new(-.18f,.18f,.52f)),new(-.05f,-.08f,1),V.Up,new(.36f,.16f,.46f),V.Up,.04f),
            new Key(.66f,new(-.04f,-.05f,-.15f),spear?-.36f:-.78f,-.03f,-.05f,H(-.47f,.27f,-.08f,new(-.27f,.34f,.20f)),new(.04f,.03f,1),V.Up,new(.17f,.40f,.62f),new(.1f,.9f,.3f),0,default,new(.01f,.05f,.06f)),
            new Key(.87f,new(-.045f,-.07f,-.19f),spear?-.46f:-.92f,-.06f,-.06f,H(-.48f,.29f,-.14f,new(-.28f,.36f,.13f)),new(.03f,.02f,1),V.Up,new(.14f,.42f,.65f),new(.1f,.9f,.3f),-.03f,default,new(.02f,.09f,.16f)),
            hit,
        },new[]
        {
            hit with {T=0}, hit with {T=.16f,Hip=new(.03f,-.155f,.33f),Lean=.47f,Hand=hit.Hand+new V(0,-.01f,.05f)}, hit with {T=.34f,Hip=new(.02f,-.14f,.29f)},
            new Key(.62f,new(-.02f,-.05f,.08f),.05f,.14f,-.02f,H(-.30f,.26f,.55f,new(-.22f,.32f,.56f)),new(-.05f,.12f,1),V.Up,new(.46f,.2f,.2f),V.Up,0,default,new(.01f,.04f,.16f),.1f),
            new Key(1,V.Zero,.125f,.10f,0,H(-.43f,.10f,.41f,new(-.23f,.25f,.46f)),spear?new(-.7f,.4f,.7f):new(-.10f,.30f,1),V.Up,new(.42f,.1f,.42f),V.Up),
        });
    }
    static Act MakeSlash()
    {
        var hit=new Key(1,new(.04f,-.10f,.22f),.36f,.36f,.04f,new(-.04f,.38f,.80f),new(-.12f,.12f,1),new(.62f,-.78f,0),new(.50f,.24f,-.10f),new(.3f,.8f,0),-.1f,default,new(.03f,0,.28f),.36f);
        return new(new[]
        {
            new Key(0,V.Zero,.125f,.08f,0,new(-.43f,.10f,.41f),new(-.1f,.32f,.9f),V.Up,new(.42f,.1f,.42f),V.Up),
            new Key(.28f,new(.03f,-.06f,.04f),.42f,.24f,.03f,new(-.26f,.02f,.50f),new(.1f,-.3f,.95f),new(-.3f,.8f,.3f),new(.36f,.18f,.44f),V.Up,.05f),
            new Key(.64f,new(-.06f,.01f,-.12f),-.80f,-.13f,-.09f,new(-.50f,.86f,.0f),new(-.42f,.80f,-.42f),new(.1f,.45f,.88f),new(.14f,.38f,.62f),new(.2f,.9f,.3f),0,default,new(.02f,.10f,.08f)),
            new Key(.86f,new(-.07f,.015f,-.15f),-.98f,-.18f,-.11f,new(-.49f,.92f,-.08f),new(-.36f,.62f,-.70f),new(.1f,.74f,.66f),new(.10f,.40f,.66f),new(.2f,.9f,.3f),-.03f,default,new(.03f,.12f,.18f)),
            hit,
        },new[]
        {
            hit with {T=0},
            new Key(.17f,new(.07f,-.14f,.25f),.98f,.46f,.10f,new(.40f,.02f,.60f),new(.78f,-.36f,.50f),new(.42f,-.88f,0),new(.48f,.30f,-.26f),new(.3f,.8f,-.2f),-.16f,default,new(.03f,0,.28f),.42f),
            new Key(.36f,new(.07f,-.13f,.23f),1.02f,.44f,.10f,new(.43f,.0f,.54f),new(.86f,-.40f,.32f),new(.40f,-.90f,0),new(.48f,.30f,-.26f),new(.3f,.8f,-.2f),-.14f,default,new(.03f,0,.28f),.38f),
            new Key(.66f,new(-.01f,-.05f,.06f),.30f,.16f,0,new(-.08f,.22f,.60f),new(.1f,.25f,.95f),new(.2f,-.6f,.3f),new(.46f,.18f,.2f),V.Up,0,default,new(.01f,.05f,.12f),.1f),
            new Key(1,V.Zero,.125f,.08f,0,new(-.43f,.10f,.41f),new(-.1f,.32f,.9f),V.Up,new(.42f,.1f,.42f),V.Up),
        });
    }
    static Act MakeCross()
    {
        var hit=new Key(1,new(0,-.13f,.27f),.12f,.44f,0,new(.02f,.32f,.78f),new(.42f,-.05f,.9f),new(.7f,-.7f,0),new(-.02f,.40f,.74f),new(-.42f,-.05f,.9f),-.12f,default,new(.02f,0,.34f),.4f);
        return new(new[]
        {
            new Key(0,V.Zero,.125f,.2f,0,new(-.43f,.10f,.41f),new(-.66f,.34f,.42f),V.Down,new(.42f,.1f,.42f),new(.50f,.46f,.66f)),
            new Key(.28f,new(0,-.08f,.05f),.1f,.4f,0,new(-.20f,.02f,.46f),new(-.7f,-.1f,.6f),V.Down,new(.20f,.02f,.46f),new(.7f,-.1f,.6f),.06f),
            new Key(.64f,new(0,.02f,-.12f),0,-.2f,0,new(-.62f,.74f,.06f),new(-.62f,.76f,-.12f),new(0,.2f,1),new(.62f,.74f,.06f),new(.62f,.76f,-.12f),-.02f,default,new(.02f,.10f,.10f)),
            new Key(.87f,new(0,.03f,-.16f),0,-.28f,0,new(-.66f,.78f,-.04f),new(-.52f,.74f,-.42f),new(0,.4f,.9f),new(.66f,.78f,-.04f),new(.52f,.74f,-.42f),-.06f,default,new(.03f,.13f,.2f)),
            hit,
        },new[]
        {
            hit with {T=0},
            new Key(.17f,new(0,-.17f,.30f),.10f,.54f,0,new(.40f,.06f,.56f),new(.88f,-.30f,.34f),new(.3f,-.9f,0),new(-.40f,.12f,.54f),new(-.88f,-.30f,.34f),-.2f,default,new(.02f,0,.34f),.46f),
            new Key(.38f,new(0,-.16f,.28f),.10f,.50f,0,new(.42f,.04f,.50f),new(.92f,-.32f,.2f),new(.3f,-.9f,0),new(-.42f,.10f,.48f),new(-.92f,-.32f,.2f),-.16f,default,new(.02f,0,.34f),.4f),
            new Key(.68f,new(0,-.06f,.08f),.1f,.26f,0,new(-.16f,.2f,.56f),new(-.1f,.2f,.95f),V.Down,new(.18f,.2f,.54f),new(.2f,.2f,.95f),0,default,new(.01f,.05f,.14f),.1f),
            new Key(1,V.Zero,.125f,.2f,0,new(-.43f,.10f,.41f),new(-.66f,.34f,.42f),V.Down,new(.42f,.1f,.42f),new(.50f,.46f,.66f)),
        });
    }
    static Act MakeInvoke()
    {
        var hit=new Key(1,new(.02f,-.08f,.17f),.30f,.30f,.02f,new(-.22f,.40f,.72f),new(.06f,.72f,.69f),In,new(.34f,.52f,.78f),V.Up,-.08f,default,new(.02f,0,.24f),.28f);
        return new(new[]
        {
            new Key(0,V.Zero,.125f,.08f,0,new(-.43f,.10f,.41f),new(-.1f,1,.09f),In,new(.43f,.37f,.56f),V.Up),
            new Key(.26f,new(.01f,-.06f,.03f),.2f,.2f,0,new(-.36f,.10f,.5f),new(-.08f,.98f,.16f),In,new(.2f,.2f,.52f),V.Up,.14f),
            new Key(.62f,new(-.03f,.03f,-.1f),-.42f,-.18f,-.05f,new(-.44f,.74f,.14f),new(-.22f,.95f,-.2f),In,new(.30f,.66f,.36f),V.Up,-.12f,default,new(.02f,.06f,.06f)),
            new Key(.87f,new(-.035f,.045f,-.13f),-.54f,-.24f,-.06f,new(-.43f,.84f,.06f),new(-.24f,.90f,-.36f),In,new(.26f,.76f,.32f),V.Up,-.2f,default,new(.02f,.08f,.12f)),
            hit,
        },new[]
        {
            hit with {T=0}, hit with {T=.16f,Hip=new(.02f,-.10f,.19f),Lean=.36f,Hand=new(-.2f,.36f,.76f),Off=new(.35f,.5f,.82f)}, hit with {T=.44f,Hip=new(.01f,-.08f,.15f),Lean=.28f},
            new Key(1,V.Zero,.125f,.08f,0,new(-.43f,.10f,.41f),new(-.1f,1,.09f),In,new(.43f,.37f,.56f),V.Up),
        });
    }
    static Act MakeSweep()
    {
        var hit=new Key(1,new(.03f,-.12f,.18f),.30f,.36f,.04f,new(-.10f,.16f,.74f),new(-.24f,-.04f,.97f),new(1,0,.24f),V.Zero,V.Up,-.08f,default,new(.05f,0,.26f),.34f);
        return new(new[]
        {
            new Key(0,V.Zero,.125f,.17f,0,new(-.23f,.25f,.46f),new(-.92f,.28f,.24f),In,V.Zero,V.Up),
            new Key(.26f,new(.04f,-.07f,.04f),.46f,.30f,.03f,new(-.06f,.14f,.50f),new(-.72f,-.1f,.68f),In,V.Zero,V.Up,.05f),
            new Key(.64f,new(-.08f,-.04f,-.12f),-.86f,.02f,-.10f,new(-.44f,.34f,.02f),new(-.66f,.20f,-.72f),new(-.7f,0,.7f),V.Zero,V.Up,0,default,new(.05f,.08f,.06f)),
            new Key(.87f,new(-.09f,-.05f,-.15f),-1.08f,.0f,-.13f,new(-.44f,.36f,-.08f),new(-.46f,.18f,-.87f),new(-.9f,0,.45f),V.Zero,V.Up,0,default,new(.06f,.10f,.16f)),
            hit,
        },new[]
        {
            hit with {T=0},
            new Key(.18f,new(.08f,-.14f,.20f),1.02f,.36f,.12f,new(.32f,.18f,.52f),new(.84f,.06f,.54f),new(.5f,0,-.86f),V.Zero,V.Up,-.06f,default,new(.05f,0,.26f),.44f),
            new Key(.38f,new(.08f,-.12f,.18f),1.18f,.32f,.12f,new(.36f,.24f,.42f),new(.94f,.16f,.26f),new(.2f,0,-.97f),V.Zero,V.Up,-.03f,default,new(.05f,0,.26f),.4f),
            new Key(.70f,new(0,-.04f,.05f),.36f,.2f,.02f,new(-.02f,.40f,.52f),new(-.1f,.94f,.32f),new(-.3f,0,.95f),V.Zero,V.Up,0,default,new(.02f,.05f,.1f),.1f),
            new Key(1,V.Zero,.125f,.17f,0,new(-.23f,.25f,.46f),new(-.92f,.28f,.24f),In,V.Zero,V.Up),
        });
    }
    static Act MakeChop()
    {
        // The trial cleave, retimed: its long hold and wrench are squeezed into the fight's own pace.
        Key K(Beat b,float t)=>new(t,b.Hip-new V(0,.915f,0),b.Twist,b.Lean,b.Tilt,b.Hand,b.Axis,b.Edge,V.Zero,V.Up,b.Nod,b.FootR-RestR,b.FootL-RestL,b.Heel);
        return new(windUp.Skip(1).Select(b=>K(b,Ease(0,1,1)*(b.T-.05f)/(CleaveHit-.05f))).ToArray(),
            recover.Where(b=>b.T<=1.95f).Select(b=>K(b,(b.T-CleaveHit)/(1.95f-CleaveHit))).ToArray());
    }

    Act act; float actTime,actWeight; bool actDown,wasCharging; int blows;
    /// <summary>Chooses the act for this frame and how strongly it overrides the stance.</summary>
    void Direct(float t,float windup,float swing)
    {
        act=null; actWeight=0;
        if(clip=="")
        {
            bool charging=windup>0;
            if(charging && !wasCharging) blows++;
            wasCharging=charging;
            if(!charging && swing<=0) return;
            bool odd=blows%2==1;
            act=kind switch{0=>odd?Stab:Slash,1=>odd?Chop:Sweep,2=>odd?Lunge2:Sweep,3=>odd?Slash:Stab,4=>odd?Cross:Slash,5=>odd?Slash:Stab,6=>odd?Sweep:Chop,_=>Invoke};
            actDown=!charging; actTime=charging?1-windup:1-swing;
            actWeight=charging?Ease(0,.16f,actTime):Ease(0,.3f,swing);
            return;
        }
        act=clip switch{"heavy"=>kind switch{1 or 6=>Chop,2=>Sweep,4=>Cross,7=>Invoke,_=>Slash},"thrust" or "riposte"=>kind==2?Lunge2:kind==4?Cross:kind==7?Invoke:kind is 1 or 6?Sweep:Stab,"cast"=>kind==7?Invoke:null,_=>null};
        if(act==null) return;
        float hit=strike>0?strike:clip=="heavy"?.5f:clip=="cast"?.46f:.4f;
        actDown=t>hit; actTime=actDown?(t-hit)/(1-hit):t/hit;
        actWeight=actDown?1-Ease(.7f,1,actTime):Ease(0,.18f,actTime);
    }
    Key[] Track=>actDown?act.Down:act.Up;
    float At(Func<Key,float> g)=>Sculpt.Curve(actTime,Track.Select(k=>(k.T,g(k))).ToArray());
    V At(Func<Key,V> g)=>new(At(k=>g(k).X),At(k=>g(k).Y),At(k=>g(k).Z));

    // ---- bearing ----------------------------------------------------------
    // How each class walks: length of step (the pace slows to match, so feet do not skate), height of the
    // foot, bounce, side-to-side roll, turn of the shoulders, swing of the arms, forward lean, sink of the hips.
    readonly record struct Walk(float Step,float Lift,float Bounce,float Roll,float Twist,float Arms,float Lean,float Sink);
    static readonly Walk[] Walks={
        new(1.12f,.80f,.45f,.55f,.95f,.70f,.21f,.050f),   // the assassin prowls, low and level
        new(.94f,1.10f,1.55f,1.70f,.90f,.45f,.10f,.010f), // plate and hammer: every step lands
        new(1.10f,1.15f,.90f,.60f,.75f,.55f,.08f,.000f),  // the spearman marches upright
        new(.84f,1.35f,1.35f,1.10f,1.25f,1.10f,.20f,.030f), // the goblin scurries
        new(1.06f,1.00f,.95f,1.15f,1.45f,1.20f,.13f,.015f), // twin blades swagger
        new(.96f,1.00f,1.10f,1.00f,.60f,.35f,.12f,.012f), // the knight keeps his shield still
        new(1.04f,1.10f,1.45f,1.85f,1.30f,.75f,.19f,.020f), // the berserker lumbers
        new(.86f,.70f,.55f,.45f,.50f,.45f,.06f,.000f)};   // the mage glides
    // Springs for a struck body. X: knocked back, Y: driven down and forward, Z: spun aside. The head follows late.
    // How far a class throws its body into a blow.
    static readonly float[] Drive={1.22f,1.14f,1.42f,1.26f,1.16f,1.24f,1.18f,1.22f};
    static readonly float[] Frame={1.22f,.74f,1f,1.28f,1f,.84f,.70f,1.12f};
    V jolt,joltV,whip,whipV; float lastHit; bool wasDown,struck; int knocks;
    void Rattle(float dt,float hit,bool stagger,bool down)
    {
        if(stagger || hit>lastHit+.3f)
        {
            float f=Frame[kind]*(stagger?1:.45f),s=knocks++%2==0?1:-1; joltV+=new V(14f,0,9f*s)*f;
        }
        if(down && !wasDown) joltV+=new V(0,7.5f,0);   // his own blow landing
        struck=false; lastHit=hit; wasDown=down; if(dt<=0) return;
        float h=Min(dt,.05f)/4; for(int i=0;i<4;i++)
        {
            joltV+=(-jolt*200-joltV*13.5f)*h; jolt+=joltV*h;
            whipV+=((jolt*1.25f-whip)*165-whipV*10.5f)*h; whip+=whipV*h;
        }
        jolt=jolt.Clamp(-V.One,V.One); whip=whip.Clamp(-V.One,V.One);
    }

    // ---- cloth ------------------------------------------------------------
    float drapeAngle,drapeSpeed,drapeTurn,drapeTurnSpeed,hemAngle,hemSpeed,lastHeading; V lastPelvis; bool hung;
    /// <summary>Cape and tabard hang on damped springs: they trail a charge and swing on after a turn.</summary>
    void Hang(float dt,V pelvis,float flap,float hem,float turn)
    {
        if(!hung || dt<=0 || dt>.25f){ if(!hung){ drapeAngle=flap; hemAngle=hem; drapeTurn=turn; lastPelvis=pelvis; hung=true; } if(dt<=0) return; }
        dt=Min(dt,.05f); V v=(pelvis-lastPelvis)/dt; lastPelvis=pelvis;
        float push=Math.Clamp(v.Z,-4,4),fall=Math.Clamp(v.Y,-5,5);
        for(int i=0;i<4;i++)
        {
            float h=dt/4;
            drapeSpeed+=((flap+.12f*push-.10f*fall-drapeAngle)*120-drapeSpeed*10)*h; drapeAngle=Math.Clamp(drapeAngle+drapeSpeed*h,-.06f,1.35f);
            hemSpeed+=((hem-.15f*push+.10f*fall-hemAngle)*160-hemSpeed*12)*h; hemAngle=Math.Clamp(hemAngle+hemSpeed*h,-1.25f,.2f);
            drapeTurnSpeed+=((turn-drapeTurn)*90-drapeTurnSpeed*9)*h; drapeTurn+=drapeTurnSpeed*h;
        }
        drapeTurn=Math.Clamp(drapeTurn,turn-.5f,turn+.5f);
    }
}

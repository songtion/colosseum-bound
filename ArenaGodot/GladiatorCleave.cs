using Godot;
using System;
using System.Linq;
using static System.MathF;
using V=Godot.Vector3;

// Trial attack for the sculpted berserker: a keyed overhead cleave in place of
// the blended "heavy" pose. Same bones and IK; time is in seconds. The two
// halves meet at CleaveHit, where the motion stops dead instead of easing.
public partial class Gladiator
{
    public const float CleaveHit=.84f, CleaveEnd=2.1f;
    sealed record Beat(float T,V Hip,float Twist,float Lean,float Tilt,V Hand,V Axis,V Edge,float Slide,float Nod,float Look,V FootR,V FootL,float Heel=0,float Toe=0);
    static readonly V RestR=new(-.293f,.11f,-.182f),RestL=new(.293f,.11f,.182f),Lunge=new(.33f,.11f,.62f);
    static readonly Beat Rest=new(0,new(0,.915f,0),.125f,.172f,0,new(-.228f,.25f,.456f),new(-.921f,.282f,.238f),new(.24f,0,.97f),.32f,0,0,RestR,RestL);
    static readonly Beat[] windUp=
    {
        Rest, Rest with {T=.05f},
        // Dip toward the target first, so the draw back has something to leave.
        new(.17f,new(.03f,.845f,.05f),.36f,.34f,.03f,new(-.12f,.10f,.50f),new(-.93f,-.12f,.34f),new(.3f,.25f,.92f),.33f,.06f,-.1f,RestR,RestL),
        new(.34f,new(-.05f,.86f,-.08f),-.35f,.06f,-.07f,new(-.42f,.50f,.24f),new(-.70f,.66f,-.27f),new(.2f,.5f,.84f),.36f,-.02f,.22f,RestR,new(.30f,.13f,.17f)),
        new(.52f,new(-.09f,.925f,-.16f),-.80f,-.20f,-.12f,new(-.27f,.93f,-.03f),new(-.22f,.42f,-.88f),new(.05f,.90f,.42f),.38f,-.07f,.5f,RestR,new(.31f,.27f,.22f),0,-.25f),
        // Moving hold: he keeps stretching at the top.
        new(.67f,new(-.095f,.945f,-.175f),-.92f,-.27f,-.13f,new(-.25f,.97f,-.10f),new(-.16f,.20f,-.97f),new(.03f,.97f,.2f),.38f,-.08f,.6f,RestR,new(.32f,.34f,.34f),0,-.32f),
        // The foot and hips go first, the axe is dragged after them.
        new(.75f,new(-.02f,.86f,.08f),-.25f,.05f,-.04f,new(-.14f,.98f,.18f),new(-.06f,.72f,-.69f),new(.02f,.69f,.72f),.34f,.05f,.2f,new(-.293f,.12f,-.182f),Lunge+V.Up*.05f,.1f,-.1f),
        new(.795f,new(.02f,.77f,.23f),.18f,.42f,.03f,new(-.02f,.62f,.58f),new(.03f,.74f,.67f),new(.02f,-.67f,.74f),.29f,.0f,-.05f,new(-.293f,.14f,-.182f),Lunge,.25f),
        new(CleaveHit,new(.035f,.675f,.30f),.50f,.80f,.06f,new(.07f,-.075f,.64f),new(.06f,-.34f,.94f),new(0,-.94f,-.34f),.26f,-.34f,-.25f,new(-.285f,.17f,-.17f),Lunge,.42f),
    };
    static readonly Beat Struck=windUp[^1];
    static readonly Beat[] recover=
    {
        Struck,
        // Weight arrives after the blade.
        Struck with {T=.90f,Hip=new(.035f,.635f,.325f),Lean=.92f,Twist=.56f,Hand=new(.07f,-.035f,.615f),Nod=-.30f},
        Struck with {T=1.08f,Hip=new(.03f,.655f,.31f),Lean=.86f,Twist=.52f,Hand=new(.07f,-.055f,.63f),Nod=-.42f},
        // Wrench: the hips pull, the head stays buried, then it pops free.
        Struck with {T=1.27f,Hip=new(-.03f,.70f,.17f),Lean=.60f,Twist=.30f,Tilt=-.03f,Hand=new(.09f,-.09f,.75f),Nod=-.25f,Slide=.30f,Heel=.15f,FootR=new(-.29f,.125f,-.18f)},
        new(1.40f,new(-.05f,.83f,.05f),-.08f,.16f,-.07f,new(-.06f,.36f,.58f),new(-.18f,.62f,.76f),new(.05f,-.77f,.63f),.32f,-.03f,.1f,RestR,Lunge),
        new(1.56f,new(-.04f,.90f,.0f),-.12f,.10f,-.05f,new(-.25f,.44f,.44f),new(-.72f,.66f,.20f),new(.2f,-.08f,.97f),.33f,.02f,.1f,RestR,new(.31f,.24f,.40f),0,-.12f),
        new(1.75f,new(.012f,.885f,.02f),.18f,.21f,.015f,new(-.23f,.22f,.47f),new(-.95f,.19f,.25f),new(.25f,0,.97f),.32f,.02f,0,RestR,RestL),
        Rest with {T=1.95f}, Rest with {T=CleaveEnd},
    };
    float capeAngle,capeSpeed,apronAngle,apronSpeed; V lastHip;

    /// <summary>Pose the cleave at `time`; `dt` drives the cloth. `shake` jars the struck pose.</summary>
    public void Cleave(float time,float dt,float heading,float shake=0)
    {
        float t=Math.Clamp(time,0,CleaveEnd); var set=t<=CleaveHit?windUp:recover;
        float F(Func<Beat,float> g)=>Sculpt.Curve(t,set.Select(b=>(b.T,g(b))).ToArray());
        V W(Func<Beat,V> g)=>new(F(b=>g(b).X),F(b=>g(b).Y),F(b=>g(b).Z));
        // Breathing runs only while he stands idle.
        float idle=1-Ease(0,.12f,t)+Ease(1.8f,CleaveEnd,t),breath=Sin(time*3+kind*2.7f)*idle;
        V hip=W(b=>b.Hip)+new V(0,.012f*breath,0);
        float twist=F(b=>b.Twist),lean=F(b=>b.Lean)+shake*.03f,tilt=F(b=>b.Tilt)+shake*.02f;
        Basis core=Roll(tilt)*Pitch(lean)*Yaw(twist),waist=Yaw(twist*.45f)*Pitch(lean*.18f);
        Set(Chest,hip,core); Set(Hips,hip,waist);
        V crown=hip+core*new V(0,.786f,.048f);
        // The eyes never leave the target while the shoulders turn.
        Set(Head,crown,Yaw(twist*.23f+F(b=>b.Look)*.35f)*Pitch(.02f+lean*.55f+F(b=>b.Nod))*Roll(tilt*.45f));

        V right=hip+W(b=>b.Hand)+new V(0,.022f*breath+.006f*shake,0),axis=W(b=>b.Axis).Normalized(),edge=W(b=>b.Edge);
        Basis grip=Grip(axis,edge); if(shake!=0) grip=grip*Pitch(shake*.02f);
        V left=right-grip.Y*F(b=>b.Slide);
        Set(Fist,right,grip); Set(Fist+SideStride,left,grip);
        for(int side=-1;side<=1;side+=2)
        {
            int i=side<0?0:SideStride;
            V foot=side<0?W(b=>b.FootR):W(b=>b.FootL);
            Set(Boot+i,foot,Yaw(side*.248f)*Pitch(side<0?F(b=>b.Heel):F(b=>b.Toe)));
            Limb(Thigh+i,hip+waist*new V(side*.137f*bulk,-.022f,0),foot,new V(.35f*side,0,1),.437f);
            // Shoulders ride up with raised arms.
            float reach=Math.Clamp((side<0?right:left).Y-hip.Y-.45f,0,.5f);
            V shoulder=hip+core*new V(side*(.296f-.05f*reach)*bulk,.477f+.12f*reach,.012f);
            Limb(Arm+i,shoulder,side<0?right:left,new V(side*.62f,-.6f,-.35f),.381f);
        }
        // Pelt and loincloth lag behind on springs.
        if(dt>0)
        {
            float push=Math.Clamp((hip.Z-lastHip.Z)/dt,-4,4),fall=Math.Clamp((hip.Y-lastHip.Y)/dt,-4,4);
            for(int k=0;k<4;k++)
            {
                float h=dt/4,goal=.05f+lean*.45f+.12f*push-.12f*fall;
                capeSpeed+=((goal-capeAngle)*130-capeSpeed*11)*h; capeAngle+=capeSpeed*h;
                goal=-.163f-.16f*push+.10f*fall-.12f*Max(0,lean-.2f);
                apronSpeed+=((goal-apronAngle)*170-apronSpeed*12)*h; apronAngle+=apronSpeed*h;
            }
        }
        else { capeAngle=.05f+lean*.45f; apronAngle=-.163f; capeSpeed=apronSpeed=0; }
        lastHip=hip;
        Set(Cape,hip+core*new V(0,.581f,-.174f),Yaw(twist)*Pitch(Math.Clamp(capeAngle,-.1f,1.05f)));
        Set(Apron,hip+new V(0,.024f,0),waist*Pitch(Math.Clamp(apronAngle,-1.2f,.15f)));
        rig.Transform=Transform3D.Identity; Rotation=new V(0,heading,0);
        (painted ?? finish).SetShaderParameter("reaction",V.Zero);
    }
    /// <summary>World point on the axe: `along` the haft, `outward` toward the leading edge.</summary>
    public V AxePoint(float along,float outward)=>GlobalTransform*(rig.Transform*(bones[Fist].Transform*new V(0,along,outward)));
}

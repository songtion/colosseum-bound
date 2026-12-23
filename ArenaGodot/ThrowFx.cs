using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using W=Godot.Vector3;
using NV=System.Numerics.Vector2;

// How each thrown good behaves once it touches something: blades bite into the
// stone and quiver, bottles roll and smash, shields ring like a dropped coin,
// dolls and posters leap on their victim and stay there. Nothing here decides
// who gets what or when (Throwing.cs does); it never rolls battle dice.
public partial class Game
{
    enum Way { Flop, Stick, Plant, Coin, Barrel, Ball, Die, Flat, Heavy }
    static Way WayOf(int item)=>item switch
    {
        1 or 3 or 4 or 5 or 20=>Way.Stick, 17=>Way.Plant, 2 or 18=>Way.Coin, 0 or 6 or 7=>Way.Barrel,
        8 or 13=>Way.Ball, 21=>Way.Die, 19 or 22 or 24 or 25=>Way.Flat, 10 or 23=>Way.Heavy, _=>Way.Flop
    };
    static bool IsBlade(int item)=>item is 1 or 3 or 4 or 5;
    static readonly Color FlameFx=new("ff8a2a"), VenomFx=new("8be04a"), RimeFx=new("a8e6ff"), BoltFx=new("ffe95a"),
        RedGlass=new("e0402e"), BlueGlass=new("62cfe8"), AleFx=new("d98a2c"), FoamFx=new("f3e8cf"), ClayFx=new("8a4a2c"),
        JarFx=new("6f8f4a"), CorkFx=new("a87c4c"), BronzeFx=new("b07a38"), IronFx=new("9aa3ad"), SackFx=new("a98656"),
        PaperFx=new("d6c39d"), BoneFx=new("e4d8bd"), HideFx=new("6a4630");
    static Color EdgeOf(int item)=>item switch{1=>FlameFx,3=>VenomFx,4=>RimeFx,5=>BoltFx,_=>IronFx};

    // ---------------------------------------------------------------- posing

    // Pitch when it first meets the stone. Blades arrive point down, the rest upright.
    static float EndPitch(int item)=>item switch{1 or 3 or 4 or 5=>.16f-PI,20=>.4f-PI,17=>.1f,19 or 25=>-PI*.5f,_=>0};
    static float Flips(int item)=>item switch{17=>1,19 or 25=>0,15 or 16 or 23 or 10=>1,_=>2};
    static float Grow(int item)=>IsBlade(item)?1.55f:item switch{20=>1.75f,17=>1.6f,2 or 19=>1.25f,18 or 22 or 24 or 21=>1.2f,_=>1.12f};

    // Shields bounce twice on the spot, then ring round their rim.
    const float ClangUp=.36f, ClangDown=.22f;

    void PoseShot(Shot s)
    {
        float t=s.Time, g=t-s.Duration, fly=ClampFx(t/s.Duration);
        W at=s.Place(t), d=new W(s.Dir.X,0,s.Dir.Y), side=d.Cross(Sky);
        var face=new Basis(side,Sky,-d);
        float turns=s.Duration<.3f?0:Flips(s.Item), end=EndPitch(s.Item);
        float size=Mathf.Lerp(s.Scale,Grow(s.Item),Mathf.SmoothStep(0,.34f,fly));
        Basis b;
        if(g<0 || s.Wide)
        {
            // Off the stone it just keeps tumbling into the pit.
            float k=s.Wide?t/s.Duration:fly;
            b=new Basis(side,k*(end-Tau*turns))*face;
            if(s.Item is 19 or 25)b=new Basis(Sky,k*(s.Item==25?-14:3))*b*new Basis(W.Right,.35f*Sin(k*13));
            else if(s.Item==15)b=b*new Basis(Sky,k*9);
        }
        else
        {
            var last=new Basis(side,end)*face;
            float high=.31f;
            var rest=Lying(s,g,d,side,face,ref at,ref high,size);
            float k=ClampFx(g/(WayOf(s.Item) is Way.Stick or Way.Plant?.025f:.13f));
            b=new Basis(last.GetRotationQuaternion().Slerp(rest.Orthonormalized().GetRotationQuaternion(),k));
            at.Y+=(high-.31f)*ClampFx(g/.05f);
            if(s.OverEdge>0)b=new Basis(side,-7*s.OverEdge)*b;
        }
        // Soft goods squash against the stone and spring back.
        W shape=W.One;
        if(g>0 && WayOf(s.Item)==Way.Flop && !s.Wide){ float q=.34f*Exp(-9*g)*Cos(26*g); shape=new W(1+q*.5f,1+q*.5f,1-q); }
        s.Model.Transform=new Transform3D(b*Basis.FromScale(shape*size),at);
    }

    // The pose on the stone, g seconds after first contact.
    Basis Lying(Shot s,float g,W d,W side,Basis face,ref W at,ref float high,float size)
    {
        float far=NV.Distance(s.Ground(s.Time),s.Pos), rest=s.Rest-s.Duration, u=rest<=0?1:ClampFx(g/rest);
        var flat=new Basis(side,-PI*.5f)*face;
        switch(WayOf(s.Item))
        {
            case Way.Stick:
            {
                bool hook=s.Item==20;
                float lean=(hook?.4f:.16f)+.27f*Exp(-5.5f*g)*Sin(50*g), reach=((hook?.24f:.34f)-(hook?.05f:.07f))*size;
                // Leaning a little aside as well shows the blade to the stands.
                float aside=(s.Pos.X+s.Dir.X*9%1<0?-.34f:.34f)*ClampFx(g/.05f);
                var cant=new Basis(d,aside);
                W grip=cant*(Sky*Cos(lean)-d*Sin(lean));
                at+=new W(grip.X,0,grip.Z)*reach; high=grip.Y*reach;
                return cant*new Basis(side,lean-PI)*face;
            }
            case Way.Plant:
                high=.25f*size;
                return new Basis(side,.1f+.2f*Exp(-4*g)*Sin(23*g))*new Basis(-d,.13f*Exp(-3*g)*Sin(17*g))*face;
            case Way.Coin:
            {
                bool shield=s.Item==2;
                float up=shield?ClangUp+ClangDown:Max(.3f,rest*.6f), k=ClampFx(g/up);
                float half=(shield?.34f:.14f)*size, thin=(shield?.07f:.14f)*size;
                if(k<1)
                {
                    float spin=(shield?-PI*.5f-Tau:-Tau)*(1-(1-k)*(1-k));
                    if(shield)
                    {
                        float a=g<ClangUp?g/ClangUp:(g-ClangUp)/ClangDown;
                        at.Y+=(g<ClangUp?.62f:.2f)*4*a*(1-a);
                        half=Mathf.Lerp(thin,half,Abs(Cos(spin)));
                    }
                    high=half;
                    return new Basis(side,spin)*face;
                }
                // Settling like a spun coin: lower and lower, faster and faster.
                float q=g-up, tilt=.52f*Pow(Max(0,1-q/1.15f),1.4f)*ClampFx(q/.05f), turn=q*(13+19*q);
                high=thin+(shield?.3f:.2f)*size*Sin(tilt);
                return new Basis(RadialFx(turn),tilt)*(shield?flat:face)*new Basis(shield?W.Back:Sky,.35f*Min(q,1.15f));
            }
            case Way.Barrel:
            {
                float r=(s.Item==7?.19f:.23f)*size, after=Max(0,g-rest);
                high=r;
                float roll=-far/r+.42f*Exp(-3.2f*after)*Sin(9*after)*ClampFx(after*20);
                return new Basis(side,roll)*new Basis(Sky,.3f*(1-u))*new Basis(Sky,side,Sky.Cross(side));
            }
            case Way.Ball:
                high=.22f*size;
                return new Basis(side,-far/high)*face;
            case Way.Die:
            {
                // Rolls whole quarter turns, so it always stops on a face.
                float edge=.3f*size, quarter=Max(4,Round(NV.Distance(s.RollEnd,s.Pos)/edge)+2), roll=-quarter*PI*.5f*(1-(1-u)*(1-u));
                high=edge*.5f*(Abs(Cos(roll))+Abs(Sin(roll)));
                return new Basis(Sky,1.9f*u)*new Basis(side,roll)*face;
            }
            case Way.Flat:
            {
                float still=1-(1-u)*(1-u);
                high=(s.Item switch{22=>.05f,24=>.14f,_=>.025f})*size;
                if(s.Item==19)
                {
                    // Paper rocks from side to side on its own air.
                    high+=.3f*(1-still);
                    at+=side*(.22f*Sin(g*10)*(1-u));
                    return new Basis(-d,.6f*Sin(g*10+1.2f)*(1-u))*flat;
                }
                return new Basis(Sky,(s.Item switch{22=>5,24=>3.6f,_=>9})*still)*flat;
            }
            case Way.Heavy:
            {
                float jar=.24f*Exp(-8*g)*Cos(31*g)*ClampFx(g*30);
                high=(s.Item==23?.26f:.035f)*size+Abs(jar)*.22f;
                return new Basis(side,jar)*new Basis(-d,-.6f*jar)*face;
            }
            default:
                high=(s.Item switch{9=>.08f,14=>.12f,26=>.12f,_=>.16f})*size;
                return new Basis(Sky,.5f*u)*flat;
        }
    }

    // How often it has touched the stone so far.
    static readonly float[] ShieldRings={0,ClangUp,ClangUp+ClangDown,.86f,1.06f,1.22f,1.35f,1.46f,1.55f};
    int TapsOf(Shot s)
    {
        float g=s.Time-s.Duration;
        if(g<0 || s.Wide)return 0;
        if(s.Item==2){int n=0;while(n<ShieldRings.Length && g>=ShieldRings[n])n++;return n;}
        return s.HopIndex(s.Time);
    }

    void PlaceShot(Shot s)
    {
        PoseShot(s);
        int taps=TapsOf(s);
        if(taps<=s.LastHop)return;
        // Only the newest touch counts when a slow frame skips some.
        s.LastHop=taps;
        if(!s.Off)Tap(s,taps);
    }

    // ---------------------------------------------------------- loose pieces

    enum Bit { Glass, Clay, Cloth, Chip, Wood, Metal, Petal, Drop, Sand }
    struct Loose
    {
        public W At,V,Axis; public float Turn,Spin,Size,Age,Life,Seed; public Color Hue; public Bit Kind; public bool Down;
    }
    struct Stain { public W At; public float Size,Age,Life; public Color Hue; }
    struct Puff { public W At; public Fighter Who; public int Kind; public float Age,Life,Size; public Color Hue; }
    const int Spark=0, Halo=1, Cloud=2, Glint=3, Fire=4, Rime=5, Bolt=6, Swirl=7, Dust=8, Fumes=9, Crack=10;
    readonly List<Loose> loose=new();
    readonly List<Stain> stains=new();
    readonly List<Puff> puffs=new();
    readonly Random bitDice=new(11);
    float Chance(float a,float b)=>a+(b-a)*bitDice.NextSingle();

    void Spray(Bit kind,W at,int n,float reach,float up,float size,Color hue,Color? second=null,W push=default)
    {
        for(int i=0;i<n && loose.Count<620;i++)
        {
            float a=Chance(0,Tau), k=Sqrt(Chance(.05f,1));
            var c=second is {} other && i%3==1?other:hue;
            float shade=Chance(.78f,1.15f);
            loose.Add(new Loose
            {
                At=at+RadialFx(a)*(.12f*k), V=RadialFx(a)*(reach*k)+Sky*(up*Chance(.45f,1.1f))+push*Chance(.5f,1.1f),
                Axis=new W(Chance(-1,1),Chance(-1,1),Chance(-1,1)+.01f).Normalized(), Turn=Chance(0,Tau), Spin=Chance(6,19)*(kind is Bit.Petal or Bit.Cloth?.4f:1),
                Size=size*Chance(.6f,1.35f), Life=kind is Bit.Drop or Bit.Sand?3:Chance(1.9f,3.1f), Seed=Chance(0,9), Kind=kind,
                Hue=new Color(Min(1,c.R*shade),Min(1,c.G*shade),Min(1,c.B*shade))
            });
        }
    }
    void AddPuff(int kind,W at,float size,Color hue,float life,Fighter who=null)=>puffs.Add(new Puff{Kind=kind,At=at,Size=size,Hue=hue,Life=life,Who=who});
    void AddStain(W at,float size,Color hue,float life=4.5f)
    {
        if(stains.Count>=90)stains.RemoveAt(0);
        stains.Add(new Stain{At=new W(at.X,.034f+.0002f*(stains.Count%9),at.Z),Size=size,Hue=hue,Life=life});
    }
    bool OverStone(W p)=>(new NV(p.X,p.Z)/Battle.ArenaBounds).LengthSquared()<=match.FloorScale*match.FloorScale;

    void ClearThrowFx()
    {
        loose.Clear();stains.Clear();puffs.Clear();
        foreach(var h in handed)h.Model.QueueFree();
        handed.Clear();
    }

    void TickThrowFx(float dt)
    {
        TickHanded(dt);
        foreach(var s in shots)if(s.Model!=null && !s.Fell)DrawShotAura(s);
        for(int i=stains.Count-1;i>=0;i--)
        {
            var p=stains[i];
            if((p.Age+=dt)>=p.Life){stains.RemoveAt(i);continue;}
            stains[i]=p;
            float a=ClampFx((p.Life-p.Age)/1.4f);
            FxDisc(p.At,p.Size*(.45f+.55f*ClampFx(p.Age/.12f)),p.Hue,.85f*a,.5f*a,p.Size>.3f?18:9);
        }
        for(int i=loose.Count-1;i>=0;i--)
        {
            var p=loose[i];
            p.Age+=dt;
            if(p.Age>=p.Life || p.At.Y<-7){loose.RemoveAt(i);continue;}
            if(!p.Down)
            {
                bool light=p.Kind is Bit.Petal or Bit.Cloth;
                p.V.Y-=(p.Kind==Bit.Petal?4.5f:p.Kind==Bit.Cloth?10:19)*dt;
                if(light)
                {
                    // Cloth and petals catch the air and drift down swaying.
                    float drag=Exp(-(p.Kind==Bit.Petal?3.1f:1.9f)*dt);
                    p.V*=drag;
                    p.V+=RadialFx(p.Age*5+p.Seed)*(2.2f*dt);
                }
                p.At+=p.V*dt; p.Turn+=p.Spin*dt;
                float floor=p.Kind is Bit.Chip or Bit.Clay?p.Size*.4f:.03f;
                if(p.At.Y<floor && p.V.Y<0 && p.At.Y>-.5f && OverStone(p.At))
                {
                    p.At.Y=floor;
                    if(p.Kind is Bit.Drop or Bit.Sand)
                    {
                        if(p.Kind==Bit.Drop || bitDice.Next(3)==0)AddStain(p.At,p.Size*(p.Kind==Bit.Drop?2.3f:3),p.Hue.Darkened(p.Kind==Bit.Drop?.18f:.1f),p.Kind==Bit.Drop?4.5f:3);
                        loose.RemoveAt(i);continue;
                    }
                    float give=p.Kind switch{Bit.Metal=>.52f,Bit.Glass=>.38f,Bit.Chip=>.36f,Bit.Wood=>.33f,Bit.Clay=>.27f,_=>0};
                    p.V=new W(p.V.X*.58f,-p.V.Y*give,p.V.Z*.58f); p.Spin*=.62f;
                    if(p.V.Y<.75f){p.Down=true;p.V=W.Zero;}
                }
            }
            loose[i]=p;
            DrawBit(p);
        }
        for(int i=puffs.Count-1;i>=0;i--)
        {
            var p=puffs[i];
            if((p.Age+=dt)>=p.Life){puffs.RemoveAt(i);continue;}
            puffs[i]=p;
            DrawPuff(p);
        }
    }

    void DrawBit(in Loose p)
    {
        float r=p.Size*ClampFx((p.Life-p.Age)/.45f);
        if(r<.004f)return;
        // Pieces at rest lie flat on the stone.
        var turn=p.Down && p.Kind is not (Bit.Chip or Bit.Metal)?new Basis(Sky,p.Turn):new Basis(p.Axis,p.Turn);
        W x=turn.X*r, y=turn.Z*r, z=turn.Y*r, c=p.At;
        switch(p.Kind)
        {
            case Bit.Glass:
            {
                // A curved splinter with a bright broken edge.
                W a=c-x*1.1f-y*.5f, b=c+x*.9f-y*.75f, tip=c+y*(1.3f+.5f*Sin(p.Seed*3)), thick=z*.22f;
                SolidTri(a+thick,b+thick,tip+thick,p.Hue,c);SolidTri(a-thick,b-thick,tip-thick,p.Hue,c);
                var bright=p.Hue.Lerp(Colors.White,.4f);
                SolidQuad(a+thick,b+thick,b-thick,a-thick,bright,c);SolidQuad(b+thick,tip+thick,tip-thick,b-thick,bright,c);SolidQuad(tip+thick,a+thick,a-thick,tip-thick,bright,c);
                break;
            }
            case Bit.Clay:
            {
                // A bent potsherd, pale where it broke.
                W a=c-x-y*.6f, b=c-x*.8f+y*.8f, e=c+x*.9f+y*.7f, f=c+x*1.05f-y*.75f, mid=z*.42f, thick=z*.24f;
                W m0=(a+f)*.5f+mid, m1=(b+e)*.5f+mid;
                SolidQuad(a,b,m1,m0,p.Hue,c-z);SolidQuad(m0,m1,e,f,p.Hue,c-z);
                SolidQuad(a-thick,b-thick,m1-thick,m0-thick,p.Hue.Darkened(.35f),c+z*2);SolidQuad(m0-thick,m1-thick,e-thick,f-thick,p.Hue.Darkened(.35f),c+z*2);
                var broken=p.Hue.Lightened(.3f);
                SolidQuad(b,b-thick,m1-thick,m1,broken,c);SolidQuad(m1,m1-thick,e-thick,e,broken,c);SolidQuad(a,a-thick,m0-thick,m0,broken,c);SolidQuad(m0,m0-thick,f-thick,f,broken,c);
                SolidQuad(a,b,b-thick,a-thick,broken,c);SolidQuad(e,f,f-thick,e-thick,broken,c);
                break;
            }
            case Bit.Cloth:
            {
                W sag=z*(.5f*Sin(p.Age*9+p.Seed)*(p.Down?.15f:1));
                SolidQuad(c-x-y*.7f,c-x*.7f+y,c+y*.8f+sag,c-y*.9f+sag,p.Hue,c-z);
                SolidQuad(c-y*.9f+sag,c+y*.8f+sag,c+x+y*.6f,c+x*.8f-y,p.Hue.Darkened(.15f),c-z);
                break;
            }
            case Bit.Petal:
            {
                W fold=z*.35f;
                SolidTri(c-y*1.2f,c+x*.7f+fold,c+y,p.Hue,c-z);SolidTri(c-y*1.2f,c-x*.7f+fold,c+y,p.Hue.Lightened(.12f),c-z);
                break;
            }
            case Bit.Chip: Rock(c,r,p.Seed,p.Hue,p.Down?0:p.Turn); break;
            case Bit.Wood: Slab(c,x*.28f,y*1.5f,z*.22f,p.Hue); break;
            case Bit.Metal:
                Slab(c,x*.7f,y*1.05f,z*.2f,p.Hue);
                break;
            case Bit.Drop:
            {
                float speed=p.V.Length();
                W along=speed>.1f?p.V/speed:Sky;
                float len=r*(1.5f+Min(2.2f,speed*.35f));
                Spike(c,c-along*len,r,p.Hue,5);Spike(c,c+along*r*.8f,r,p.Hue.Lightened(.2f),5);
                break;
            }
            case Bit.Sand: Rock(c,r,p.Seed,p.Hue,p.Turn); break;
        }
    }

    void DrawPuff(in Puff p)
    {
        float u=p.Age/p.Life, fade=1-u, r=p.Size;
        W at=p.Who!=null?Pos(match.DisplayPos(p.Who),p.At.Y):p.At;
        switch(p.Kind)
        {
            case Spark: FxBurst(at,u,(int)(9+r*7),r,p.Hue,.028f); break;
            case Halo: FxRing(at,r*Sqrt(u),.09f+.12f*fade,p.Hue,fade*.85f,26); break;
            case Crack:
                // Hairline breaks running out from where the point went in.
                for(int j=0;j<7;j++)
                {
                    W from=at, way=RadialFx(j*Tau/7+at.X*5+.3f*Sin(j*4.1f));
                    float len=r*(.55f+.45f*Abs(Sin(j*2.9f+at.Z)))*ClampFx(p.Age/.05f);
                    for(int k=1;k<=3;k++)
                    {
                        W to=at+way*(len*k/3)+way.Cross(Sky)*(.13f*r*Sin(j*3.7f+k*2.3f));
                        WireFx(from,to,.026f*(1.25f-k*.3f),Coal,.9f*ClampFx(fade*4));
                        from=to;
                    }
                }
                break;
            case Glint: FxStar(at,r*(.5f+.6f*Sin(u*PI)),p.Hue,fade); break;
            case Cloud:
                for(int j=0;j<9;j++)
                {
                    float a=j*2.4f+u*1.4f, k=.35f+.65f*((j*5)%9)/8f, v=Sqrt(u);
                    PuffFx(at+RadialFx(a)*(r*k*v)+Sky*(r*(.15f+.75f*((j*4)%9)/8f)*v),r*(.24f+.3f*v),p.Hue,.75f*Min(1,fade*1.7f));
                }
                break;
            case Dust:
                for(int j=0;j<11;j++)
                {
                    float v=1-(1-u)*(1-u);
                    PuffFx(at+RadialFx(j*Tau/11+at.X)*(r*(.25f+.75f*v))+Sky*(.06f+.22f*v),r*(.14f+.17f*v),p.Hue,.5f*fade);
                }
                break;
            case Fire:
                for(int j=0;j<11;j++)
                {
                    float v=(u*1.4f+j*.17f)%1, a=j*2.4f, wide=r*.5f*(1-.55f*v);
                    W q=at+RadialFx(a+u*3)*wide+Sky*(r*1.5f*v);
                    ShardFx(q,q+Sky*(r*.62f*(1-v*.5f))+RadialFx(a)*(.1f*r),.13f*r*(1-v),j%3==0?new Color("ffe27a"):p.Hue,fade*(1-v*.5f));
                }
                break;
            case Rime:
                // Ice crystals burst out of the floor and sink again.
                for(int j=0;j<9;j++)
                {
                    float grow=ClampFx(p.Age/.09f-j*.12f)*ClampFx(fade*3.2f), a=j*2.4f+.5f, far=r*(.18f+.5f*((j*4)%9)/8f);
                    W foot=at+RadialFx(a)*far;
                    Spike(foot,foot+(Sky+RadialFx(a)*.5f)*(r*(.72f-.35f*far/r)*grow),.085f*r*grow+.004f,j%3==0?AshFlash:StarIce,5);
                }
                PuffFx(at+Sky*(.15f+.3f*u),r*(.5f+.4f*u),RimeFx,.4f*fade);
                break;
            case Bolt:
                for(int j=0;j<4;j++)
                {
                    float a=j*Tau/4+Floor(p.Age*22)*1.7f;
                    ArcFx(at+Sky*.15f,at+RadialFx(a)*(r*(.7f+.3f*Sin(a*3)))+Sky*(.05f+.5f*(j%2)),fade,p.Age*60+j*9,p.Hue);
                }
                break;
            case Swirl:
                // The drink climbs round whoever swallowed it.
                for(int j=0;j<16;j++)
                {
                    float v=ClampFx(u*1.5f-j*.03f), a=j*.42f+u*11;
                    if(v is <=0 or >=1)continue;
                    W q=at+RadialFx(a)*(r*(.62f-.25f*v))+Sky*(1.95f*v);
                    MoteFx(q,.075f*(1-.5f*v),p.Hue,(1-v)*.95f);
                    FxLine(q,q-RadialFx(a+1.3f)*.2f-Sky*.09f,.028f,p.Hue,(1-v)*.7f);
                }
                break;
            case Fumes:
                for(int j=0;j<7;j++)
                {
                    float v=(u+j/7f)%1;
                    PuffFx(at+RadialFx(j*2.4f+u*2)*(r*.45f)+Sky*(1.1f*r*v),r*(.13f+.2f*v),p.Hue,.55f*fade*Sin(v*PI));
                }
                break;
        }
    }

    // What a good gives off by itself, in the air and while it waits on the stone.
    void DrawShotAura(Shot s)
    {
        float g=s.Time-s.Duration;
        W at=s.Model.Position;
        if(g<0)
        {
            W tail=s.At(Max(0,s.Time-.085f)), far=s.At(Max(0,s.Time-.17f));
            Color hue=IsBlade(s.Item)?EdgeOf(s.Item):s.Item switch{0=>RedGlass,6=>HasteFx,7=>AleFx,11=>AcidFx,14=>HexFx,18=>GoldFlash,25=>WindFx,_=>AshFlash};
            float glow=IsBlade(s.Item)?.85f:.28f;
            FxLine(tail,at,.07f,hue,glow);FxLine(far,tail,.045f,hue,glow*.5f);
            if(s.Item is 8 or 13)FuseFx(s);
            if(s.Item==20)RopeTo(at+s.Model.Basis.Y*-.36f,s.From,.0f,ClampFx(1-g));
            return;
        }
        if(s.Off)return;
        W foot=Pos(s.Here,.04f);
        float seed=s.Pos.X*3+s.Pos.Y, clock=s.Time;
        switch(s.Item)
        {
            case 1:
                for(int j=0;j<9;j++)
                {
                    float v=(clock*1.5f+j*.111f)%1;
                    W q=foot+RadialFx(j*2.4f+seed)*(.23f*(1-.4f*v))+Sky*(.62f*v);
                    ShardFx(q,q+Sky*(.46f*(1-.4f*v)),.13f*(1-.8f*v),j%3==0?new Color("ffd24a"):j%3==1?FlameFx:new Color("f0500c"),1-v*v);
                }
                break;
            case 3:
                for(int j=0;j<5;j++)
                {
                    float v=(clock*1.1f+j*.2f)%1;
                    MoteFx(foot+RadialFx(j*2.4f+seed)*.27f+Sky*(.7f*v),.07f+.05f*v,VenomFx,.85f*(1-v));
                }
                FxDisc(foot,.46f*ClampFx(g*3),new Color("3f7a1c"),.75f,.25f,12);
                break;
            case 4:
            {
                float grow=ClampFx(g*4);
                DiscFx(foot,.62f*grow,StarIce,.6f,14);
                for(int j=0;j<6;j++)
                {
                    W q=foot+RadialFx(j*1.05f+seed)*(.2f+.09f*(j%2));
                    Spike(q,q+(Sky+RadialFx(j*1.05f+seed)*.55f)*((.2f+.08f*(j%3))*grow),.045f*grow,StarIce,5);
                }
                break;
            }
            case 5:
                for(int j=0;j<2;j++)
                {
                    float a=Floor(clock*14)*2.1f+j*3+seed;
                    ArcFx(at+Sky*.12f,foot+RadialFx(a)*.62f,.85f,clock*50+j*7,BoltFx);
                }
                break;
            case 8: case 13: FuseFx(s); break;
            case 20: RopeTo(at+s.Model.Basis.Y*-.36f,foot+new W(-s.Dir.X,0,-s.Dir.Y)*2.6f,.12f,1); break;
        }
    }
    // The lit end spits while the ball bowls along; the smoke ball already leaks.
    void FuseFx(Shot s)
    {
        W tip=s.Model.Position+s.Model.Basis*(s.Item==8?new W(.055f,.33f,.022f):new W(-.05f,.35f,.09f));
        float v=(s.Time*5)%1;
        FxBurst(tip,v,5,.38f,s.Item==8?HotFlash:AshFlash,.016f);
        MoteFx(tip,.055f,GoldFlash,.95f);
        if(s.Item==8)for(int j=1;j<=5;j++)
        {
            float back=s.Time-j*.055f;
            if(back<0)break;
            PuffFx(s.Place(back)+Sky*(.05f*j),.09f+.035f*j,SmokeFx,.5f*(1-j/6f));
        }
    }
    void RopeTo(W a,W b,float sag,float alpha)
    {
        if(alpha<=0)return;
        const int n=9;
        W prev=a;
        for(int i=1;i<=n;i++)
        {
            float u=i/(float)n;
            W q=a.Lerp(b,u)+W.Right*(sag*Sin(u*9)*(1-Abs(2*u-1)*.4f));
            if(sag>0)q.Y=Max(.045f,a.Y*(1-u)*(1-u));
            Rod(prev,q,.022f,RopeFx,4);
            prev=q;
        }
    }

    // -------------------------------------------------------------- contact

    // Every touch of the stone: the first is the hit, later ones are bounces.
    void Tap(Shot s,int n)
    {
        W at=Pos(s.Here,.05f), d=new W(s.Dir.X,0,s.Dir.Y);
        float soft=n==1?1:.5f/n;
        void Grit(int count,float size)=>Spray(Bit.Chip,at,count,2.1f,3.1f,size,StoneMid,StoneLight,-d*.6f);
        switch(s.Item)
        {
            case 1: case 3: case 4: case 5:
                sound.Play("stick",Chance(.95f,1.1f));
                AddPuff(Crack,at,.55f,Coal,5);Grit(9,.05f);Jolt(.03f);
                AddPuff(Spark,at+Sky*.05f,1.1f,AshFlash,.3f);AddPuff(Dust,at,.42f,StoneLight,.55f);
                EdgeFx(s.Item,at,.85f);
                break;
            case 20:
                sound.Play("stick",.82f);sound.Play("metal",1.2f);
                AddPuff(Crack,at,.75f,Coal,5);Grit(12,.07f);Jolt(.05f);AddPuff(Spark,at,1.2f,GoldFlash,.32f);AddPuff(Dust,at,.5f,StoneLight,.6f);
                break;
            case 17:
                sound.Play("stick",.7f);
                AddPuff(Crack,at,.55f,Coal,5);Grit(10,.055f);Jolt(.03f);AddPuff(Dust,at,.7f,StoneLight,.7f);
                break;
            case 2:
                sound.Play(n<=3?"metal":"ping",n<=3?1.12f+.14f*n:.8f+.07f*n);
                if(n<=3){AddPuff(Spark,at,1.35f/n,GoldFlash,.32f);AddPuff(Dust,at,.55f/n,StoneLight,.5f);}
                if(n==1){Grit(5,.045f);Jolt(.03f);}
                break;
            case 18:
                sound.Play("ping",.95f+.16f*n);
                AddPuff(Spark,at,.95f*soft+.2f,GoldFlash,.3f);if(n==1)AddPuff(Glint,at+Sky*.3f,.22f,GoldFlash,.3f);
                break;
            case 0: case 6:
                sound.Play("clink",.95f+.12f*n);
                AddPuff(Dust,at,.34f,StoneLight,.4f);
                if(n==1)Spray(Bit.Drop,at+Sky*.3f,4,1.2f,2.2f,.028f,s.Item==0?RedGlass:HasteFx);
                break;
            case 7:
                sound.Play("clay",1.15f+.1f*n);
                Spray(Bit.Drop,at+Sky*.35f,n==1?11:4,1.7f,3,.034f,AleFx,FoamFx,d);AddPuff(Dust,at,.34f,StoneLight,.4f);
                break;
            case 8:
                sound.Play("clay",1.35f+.1f*n);
                AddPuff(Cloud,at,.45f*soft+.12f,SmokeFx,.7f);
                break;
            case 13:
                sound.Play("ping",.72f+.1f*n);
                AddPuff(Spark,at,.8f*soft+.2f,AshFlash,.28f);
                break;
            case 9:
                sound.Play("flop",1.1f);sound.Play("ping",.7f);
                AddPuff(Dust,at,.45f*soft+.1f,StoneLight,.5f);
                break;
            case 14:
                sound.Play("flop",1.25f);
                AddPuff(Dust,at,.4f*soft+.1f,StoneLight,.5f);AddPuff(Fumes,at,.5f,HexFx,.8f);
                break;
            case 26:
                sound.Play("flop",1.4f);
                Spray(Bit.Petal,at+Sky*.15f,12,1.8f,2.6f,.06f,PetalFx,LeafFx);
                break;
            case 10:
                sound.Play("metal",.78f);sound.Play("keys",.8f);
                Grit(6,.05f);Jolt(.05f);AddPuff(Dust,at,.75f,StoneLight,.7f);AddPuff(Spark,at,.8f,GoldFlash,.28f);
                break;
            case 23:
                sound.Play("clay",.7f);sound.Play("metal",.68f);
                AddPuff(Crack,at,1.35f,Coal,5);Grit(16,.085f);Jolt(.12f);AddPuff(Dust,at,1.1f,StoneLight,.8f);
                break;
            case 19: sound.Play("paper"); AddPuff(Dust,at,.3f,StoneLight,.4f); break;
            case 25: sound.Play("paper",1.2f); AddPuff(Dust,at,.45f,StoneLight,.5f); break;
            case 21: sound.Play("clay",1.5f+.06f*n); AddPuff(Dust,at,.26f,StoneLight,.35f); break;
            case 22: sound.Play("keys",1+.12f*n); AddPuff(Spark,at,.6f*soft+.2f,GoldFlash,.25f); break;
            case 24: sound.Play("ping",.85f+.15f*n); AddPuff(Dust,at,.28f,StoneLight,.4f); break;
            case 11: case 12: case 15: case 16: break; // These break in the same instant.
            default: sound.Play("ping",.9f);AddPuff(Glint,at+Sky*.3f,.3f,GoldFlash,.4f); break;
        }
    }

    void EdgeFx(int item,W at,float r,Fighter who=null)
    {
        switch(item)
        {
            case 1: AddPuff(Fire,at,r,FlameFx,.6f,who);AddPuff(Spark,at,r*1.6f,HotFlash,.45f);if(who==null)AddScar(at,W.Right,2,.42f); break;
            case 3: Spray(Bit.Drop,at+Sky*.1f,11,2.1f,3,.034f,VenomFx,AcidFx);AddPuff(Fumes,at,r*.9f,VenomFx,.9f,who); break;
            case 4: Spray(Bit.Glass,at+Sky*.1f,8,2.3f,3.2f,.055f,StarIce,AshFlash);if(who==null){AddPuff(Rime,at,r*.9f,StarIce,.9f);AddScar(at,W.Right,3,.7f);}else AddPuff(Cloud,at,r*.6f,RimeFx,.7f,who); break;
            case 5: AddPuff(Bolt,at,r*1.3f,BoltFx,.42f,who);AddPuff(Glint,at+Sky*.2f,r*.5f,AshFlash,.2f); break;
        }
    }

    // A vessel gives way: wall pieces, whatever was inside, and the stain it leaves.
    void Smash(int item,W at)
    {
        W floor=new W(at.X,.05f,at.Z);
        switch(item)
        {
            case 0: case 6:
            {
                var glass=item==0?RedGlass:BlueGlass; var drink=item==0?new Color("c8201c"):HasteFx;
                sound.Play("glass",Chance(.95f,1.1f));
                Spray(Bit.Glass,at,17,2.9f,3.4f,.09f,glass,glass.Lightened(.2f));Spray(Bit.Wood,at+Sky*.2f,1,1.4f,4,.07f,CorkFx);Spray(Bit.Metal,at,3,2,3,.05f,BronzeFx);
                Spray(Bit.Drop,at,30,2.5f,3.3f,.062f,drink,drink.Lightened(.12f));AddPuff(Spark,at,1.3f,glass.Lightened(.3f),.38f);
                break;
            }
            case 7:
                sound.Play("clay",.9f);sound.Play("glass",.75f);
                Spray(Bit.Wood,at,13,2.6f,3.4f,.12f,Wood,DarkWoodFx);Spray(Bit.Metal,at,4,2.2f,3,.075f,IronFx);
                Spray(Bit.Drop,at,30,2.7f,3.5f,.062f,AleFx,FoamFx);
                break;
            case 8:
                sound.Play("clay",1.1f);sound.Play("burst",1.25f);
                Spray(Bit.Clay,at,14,3.2f,3.2f,.1f,new Color("8d8885"),new Color("5f5a58"));
                AddPuff(Cloud,at-Sky*.75f,1.45f,SmokeFx,1.6f);AddPuff(Spark,at,1.2f,HotFlash,.3f);
                break;
            case 11:
                sound.Play("glass",.8f);sound.Play("venom",.9f);
                Spray(Bit.Glass,at,20,3.6f,3.6f,.1f,JarFx,AcidFx);Spray(Bit.Wood,at+Sky*.2f,2,1.6f,4.2f,.08f,CorkFx);
                Spray(Bit.Drop,at,34,4,3.9f,.055f,AcidFx,new Color("5fae22"));
                break;
            case 12:
                sound.Play("clay",.85f);sound.Play("flop",.8f);
                Spray(Bit.Clay,at,23,3.1f,3.5f,.13f,ClayFx,ClayFx.Darkened(.2f));
                Spray(Bit.Drop,at,28,3.4f,3.2f,.06f,new Color("1c120c"),new Color("3a2614"));
                break;
            case 13:
                sound.Play("burst",1.1f);sound.Play("shock",1.3f);
                Spray(Bit.Metal,at,18,5.2f,4.6f,.075f,BronzeFx,IronFx);
                AddPuff(Halo,floor,2.6f,AshFlash,.4f);AddPuff(Cloud,at,1.1f,new Color("d8d2c6"),1.1f);AddScar(floor,W.Right,2,1.1f);Jolt(.15f);
                break;
            case 16:
                sound.Play("flop",.75f);sound.Play("burst",.85f);
                Spray(Bit.Cloth,at,11,2.7f,4.2f,.16f,SackFx,new Color("7a5c36"));
                Spray(Bit.Sand,at,54,3.5f,4.1f,.036f,SandFx,new Color("b8955a"));
                AddStain(floor,1.05f,new Color("a98a58"),4);Jolt(.05f);
                break;
        }
    }

    // Nobody wanted it. Bottles crack where they lie, the rest crumbles to dust.
    void Forsake(Shot s)
    {
        W at=s.Model.Position;
        if(s.Item is 0 or 6 or 7 or 8){Smash(s.Item,at);return;}
        AddPuff(Dust,Pos(s.Here,.05f),.7f,StoneLight,.7f);
        Hand(s,null);
    }

    // --------------------------------------------- goods that reach a fighter

    // A good that has left the ground game: on its way to a fighter, held on to
    // a body, or doing its last trick where it lies.
    sealed class Handed
    {
        public Node3D Model; public int Item; public Fighter Who; public Transform3D From; public float Age,Size,Spin,Still; public bool Struck,Free; public W V,Turn; public W Rope; public bool Front;
    }
    readonly List<Handed> handed=new();
    const float Leap=.2f;

    static bool Clings(int item)=>item is 2 or 9 or 10 or 14 or 17 or 18 or 19 or 20;
    static bool Holds(Handed h)=>h.Who.Alive && (h.Age<.9f || h.Item switch
    {
        2=>h.Who.Shield, 9=>h.Who.Guard, 10=>h.Who.Root>0, 14=>h.Who.Hex>0, 17=>h.Who.Flag>0, 18=>h.Who.Crown, 19=>h.Who.Bounty, _=>false
    });

    void Hand(Shot s,Fighter f)
    {
        var m=s.Model; s.Model=null;
        if(f!=null && Clings(s.Item))Release(f,s.Item);
        var at=m.Transform;
        handed.Add(new Handed{Model=m,Item=s.Item,Who=f,From=new Transform3D(at.Basis.Orthonormalized(),at.Origin),Size=Grow(s.Item),
            Rope=at.Origin-new W(s.Dir.X,0,s.Dir.Y)*3.4f+Sky*1.1f,Front=f!=null && FacesUs(f)});
        if(f!=null && s.Time-s.Duration>.1f && WayOf(s.Item) is Way.Stick or Way.Plant)
        {
            // Torn out of the stone.
            Spray(Bit.Chip,Pos(s.Here,.05f),7,1.6f,3,.05f,StoneMid,StoneLight);sound.Play("stick",1.3f);
        }
    }
    // Things that slap on land on whichever side the stands can see.
    bool FacesUs(Fighter f)=>Cos(actors[f.Kind].Facing)>.25f;
    void Release(Fighter f,int item)
    {
        for(int i=handed.Count-1;i>=0;i--)
            if(handed[i].Who==f && handed[i].Item==item){handed[i].Model.QueueFree();handed.RemoveAt(i);}
    }

    Transform3D BoneOf(Fighter f,string name)=>actors[f.Kind].Body.GetNode<Node3D>("Rig/"+name).GlobalTransform.Orthonormalized();
    // Where it ends up on the body, and how big.
    (Transform3D At,float Size) Perch(Handed h)
    {
        var f=h.Who;
        float tall=actors[f.Kind].Body.Scale.Y;
        Transform3D On(string bone,W at,W turn)=>BoneOf(f,bone)*new Transform3D(Basis.FromEuler(turn),at*tall);
        return h.Item switch
        {
            2=>(On("LBracer",new(.13f,-.12f,.05f),new(0,PI*.5f,0)),.92f*tall),
            9=>(On("LFist",new(0,.02f,0),new(0,0,PI)),.66f*tall),
            10=>(Foot(f,"RBoot",.17f),1.5f*tall),
            14=>(On("Chest",new(.02f,.34f,h.Front?.36f:-.3f),new(h.Front?-.1f:.12f,h.Front?0:PI,.18f)),.95f*tall),
            17=>(On("Chest",new(.12f,.62f,-.24f),new(-.16f,.25f,.1f)),1.45f*tall),
            18=>(On("Head",new(0,.33f,-.01f),new(-.06f,0,.07f)),.72f*tall),
            19=>(On("Chest",new(0,.16f,h.Front?.34f:-.3f),new(.05f,h.Front?0:PI,-.09f)),1.02f*tall),
            20=>(On("Chest",new(0,.2f,h.Front?.3f:-.3f),new(h.Front?-PI*.5f:PI*.5f,0,0)),1.35f*tall),
            8=>(On("Chest",new(0,.1f,.34f),W.Zero),1*tall),
            0 or 6 or 7 or 26=>(On("Head",new(0,.02f,.34f),new(-.9f,0,0)),1*tall),
            _=>(On("RFist",new(0,.3f,0),W.Zero),1.1f*tall)
        };
    }
    Transform3D Foot(Fighter f,string bone,float up){ var b=BoneOf(f,bone); return new Transform3D(new Basis(Sky,actors[f.Kind].Facing),new W(b.Origin.X,up,b.Origin.Z)); }

    void TickHanded(float dt)
    {
        // Lasting gifts are worn as long as they work, also after loading a save.
        if(phase==Phase.Fight)foreach(var f in match.Fighters)
        {
            if(!f.Alive || !actors[f.Kind].Body.Visible)continue;
            Wear(f,2,f.Shield);Wear(f,9,f.Guard);Wear(f,14,f.Hex>0);Wear(f,17,f.Flag>0);Wear(f,18,f.Crown);Wear(f,19,f.Bounty);
        }
        for(int i=handed.Count-1;i>=0;i--)
        {
            var h=handed[i];
            h.Age+=dt;
            bool gone=h.Who==null?!Trick(h,dt):h.Who!=null && !match.Fighters.Contains(h.Who) || !Carry(h,dt);
            if(gone){h.Model.QueueFree();handed.RemoveAt(i);}
        }
    }
    void Wear(Fighter f,int item,bool on)
    {
        if(!on)return;
        foreach(var h in handed)if(h.Who==f && h.Item==item && !h.Free)return;
        var m=hand.MakeProjectile(item);
        arena.AddChild(m);
        handed.Add(new Handed{Model=m,Item=item,Who=f,From=Transform3D.Identity,Size=1,Age=1,Struck=true,Front=FacesUs(f)});
    }

    bool Carry(Handed h,float dt)
    {
        if(h.Free)return Fall(h,dt);
        var (at,size)=Perch(h);
        if(h.Age<Leap)
        {
            float u=h.Age/Leap, k=u*u*(3-2*u);
            var q=h.From.Basis.GetRotationQuaternion().Slerp(at.Basis.GetRotationQuaternion(),k);
            var spin=new Basis(W.Right,IsBlade(h.Item) || h.Item is 2 or 18?-Tau*(1-k):0);
            h.Model.Transform=new Transform3D(new Basis(q)*spin*Basis.FromScale(W.One*Mathf.Lerp(h.Size,size,k)),h.From.Origin.Lerp(at.Origin,k)+Sky*(.55f*Sin(u*PI)));
            return true;
        }
        if(!h.Struck){h.Struck=true;Struck(h,at.Origin);}
        if(h.Item is 0 or 6 or 7 or 8 or 26)return false; // Smashed.
        float since=h.Age-Leap;
        if(Clings(h.Item))
        {
            if(!Holds(h)){LetGo(h);return true;}
            // It slaps on, wobbles and then moves with the body.
            float jar=Exp(-8*since)*Sin(38*since), swell=1+.35f*Exp(-14*since);
            h.Model.Transform=at*new Transform3D(new Basis(W.Back,.28f*jar)*Basis.FromScale(W.One*size*swell),W.Zero);
            if(h.Item==20)RopeTo(at.Origin,h.Rope,0,1);
            return true;
        }
        // Blades melt into the weapon in hand.
        float left=1-ClampFx((since-.3f)/.18f);
        if(left<=0)return false;
        h.Model.Transform=at*new Transform3D(Basis.FromScale(W.One*size*left*(1+.3f*Exp(-12*since))),W.Zero);
        return true;
    }

    void Struck(Handed h,W at)
    {
        var f=h.Who;
        W body=Pos(match.DisplayPos(f),.05f);
        switch(h.Item)
        {
            case 0: Smash(0,at);AddPuff(Swirl,body,1,new Color("ff5a48"),.9f,f);AddPuff(Halo,body,1.1f,RedGlass,.5f,f); break;
            case 6: Smash(6,at);AddPuff(Swirl,body,1,HasteFx,.8f,f);AddPuff(Halo,body,1.1f,HasteFx,.5f,f); break;
            case 7: Smash(7,at);AddPuff(Swirl,body,1,RageFx,.9f,f);AddPuff(Fire,body,.9f,RageFx,.6f,f); break;
            case 8: Smash(8,at); break;
            case 1: case 3: case 4: case 5:
                sound.Play("parry",1.1f);AddPuff(Spark,at,1.2f,EdgeOf(h.Item),.35f);AddPuff(Glint,at,.42f,EdgeOf(h.Item),.32f);
                EdgeFx(h.Item,at,.8f,null);
                sound.Play(h.Item switch{1=>"scorch",3=>"venom",4=>"frost",_=>"shock"});
                break;
            case 2: sound.Play("metal",1.3f);AddPuff(Spark,at,1.4f,GoldFlash,.38f);AddPuff(Halo,at,.8f,SteelFlash,.35f); break;
            case 9: sound.Play("ping",.8f);sound.Play("flop",1.2f);AddPuff(Spark,at,1.1f,GoldFlash,.35f);AddPuff(Glint,at,.35f,GoldFlash,.3f); break;
            case 10: sound.Play("metal",1.05f);sound.Play("rend");Spray(Bit.Drop,at+Sky*.2f,9,1.6f,2.6f,.035f,WetBlood,DarkBlood);AddPuff(Spark,at+Sky*.2f,1.3f,AshFlash,.3f);Jolt(.09f); break;
            case 14: sound.Play("flop",1.15f);AddPuff(Fumes,at,.9f,HexFx,1.1f);AddPuff(Halo,body,1.1f,HexFx,.6f,f); break;
            case 17: sound.Play("stick",.9f);AddPuff(Halo,body,1.4f,BloodFlash,.6f,f);AddPuff(Dust,body,.8f,StoneLight,.6f); break;
            case 18: sound.Play("ping",1.2f);AddPuff(Glint,at,.7f,GoldFlash,.5f);AddPuff(Spark,at,1.3f,GoldFlash,.45f);AddPuff(Halo,body,1.3f,CrownFx,.6f,f); break;
            case 19: sound.Play("paper",.85f);sound.Play("flop",1.45f);AddPuff(Spark,at,.8f,TargetFx,.3f); break;
            case 20: sound.Play("metal",1.25f);AddPuff(Spark,at,1.2f,AshFlash,.32f); break;
            case 26: sound.Play("flop",1.5f);Spray(Bit.Petal,at,46,2.9f,4.4f,.07f,PetalFx,new Color("d8344c"));Spray(Bit.Petal,at,12,2.3f,3.6f,.06f,LeafFx); break;
            default: sound.Play("ping",1.1f);AddPuff(Glint,at,.6f,GoldFlash,.5f);AddPuff(Halo,body,1.2f,GoldFlash,.5f,f); break;
        }
    }

    // The effect is spent or its wearer is down: it comes off and drops.
    void LetGo(Handed h)
    {
        h.Free=true;h.Still=0;
        h.V=RadialFx(Chance(0,Tau))*Chance(.7f,1.7f)+Sky*Chance(2.2f,3.3f);
        h.Turn=new W(Chance(-1,1),Chance(-1,1),Chance(-1,1)+.1f).Normalized();h.Spin=Chance(6,11);
        W at=h.Model.Position;
        if(h.Item==2){sound.Play("metal",1.4f);AddPuff(Spark,at,1.4f,SteelFlash,.35f);Spray(Bit.Metal,at,5,2.4f,3,.06f,IronFx,BronzeFx);}
        else if(h.Item==10)sound.Play("metal",1.2f);
        else if(h.Item==14)AddPuff(Fumes,at,.7f,HexFx,.8f);
    }
    bool Fall(Handed h,float dt)
    {
        var t=h.Model.Transform;
        if(h.Still>0)
        {
            h.Still+=dt;
            if(h.Still>1.3f)return false;
            if(h.Still>1)h.Model.Transform=new Transform3D(t.Basis*Basis.FromScale(W.One*Max(.02f,1-dt/Max(.02f,1.3f-h.Still))),t.Origin);
            return true;
        }
        h.V+=W.Down*((h.Item==19?6:15)*dt);
        if(h.Item==19)h.V*=Exp(-1.6f*dt);
        W p=t.Origin+h.V*dt;
        if(p.Y<.1f && OverStone(p))
        {
            p.Y=.1f;
            if(h.V.Y<-2.2f && h.Item!=19){h.V=new W(h.V.X*.55f,-h.V.Y*.34f,h.V.Z*.55f);h.Spin*=.5f;sound.Play(h.Item is 14 or 9 or 17?"flop":"ping",.9f);}
            else h.Still=.001f;
        }
        h.Model.Transform=new Transform3D(new Basis(h.Turn,h.Spin*dt)*t.Basis,p);
        return p.Y>-6;
    }

    // Goods with nobody to go to play out where they lie: the fan whirls up a
    // gust, the whistle blows, the key turns, the lever's spikes come and go.
    bool Trick(Handed h,float dt)
    {
        float a=h.Age, up=0, turn=0, size=h.Size;
        float life=h.Item switch{25=>1.1f,24=>1,22=>.9f,21=>1.5f,23=>1.5f,20=>1.1f,_=>.3f};
        if(a>=life)return false;
        size*=ClampFx((life-a)/.22f);
        switch(h.Item)
        {
            case 25: up=.95f*Sin(ClampFx(a/life)*PI);turn=a*27; break;
            case 24: up=.6f*ClampFx(a/.15f)+.05f*Sin(a*70);turn=.12f*Sin(a*55); break;
            case 22: up=.75f*ClampFx(a/.18f);turn=ClampFx((a-.3f)/.16f)*PI*.5f; break;
            case 21: up=.04f*Abs(Sin(a*20))*Exp(-5*a); break;
            case 23: up=-.4f*ClampFx((a-1.1f)/.4f); break;
            case 20: RopeTo(h.From.Origin+h.From.Basis.Y*(-.3f*size),new W(h.Rope.X,.05f,h.Rope.Z),.12f,1); break;
        }
        var b=h.From.Basis;
        if(h.Item==22)
        {
            // Stands up and turns in a lock that is not there.
            float k=ClampFx(a/.18f);
            b=new Basis(b.GetRotationQuaternion().Slerp(Quaternion.Identity,k))*new Basis(Sky,turn);
        }
        else if(turn!=0)b=new Basis(Sky,turn)*b;
        if(h.Item==25)b=new Basis(Sky,turn)*new Basis(W.Right,.5f*Sin(a*9))*h.From.Basis;
        h.Model.Transform=new Transform3D(b*Basis.FromScale(W.One*Max(.01f,size)),h.From.Origin+Sky*up);
        return true;
    }

    // Caught in something that is drawn already, so no loose cords round the legs.
    bool Snared(Fighter f)
    {
        foreach(var h in handed)if(h.Who==f && h.Item==10 && !h.Free)return true;
        foreach(var b in itemBlasts)if(b.Item==15 && NV.DistanceSquared(b.Pos,f.Pos)<b.Radius*b.Radius*1.4f)return true;
        return false;
    }

    // Rope mesh dropped over a ring: it hangs on whoever stands under it.
    void DrawNet(ItemBlast b,float life)
    {
        const int n=8;
        float half=Min(b.Radius,4)*.82f, fall=ClampFx(b.Age/.3f), drop=2.5f*(1-fall*fall), thin=ClampFx((life-b.Age)/.35f), open=.35f+.65f*ClampFx(b.Age/.22f);
        var under=match.Fighters.Where(f=>f.Alive && NV.DistanceSquared(f.Pos,b.Pos)<half*half*1.7f).Select(f=>(At:Pos(match.DisplayPos(f)),Tall:2.02f*actors[f.Kind].Body.Scale.Y)).ToArray();
        W Knot(int i,int j)
        {
            W p=Pos(b.Pos)+new W((i-n*.5f)/(n*.5f)*half,0,(j-n*.5f)/(n*.5f)*half)*open;
            // Round off the corners so it reads as a cast net, not a grid.
            W o=p-Pos(b.Pos); float far=o.Length(), most=half*open*1.12f;
            if(far>most)p=Pos(b.Pos)+o*(most/far);
            float y=.045f+.03f*Abs(Sin(i*2.1f+j*3.3f));
            foreach(var (at,tall) in under)
            {
                float d=new W(p.X-at.X,0,p.Z-at.Z).Length();
                y=Max(y,tall-1.75f*Max(0,d-.16f)*Max(0,d-.16f)*2-.55f*d);
            }
            p.Y=Max(y,drop+.1f*Sin(i+j+b.Age*20)*(1-fall));
            return p;
        }
        var knots=new W[n+1,n+1];
        for(int i=0;i<=n;i++)for(int j=0;j<=n;j++)knots[i,j]=Knot(i,j);
        for(int i=0;i<=n;i++)for(int j=0;j<=n;j++)
        {
            bool rim=i==0 || j==0 || i==n || j==n;
            if(i<n)Rod(knots[i,j],knots[i+1,j],(j==0 || j==n?.03f:.019f)*thin,RopeFx,4);
            if(j<n)Rod(knots[i,j],knots[i,j+1],(i==0 || i==n?.03f:.019f)*thin,RopeFx,4);
            if(rim && (i+j)%2==0)Rock(knots[i,j]+Sky*.02f,.062f*thin,i+j,ColdIron);
        }
    }
}

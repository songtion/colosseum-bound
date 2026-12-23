using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using V=Godot.Vector3;

// The animals of the beast incident. Same joints as Beasts.cs expects: a body and
// separate limbs, each limb modelled about its own pivot. They face +Z.
public static class HeroBeasts
{
    static readonly Mat Tusk=new(0xd8c79c,0,.45f,0,0,0x7a5a3a),Iron=new(0x5c5a60,.85f,.5f),Rust=new(0x7a4a32,.6f,.3f),Brass=new(0xb98a3e,.9f,.6f),Strap=new(0x5a3826,0,.2f,0,2),
        Hoof=new(0x2c2420,0,.4f),Red=new(0xff3a12,0,.6f,1),Green=new(0xb4ff3a,0,.6f,1),Pupil=new(0x120604,0,.9f),Gum=new(0x7a2a2c,0,.5f),Wood=new(0x6b4629,0,.12f,0,3,0x3a2415),Pelt=new(0x5a3c28,0,.08f,0,5,0x2e1d15),Skull=new(0xcdbf9b,0,.25f,0,0,0x6a5640);

    /// <summary>Parts by name: Body, Leg0-3, Arm0-1.</summary>
    public static Dictionary<string,Sculpt> Build(string kind)
    {
        Seed(900+kind.Length); return kind switch{"Boar"=>Boar(),"Tiger"=>Tiger(),_=>Giant()};
    }
    static float Many(float k,params float[] d){ float r=d[0]; for(int i=1;i<d.Length;i++) r=Join(r,d[i],k); return r; }
    static V Flip(V p)=>P(Abs(p.X),p.Y,p.Z);
    static void Tuft(Sculpt m,V at,V dir,V fall,float len,float r,Mat mat)
        =>m.Sweep(new[]{at-dir*r,at+dir*len*.4f,at+dir*len*.7f+fall*len*.35f,at+dir*len*.75f+fall*len*.8f},new[]{r*.8f,r,r*.7f,.001f},mat,7,.6f,dir.Cross(fall).Normalized(),7,2,.18f);
    static void Eye(Sculpt m,V at,V look,float r,Mat glow,Mat lid)
    {
        // A slanted ember under a heavy lid, not a round button.
        V x=(P(-Sign(at.X),-.42f,0)-look*P(-Sign(at.X),-.42f,0).Dot(look)).Normalized();
        m.Sweep(new[]{at-x*r*1.55f,at,at+x*r*1.55f},new[]{r*.25f,r*.95f,r*.12f},Pupil,10,.6f,look,9); m.Sweep(new[]{at-x*r*1.05f+look*r*.28f,at+look*r*.38f,at+x*r*1.15f+look*r*.24f},new[]{r*.12f,r*.62f,r*.08f},glow,10,.55f,look,9);
        m.Sweep(new[]{at-x*r*1.8f+Y*r*.75f,at+Y*r*.85f+look*r*.45f,at+x*r*1.6f+Y*r*.05f+look*r*.35f},new[]{r*.35f,r*.55f,r*.25f},lid,9,.7f,look,9);
    }
    static void Collar(Sculpt m,V at,Basis frame,float rx,float rz,int spikes)
    {
        m.Lathe(new[]{(-.055f,rx,rz),(-.05f,rx+.03f,rz+.03f),(.05f,rx+.03f,rz+.03f),(.055f,rx,rz)},Strap,28,2,at,frame);
        foreach(float y in new[]{-.05f,.05f}) m.Lathe(new[]{(y-.012f,rx+.02f,rz+.02f),(y,rx+.045f,rz+.045f),(y+.012f,rx+.02f,rz+.02f)},Iron,28,2,at,frame);
        for(int i=0;i<spikes;i++){ float a=(i+.5f)*Tau/spikes; V d=frame*P(Sin(a),0,Cos(a)),q=at+frame*P(Sin(a)*(rx+.02f),0,Cos(a)*(rz+.02f)); m.Lathe(new[]{(0f,.034f),(.03f,.03f),(.15f,.001f)},Iron,9,q,Aim(d)); }
    }
    static Basis Aim(V up){ V x=up.Cross(Abs(up.Z)<.9f?Z:X).Normalized(); return new Basis(x,up,x.Cross(up)); }

    static Dictionary<string,Sculpt> Boar()
    {
        var b=new Sculpt(); var hide=new Mat(0x5a3d2c,0,.1f,0,5); var bristle=new Mat(0x33211a,0,.12f,0,5,0x1e1410,0x6b4a34);
        float Body(V w)
        {
            V p=Flip(w);
            float d=Many(.12f,Ball(p,P(0,.80f,-.32f),P(.37f,.40f,.52f)),Ball(p,P(0,.92f,.22f),P(.41f,.50f,.46f)),Ball(p,P(.20f,.72f,.34f),P(.21f,.34f,.24f)),Ball(p,P(.20f,.70f,-.52f),P(.20f,.32f,.26f)),
                Ball(p,P(0,.82f,.70f),P(.30f,.33f,.30f)),Rod(p,P(0,.80f,.82f),P(0,.60f,1.30f),.235f,.135f));
            d=Join(d,Rod(p,P(.06f,.98f,.86f),P(.17f,.93f,1.06f),.055f,.045f),.06f);           // brow
            d=Join(d,Ball(p,P(.17f,.70f,.98f),P(.09f,.12f,.15f)),.07f);                        // jowl
            d=Join(d,Rod(p,P(0,.50f,.86f),P(0,.47f,1.24f),.12f,.075f),.05f);                  // jaw
            d=Carve(d,Slab(w,P(0,.525f,1.24f),P(.2f,.012f,.22f),.008f),.02f);                  // mouth
            d=Join(d,Ball(p,P(0,.60f,1.40f),P(.125f,.115f,.05f)),.025f);                       // snout disc
            d=Carve(d,Ball(p,P(.048f,.605f,1.455f),P(.025f,.036f,.03f)),.012f);
            for(int i=0;i<3;i++) d=Carve(d,Rod(p,P(0,.80f-.06f*i,1.13f+.07f*i),P(.12f,.76f-.06f*i,1.10f+.07f*i),.008f,.004f),.02f);
            return d;
        }
        b.Clay(Body,P(-.62f,.2f,-1f),P(.62f,1.55f,1.55f),.03f,hide,(p,n,c)=>
        {
            c=c.Lerp(Hex(0x2f1e18),.75f*Smooth(.95f,1.35f,p.Y)).Lerp(Hex(0x8a6a50),.45f*Smooth(.62f,.42f,p.Y));
            c=c.Lerp(Hex(0x9a6256),.85f*Smooth(1.22f,1.40f,p.Z)); if(p.Z>1.42f && Abs(Abs(p.X)-.048f)<.022f && Abs(p.Y-.605f)<.03f) c=Hex(0x2a1312);
            return c.Lerp(Hex(0x9c5a4a),.5f*Bell(p.X-.3f,.035f)*Bell(p.Z-.1f-.25f*p.Y,.2f));     // old scar
        });
        foreach(int s in new[]{-1,1})
        {
            Eye(b,P(s*.178f,.885f,1.075f),P(s*.62f,.1f,.78f).Normalized(),.028f,Red,bristle);
            b.Sweep(new[]{P(s*.12f,.53f,1.20f),P(s*.25f,.52f,1.32f),P(s*.33f,.68f,1.40f),P(s*.27f,.90f,1.36f)},new[]{.045f,.05f,.036f,.002f},Tusk,12,1,null,14);
            b.Sweep(new[]{P(s*.10f,.60f,1.24f),P(s*.19f,.63f,1.35f),P(s*.21f,.76f,1.38f)},new[]{.028f,.026f,.001f},Tusk,9,1,null,9);
            b.Sweep(new[]{P(s*.17f,1.05f,.74f),P(s*.27f,1.20f,.70f),P(s*.36f,1.30f,.62f)},new[]{.07f,.085f,.004f},hide,10,.35f,P(0,.2f,1),10);
        }
        for(int i=0;i<34;i++){ float t=i/33f,z=.86f-1.55f*t,y=Curve(t,(0,1.08f),(.3f,1.40f),(.6f,1.24f),(1,1.10f)); foreach(int s in new[]{-1,1}) Tuft(b,P(s*Rand(.0f,.07f),y-.03f,z),P(s*.35f+Rand(-.1f,.1f),1,.1f).Normalized(),P(s*.2f,.1f,-1).Normalized(),Curve(t,(0,.14f),(.3f,.26f),(1,.13f))*Rand(.8f,1.2f),.026f,bristle); }
        for(int i=0;i<12;i++){ float a=i*Tau/12; Tuft(b,P(Sin(a)*.24f,.60f+.10f*Cos(a),.90f),P(Sin(a),-.6f,-.5f).Normalized(),P(0,-.6f,-.8f),.10f,.012f,bristle); }
        b.Sweep(new[]{P(0,.98f,-.80f),P(0,1.03f,-.93f),P(.03f,.84f,-1.0f),P(.02f,.66f,-.98f)},new[]{.04f,.03f,.02f,.018f},hide,8,1,null,9); for(int i=0;i<5;i++) Tuft(b,P(.02f,.68f,-.98f),P(Rand(-.4f,.4f),-1,Rand(-.4f,.2f)).Normalized(),-Y,.14f,.02f,bristle);
        Collar(b,P(0,.86f,.60f),Turn(X,1.30f),.36f,.42f,11);
        // A saddle plate from an earlier owner, and the arrow that did not stop it.
        b.Shell((u,v)=>{ float a=(u-.5f)*2.5f; return P(Sin(a)*.425f,.84f+Cos(a)*.44f-.05f*(2*v-1)*(2*v-1),-.32f+.42f*(v-.5f)); },22,8,.02f,Iron,P(0,.8f,-.3f),false,"v0 v1 u0 u1",.045f,.016f,Rust);
        for(int i=0;i<5;i++){ float a=(i-2)*.5f; b.Lathe(new[]{(0f,.045f),(.03f,.04f),(.14f,.001f)},Rust,9,P(Sin(a)*.43f,.84f+Cos(a)*.44f,-.32f),Aim(P(Sin(a),Cos(a),0))); }
        b.Sweep(new[]{P(.30f,1.02f,-.62f),P(.52f,1.36f,-.78f)},new[]{.013f,.013f},Wood,7); foreach(int q in new[]{0,1,2}){ V d=Turn(P(.5f,.77f,-.36f),q*Tau/3)*P(.1f,0,.14f).Normalized(); b.Sweep(new[]{P(.47f,1.28f,-.745f),P(.47f,1.28f,-.745f)+d*.05f+P(.04f,.07f,-.03f),P(.53f,1.37f,-.785f)},new[]{.012f,.022f,.003f},new(0xa8322a),6,.3f,null,6); }
        var r=new Dictionary<string,Sculpt>{["Body"]=b};
        for(int i=0;i<4;i++)
        {
            bool front=i is 0 or 2; var m=new Sculpt(); r["Leg"+i]=m;
            m.Clay(p=>Many(.05f,Rod(p,P(0,.08f,0),P(0,-.16f,front?.02f:-.03f),.14f,.075f),Rod(p,P(0,-.16f,front?.02f:-.03f),P(0,-.38f,.01f),.066f,.055f),Ball(p,P(0,-.38f,.02f),P(.07f,.05f,.08f))),P(-.2f,-.46f,-.2f),P(.2f,.26f,.2f),.024f,hide,(p,n,c)=>c.Lerp(Hex(0x2a1b15),Smooth(-.1f,-.34f,p.Y)));
            foreach(int s in new[]{-1,1}) m.Lathe(new[]{(-.475f,.050f,.082f),(-.40f,.036f,.058f),(-.37f,.022f,.03f)},Hoof,12,2.4f,P(s*.036f,0,.03f)); for(int k=0;k<6;k++) Tuft(m,P(Sin(k)*.045f,-.31f,Cos(k)*.045f),P(Sin(k)*.4f,-1,Cos(k)*.4f).Normalized(),-Y,.08f,.016f,bristle);
        }
        return r;
    }

    static Dictionary<string,Sculpt> Tiger()
    {
        var b=new Sculpt(); var fur=new Mat(0xd07a26,0,.12f,0,5); var ruff=new Mat(0xe6d3ac,0,.1f,0,5,0xa88a5c); var dark=new Mat(0x2a1810,0,.12f,0,5); var claw=new Mat(0xe8dcb8,0,.5f);
        static float Stripe(V p){ float s=Sin(p.Z*21+1.6f*Sin(p.Y*7)+.8f*Sin(p.X*9))+.35f*Sin(p.Z*43+p.Y*13); return Smooth(.42f,.72f,s); }
        Color Coat(V p,V n,Color c)
        {
            c=c.Lerp(Hex(0xf0a040),.35f*Smooth(.8f,1.15f,p.Y)).Lerp(Hex(0xf0e2c4),.9f*Smooth(-.35f,-.8f,n.Y)*Smooth(1.0f,.8f,p.Y));
            return c.Lerp(Hex(0x23130c),.92f*Stripe(p)*Smooth(-.75f,-.2f,n.Y));
        }
        float Body(V w)
        {
            V p=Flip(w);
            float d=Many(.11f,Ball(p,P(0,.95f,-.50f),P(.27f,.29f,.42f)),Ball(p,P(0,.92f,-.05f),P(.27f,.27f,.52f)),Ball(p,P(0,.96f,.44f),P(.31f,.35f,.42f)),Ball(p,P(.19f,.95f,.50f),P(.15f,.31f,.22f)),Ball(p,P(.17f,.86f,-.60f),P(.16f,.29f,.27f)),
                Rod(p,P(0,1.08f,.66f),P(0,1.17f,.96f),.225f,.19f),Ball(p,P(0,1.19f,1.04f),P(.265f,.225f,.23f)),Ball(p,P(.15f,1.12f,1.10f),P(.12f,.13f,.13f)));
            d=Join(d,Ball(p,P(.062f,1.095f,1.30f),P(.105f,.085f,.125f)),.05f);                 // muzzle
            d=Join(d,Rod(p,P(0,1.27f,1.16f),P(0,1.165f,1.40f),.085f,.055f),.045f);              // nose bridge
            d=Join(d,Ball(p,P(0,.985f,1.24f),P(.115f,.06f,.14f)),.03f);                         // jaw
            d=Join(d,Rod(p,P(.045f,1.285f,1.25f),P(.17f,1.335f,1.15f),.045f,.035f),.035f);          // brow
            d=Carve(d,Ball(p,P(.105f,1.245f,1.255f),P(.042f,.028f,.04f)),.02f);
            return Carve(d,Slab(w,P(0,1.03f,1.38f),P(.14f,.022f,.17f),.01f),.018f);
        }
        b.Clay(Body,P(-.5f,.45f,-1.05f),P(.5f,1.55f,1.5f),.026f,fur,(p,n,c)=>
        {
            c=Coat(p,n,c); if(p.Z>.92f){ float x=Abs(p.X); c=c.Lerp(Hex(0xf2e6cc),.9f*Smooth(1.15f,1.08f,p.Y)*Smooth(1.05f,1.2f,p.Z)).Lerp(Hex(0xf2e6cc),.8f*Bell(x-.115f,.03f)*Bell(p.Y-1.305f,.022f)); c=c.Lerp(Hex(0x23130c),.9f*Smooth(.4f,.7f,Sin(p.Y*52))*Smooth(1.34f,1.40f,p.Y)*Smooth(.11f,.04f,x)); if(p.Z>1.385f && p.Y>1.14f && x<.05f) c=Hex(0x5a2624); c=c.Lerp(Hex(0x3a1412),Smooth(.03f,.012f,Abs(p.Y-1.03f))*Smooth(1.18f,1.26f,p.Z)*Smooth(.16f,.12f,x)); }
            return c;
        });
        foreach(int s in new[]{-1,1})
        {
            Eye(b,P(s*.115f,1.245f,1.272f),P(s*.42f,.12f,.9f).Normalized(),.024f,Green,dark);
            b.Sweep(new[]{P(s*.082f,1.06f,1.37f),P(s*.088f,.97f,1.39f),P(s*.078f,.85f,1.36f)},new[]{.024f,.022f,.001f},Tusk,10,1,null,10);
            b.Sweep(new[]{P(s*.055f,1.0f,1.34f),P(s*.06f,1.075f,1.36f)},new[]{.014f,.001f},Tusk,8);
            b.Sweep(new[]{P(s*.17f,1.34f,1.0f),P(s*.215f,1.43f,.98f),P(s*.235f,1.48f,.95f)},new[]{.062f,.058f,.018f},dark,12,.4f,Z,9); b.Sweep(new[]{P(s*.175f,1.35f,1.03f),P(s*.21f,1.43f,1.01f)},new[]{.036f,.02f},ruff,8,.3f,Z,6);
            for(int k=0;k<9;k++){ float t=k/8f; Tuft(b,P(s*(.245f-.09f*t),1.22f-.21f*t,1.03f-.02f*t),P(s*(.7f-.3f*t),-.5f-.3f*t,-.55f).Normalized(),P(s*.1f,-.7f,-.7f).Normalized(),.13f,.030f,k%3==1?dark:k%3==0?fur:ruff); }
            for(int k=0;k<3;k++) b.Sweep(new[]{P(s*.14f,1.085f+.015f*k,1.37f),P(s*.26f,1.09f+.05f*k,1.38f),P(s*.33f,1.05f+.08f*k,1.30f)},new[]{.004f,.0035f,.001f},claw,5,1,null,6);
        }
        Collar(b,P(0,1.10f,.76f),Turn(X,1.18f),.245f,.265f,9); for(int i=0;i<4;i++) b.Lathe(new[]{(-.03f,.012f,.026f),(0,.02f,.036f),(.03f,.012f,.026f)},Iron,10,2,P(0,.80f-.062f*i,.90f-.012f*i),i%2==0?Basis.Identity:Turn(Y,PI/2));
        var tail=Enumerable.Range(0,9).Select(i=>{ float t=i/8f; return P(.10f*Sin(t*5),1.05f-.30f*Sin(t*2.6f)+.42f*t*t,-.82f-.86f*t); }).ToArray();
        for(int i=0;i<8;i++) b.Sweep(new[]{tail[i],tail[i].Lerp(tail[i+1],.5f),tail[i+1]},new[]{.055f-.002f*i,.057f-.002f*i,.053f-.002f*i},i%2==1||i==7?dark:fur,10);
        b.Dome(tail[8],tail[8]-tail[7],.045f,dark,1.6f,10);
        var r=new Dictionary<string,Sculpt>{["Body"]=b};
        for(int i=0;i<4;i++)
        {
            bool front=i is 0 or 2; float k=front?.02f:-.09f; var m=new Sculpt(); r["Leg"+i]=m;
            m.Clay(p=>Many(.045f,Rod(p,P(0,.14f,0),P(0,-.22f,front?-.02f:.05f),front?.13f:.15f,.082f),Rod(p,P(0,-.22f,front?-.02f:.05f),P(0,-.52f,k),.072f,.055f),Rod(p,P(0,-.52f,k),P(0,-.59f,.04f),.058f,.07f),Ball(p,P(.035f,-.60f,.10f),P(.055f,.05f,.085f)),Ball(p,P(-.035f,-.60f,.10f),P(.055f,.05f,.085f))),
                P(-.22f,-.67f,-.26f),P(.22f,.34f,.26f),.024f,fur,(p,n,c)=>c.Lerp(Hex(0xf0e2c4),.85f*Smooth(-.5f,-.58f,p.Y)).Lerp(Hex(0x23130c),.9f*Smooth(.35f,.7f,Sin(p.Y*38+2*p.Z))*Smooth(-.55f,-.45f,p.Y)));
            for(int c=-1;c<=2;c++) m.Sweep(new[]{P((c-.5f)*.036f,-.60f,.165f),P((c-.5f)*.04f,-.605f,.205f),P((c-.5f)*.042f,-.645f,.225f)},new[]{.012f,.011f,.001f},claw,7);
        }
        return r;
    }

    static Dictionary<string,Sculpt> Giant()
    {
        var b=new Sculpt(); var flesh=new Mat(0x74825a,0,.16f); var hair=new Mat(0x2a211c,0,.15f,0,5,0,0x4a3a2c);
        float Body(V w)
        {
            V p=Flip(w);
            float d=Many(.17f,Ball(p,P(0,1.68f,.10f),P(.62f,.54f,.50f)),Ball(p,P(0,2.18f,-.02f),P(.70f,.45f,.40f)),Ball(p,P(.30f,2.22f,.24f),P(.33f,.23f,.17f)),Ball(p,P(.68f,2.43f,-.02f),P(.30f,.29f,.29f)),Ball(p,P(.27f,2.56f,-.08f),P(.36f,.17f,.21f)),Ball(p,P(.28f,1.34f,-.04f),P(.32f,.25f,.35f)));
            float head=Many(.07f,Ball(p,P(0,2.92f,.10f),P(.265f,.29f,.28f)),Ball(p,P(0,2.72f,.24f),P(.25f,.17f,.21f)),Rod(p,P(0,2.64f,.32f),P(.13f,2.66f,.30f),.10f,.09f));
            d=Join(d,Rod(p,P(0,2.48f,.02f),P(0,2.78f,.10f),.27f,.24f),.09f); d=Join(d,head,.05f);
            d=Join(d,Rod(p,P(0,3.0f,.345f),P(.19f,3.02f,.26f),.058f,.045f),.045f); d=Join(d,Many(.03f,Rod(p,P(0,2.98f,.34f),P(0,2.86f,.43f),.045f,.065f),Ball(p,P(.055f,2.845f,.40f),P(.045f,.035f,.045f))),.03f);
            d=Join(d,Ball(p,P(.17f,2.83f,.29f),P(.075f,.06f,.06f)),.04f); d=Carve(d,Ball(p,P(.108f,2.935f,.37f),P(.055f,.035f,.05f)),.025f);
            d=Carve(d,Rod(p,P(0,2.725f,.47f),P(.16f,2.71f,.38f),.016f,.01f),.025f); d=Join(d,Rod(p,P(0,2.685f,.445f),P(.13f,2.68f,.375f),.032f,.02f),.02f);
            d=Carve(d,Ball(p,P(0,1.60f,.62f),P(.04f,.05f,.04f)),.03f); d=Carve(d,Rod(p,P(0,2.36f,.42f),P(0,2.02f,.44f),.014f,.02f),.06f);
            return d;
        }
        b.Clay(Body,P(-1.15f,1.05f,-.62f),P(1.15f,3.35f,.75f),.036f,flesh,(p,n,c)=>
        {
            float x=Abs(p.X); c=c.Lerp(Hex(0xb3a878),.62f*Bell(p.X,.42f)*Bell(p.Y-1.66f,.42f)*Smooth(.2f,.55f,p.Z)).Lerp(Hex(0x4a5a44),.6f*Smooth(-.05f,-.35f,p.Z)).Lerp(Hex(0x55653f),.5f*Smooth(2.5f,2.8f,p.Y)*Smooth(.3f,0,p.Z));
            c=c.Lerp(Hex(0x9a5a50),.55f*Bell(x,.075f)*Bell(p.Y-2.85f,.05f)*Smooth(.36f,.42f,p.Z)).Lerp(Hex(0x7a3a38),.7f*Bell(p.Y-2.70f,.03f)*Smooth(.36f,.42f,p.Z)*Smooth(.17f,.10f,x)).Lerp(Hex(0x35402c),.6f*Bell(x-.108f,.05f)*Bell(p.Y-2.935f,.04f)*Smooth(.25f,.32f,p.Z));
            // Red war paint: a hand on the chest and bars over the eye.
            float paint=Smooth(.04f,.02f,Abs(p.X-.12f))*Smooth(2.62f,2.7f,p.Y)*Smooth(.2f,.3f,p.Z); V h=p-P(-.32f,2.2f,0); float hand=Smooth(.12f,.09f,new Vector2(h.X,h.Y).Length()); for(int i=0;i<5;i++){ float a=(i-2)*.36f; Vector2 e=new Vector2(Sin(a),Cos(a)),q=new(h.X,h.Y); float t=Math.Clamp(q.Dot(e),0,.25f); hand=Max(hand,Smooth(.034f,.02f,(q-e*t).Length())); }
            return c.Lerp(Hex(0x8e1f18),.85f*Max(paint,hand*Smooth(.2f,.3f,p.Z)));
        });
        foreach(int s in new[]{-1,1})
        {
            Eye(b,P(s*.108f,2.935f,.355f),P(s*.2f,.02f,1).Normalized(),.031f,Red,new(0x4c5a3c,0,.15f));
            b.Sweep(new[]{P(s*.115f,2.66f,.42f),P(s*.15f,2.72f,.49f),P(s*.165f,2.90f,.47f)},new[]{.034f,.032f,.001f},Tusk,11,1,null,11);
            b.Sweep(new[]{P(s*.20f,3.08f,.08f),P(s*.42f,3.16f,.06f),P(s*.55f,3.36f,.14f),P(s*.50f,3.56f,.28f)},new[]{.085f,.075f,.048f,.001f},Tusk,14,1,null,20); for(int k=0;k<3;k++) b.Lathe(new[]{(-.016f,.078f-.006f*k),(0,.094f-.007f*k),(.016f,.078f-.006f*k)},k==1?Brass:Hoof,14,P(s*(.27f+.075f*k),3.103f+.026f*k,.072f),Turn(Z,-s*1.3f));
            b.Sweep(new[]{P(s*.25f,2.94f,.08f),P(s*.40f,2.97f,.02f),P(s*.50f,2.92f,-.05f)},new[]{.05f,.062f,.003f},flesh,10,.4f,Z,9); b.Lathe(new[]{(-.012f,.03f),(0,.038f),(.012f,.03f)},Brass,12,P(s*.42f,2.90f,0),Turn(X,PI/2));
            b.Dome(P(s*.33f,2.13f,.40f),P(s*.2f,-.1f,1),.036f,new(0x7a4a42),.35f,10);
        }
        for(int i=0;i<26;i++){ float a=i*2.4f,k=Sqrt(i/26f); V d=P(Sin(a)*k*.9f,Sqrt(1-k*k*.8f),Cos(a)*k*.7f-.25f).Normalized(); Tuft(b,P(0,2.93f,.08f)+d*P(.25f,.27f,.26f),d,P(d.X*.3f,-.7f,-.7f).Normalized(),.30f*Rand(.8f,1.2f),.045f,hair); }
        // One shoulder in riveted plate, hung on a hide strap across the chest.
        V sc=P(.72f,2.46f,-.02f); for(int q=2;q>=0;q--){ int k=q; b.Shell((u,v)=>{ float a=u*Tau,e=Mix(k==0?.02f:.8f,1.5f,v); return sc+Turn(Z,-.55f)*(P(Sin(a)*Sin(e)*.38f,.36f*Cos(e)-.09f*k,Cos(a)*Sin(e)*.40f)*(1-.03f*k)); },30,8,.028f,k==1?Rust:Iron,sc,true,"v1",.05f,.02f,Brass); }
        for(int i=0;i<3;i++) b.Lathe(new[]{(0f,.06f),(.05f,.055f),(.30f,.001f)},Tusk,11,sc+Turn(Z,-.55f)*P((i-1)*.15f,.33f,(i-1)*.05f),Turn(Z,-.55f-(i-1)*.35f));
        var strap=Enumerable.Range(0,15).Select(i=>{ float t=i/14f; V o=P(Mix(.62f,-.62f,t),Mix(2.62f,1.45f,t),0),d=P(0,0,1); float z=.9f; for(int k=0;k<40;k++) z-=Body(P(o.X,o.Y,z))*.7f; return P(o.X,o.Y,Max(z,.05f)+.02f); }).ToArray(); b.Ribbon(strap,strap.Select(p=>P(p.X*.5f,0,1).Normalized()).ToArray(),.13f,.03f,Strap); for(int i=2;i<13;i+=2) b.Dome(strap[i]+Z*.03f,Z,.028f,Brass,.6f,9);
        b.Lathe(new[]{(-.09f,.60f,.47f),(-.08f,.65f,.52f),(.08f,.66f,.54f),(.09f,.61f,.49f)},Strap,36,2.2f,P(0,1.30f,.05f)); b.Lathe(new[]{(0f,.17f),(.03f,.16f),(.05f,.10f),(.07f,.001f)},Iron,18,P(0,1.30f,.57f),Turn(X,PI/2));
        foreach(int s in new[]{-1,1})
        {
            // Trophies on the belt.
            V k=P(s*.36f,1.17f,.52f); b.Clay(p=>{ V q=Flip(p-k); float d=Join(Ball(q,P(0,.03f,0),P(.085f,.095f,.10f)),Slab(q,P(0,-.075f,.03f),P(.05f,.045f,.05f),.02f),.03f); d=Carve(d,Ball(q,P(.036f,.0f,.095f),P(.026f,.026f,.03f)),.008f); return Carve(d,Ball(q,P(0,-.045f,.095f),P(.012f,.02f,.03f)),.006f); },k-V.One*.17f,k+V.One*.17f,.013f,Skull,(p,n,c)=>{ V q=Flip(p-k); return c.Lerp(Hex(0x1c120e),Bell((q-P(.036f,0,.09f)).Length(),.028f)); });
        }
        for(int layer=0;layer<2;layer++) for(int i=0;i<13;i++){ float a=(i+.5f*layer)*Tau/13; V d=P(Sin(a),0,Cos(a)); float len=Rand(.36f,.52f)-.08f*layer; b.Sweep(new[]{P(d.X*.60f,1.27f,d.Z*.47f+.05f),P(d.X*.70f,1.27f-len*.5f,d.Z*.57f+.05f),P(d.X*.71f,1.27f-len,d.Z*.59f+.05f)},new[]{.10f,.13f,.02f},Pelt,8,.28f,d,6,2,.2f); }
        var r=new Dictionary<string,Sculpt>{["Body"]=b};
        for(int i=0;i<2;i++)
        {
            int s=i*2-1; var m=new Sculpt(); r["Leg"+i]=m;
            m.Clay(p=>{ float d=Many(.08f,Rod(p,P(0,.05f,0),P(s*.03f,-.55f,.06f),.30f,.20f),Rod(p,P(s*.03f,-.55f,.05f),P(s*.03f,-1.12f,0),.20f,.13f),Ball(p,P(s*.03f,-.80f,-.07f),P(.17f,.24f,.17f)),Ball(p,P(s*.03f,-.57f,.17f),P(.12f,.13f,.10f)),Rod(p,P(s*.03f,-1.18f,-.05f),P(s*.05f,-1.22f,.28f),.13f,.105f)); for(int t=-1;t<=2;t++) d=Join(d,Ball(p,P(s*.05f+(t-.5f)*.085f,-1.235f,.38f),P(.05f,.055f,.08f)),.025f); return d; },
                P(-.42f,-1.36f,-.42f),P(.42f,.4f,.56f),.034f,flesh,(p,n,c)=>c.Lerp(Hex(0x4c5c42),.5f*Smooth(0,-.3f,p.Z)).Lerp(Hex(0x4a4334),.55f*Smooth(-1.05f,-1.25f,p.Y)));
            for(int t=-1;t<=2;t++) m.Dome(P(s*.05f+(t-.5f)*.085f,-1.225f,.445f),P(0,.4f,1),.03f,Hoof,.6f,8);
            for(int k=0;k<4;k++) m.Lathe(new[]{(-.05f,.165f-.004f*k),(0,.185f-.004f*k),(.05f,.165f-.004f*k)},Strap,20,P(s*.03f,-.82f-.085f*k,-.015f),Turn(P(1,0,.4f),.12f*(k%2==0?1:-1))); m.Lathe(new[]{(-.04f,.18f),(0,.215f),(.04f,.18f)},Pelt,18,P(s*.03f,-.74f,-.01f));
        }
        for(int i=0;i<2;i++)
        {
            int s=i*2-1; var m=new Sculpt(); r["Arm"+i]=m; V palm=P(0,-1.2f,.06f);
            m.Clay(p=>{ float d=Many(.07f,Rod(p,P(-s*.05f,.03f,0),P(0,-.56f,-.03f),.24f,.155f),Ball(p,P(0,-.28f,.07f),P(.19f,.24f,.17f)),Rod(p,P(0,-.56f,-.03f),P(0,-.96f,.04f),.185f,.112f)); return d; },
                P(-.36f,-1.5f,-.32f),P(.36f,.36f,.38f),.032f,flesh,(p,n,c)=>c.Lerp(Hex(0x4c5c42),.45f*Smooth(0,-.2f,p.Z)).Lerp(Hex(0x9a8c62),.4f*Smooth(-1.0f,-1.15f,p.Y)));
            m.Lathe(new[]{(-.17f,.15f),(-.165f,.175f),(.15f,.215f),(.16f,.19f)},Strap,24,P(0,-.80f,0)); foreach(float y in new[]{-.95f,-.66f}) m.Lathe(new[]{(-.022f,.19f),(0,.225f),(.022f,.19f)},Iron,24,P(0,y,0)); for(int k=0;k<6;k++){ float a=k*Tau/6; m.Lathe(new[]{(0f,.034f),(.10f,.001f)},Iron,8,P(Sin(a)*.19f,-.80f,Cos(a)*.19f),Aim(P(Sin(a),0,Cos(a)))); }
            // The same hands as everybody else's, a good deal bigger: one round the club, one hanging open.
            var hand=new Sculpt(); Func<V,Color,Color> grime=(n,c)=>c.Lerp(Hex(0x8a8258),.30f);
            if(s>0) HeroHands.Fist(hand,s,flesh,Hoof,2.15f,1.12f,grime); else HeroHands.Open(hand,s,flesh,Hoof,2.15f,1.12f,grime,.85f,.5f);
            m.Take(hand,new Basis(X,Z,-Y),palm);
            if(s<0) continue;
            // The club: a torn-up trunk, bound in iron, with a grave's worth of spikes. It turns on its own in the fist.
            r["Club"]=m=new Sculpt();
            var path=new[]{P(0,-1.2f,-.45f),P(0,-1.2f,.1f),P(0,-1.21f,.7f),P(.02f,-1.19f,1.15f),P(.03f,-1.17f,1.55f)}; m.Sweep(path,new[]{.075f,.082f,.13f,.235f,.20f},Wood,18,1,null,24,2.2f,.12f);
            for(int k=0;k<7;k++){ float t=Rand(.1f,1),a=k*2.4f; V o=P(Sin(a)*.15f,-1.2f+Cos(a)*.15f,.65f+t*.75f); m.Dome(o,P(Sin(a),Cos(a),0),.07f,Wood,.5f,9); }
            foreach(var(z,q) in new[]{(.78f,.165f),(1.08f,.245f),(1.40f,.235f)}) m.Lathe(new[]{(-.05f,q-.01f),(-.045f,q+.018f),(.045f,q+.018f),(.05f,q-.01f)},Iron,24,P(.015f,-1.195f,z),Turn(X,PI/2));
            for(int ring=0;ring<2;ring++) for(int k=0;k<7;k++){ float a=(k+.5f*ring)*Tau/7; V d=P(Sin(a),Cos(a),0); m.Lathe(new[]{(0f,.045f),(.04f,.04f),(.22f,.001f)},ring==0?Iron:Tusk,9,P(.02f,-1.19f,1.08f+.32f*ring)+d*.235f,Aim((d+Z*.15f).Normalized())); }
            for(int k=0;k<5;k++) m.Lathe(new[]{(-.028f,.083f),(0,.096f),(.028f,.083f)},Strap,14,P(0,-1.2f,-.36f+.05f*k),Turn(X,PI/2)*Turn(Z,.15f));
            m.Shift(P(0,1.2f,-.06f));
        }
        return r;
    }
}

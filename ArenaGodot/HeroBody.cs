using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// Flesh and garment pieces for the whole roster. A body is one shape (man,
// woman, bones) in one outfit (HeroOutfits.cs). Skin and cloth are painted grey
// and tinted in the shader, so every species in an outfit shares its meshes.
public sealed partial class HeroBody
{
    static readonly Mat Iron=new(0x5d5f6b,1,.5f,0,3,0x43434f), Steel=new(0x7f8896,1,.6f,0,3,0x636a7c), Dark=new(0x454553,1,.45f,0,3,0x33333f),
        Bronze=new(0xb27a34,1,.65f,0,3,0x8a5626,0xd09a48), Brass=new(0xc98a34,1,.7f,0,0,0,0xe3ab4e), Gold=new(0xdb9c36,1,.8f,0,0,0,0xf0bd58), Rust=new(0x8a5330,1,.4f,0,3),
        Leather=new(0x5b3423,0,.25f,0,2), Strap=new(0x7b4a2b,0,.3f,0,2), Hide=new(0x3b2a28,0,.28f,0,2), Trouser=new(0x54433a,0,.08f,0,1,0x3a2c2b),
        Linen=new(0xb9a687,0,.06f,0,1,0x86725c), Jute=new(0x9a8252,0,.05f,0,1,0x6d5a3a,0xb09a66), Patch=new(0x75603c,0,.05f,0,1), Rope=new(0xa98f58,0,.08f,0,2),
        Rag=new(0x77674e,0,.05f,0,1,0x4e4234,0x8d7c60), Black=new(0x1b161e), Fur=new(0x7c6a5b,0,.05f,0,0,0x463832,0xb09a86), Bone=new(0xe2d3ac,0,.4f,0,0,0xa98a5c,0xf3e9cd),
        Gem=new(0xffb63e,0,.9f,.8f), Rune=new(0xff6a22,0,.3f,1), Mail=new(0x403f4e,.6f,.3f,0,2);
    static readonly Mat Skin=new(0x808080,0,.3f,0,0,0,0,1), Nail=new(0x5e564e,0,.5f,0,0,0,0,1),
        Cloth=new(0x808080,0,.08f,0,1,0x454049,0x98928c,2), Deep=new(0x58535c,0,.08f,0,1,0x35313a,0x6c6668,2);

    public const char Man='M',Woman='F',Bones='B';
    readonly bool fem,bone; readonly float g;
    readonly Dictionary<string,Sculpt> parts=new();
    HeroBody(char s){ fem=s==Woman; bone=s==Bones; g=fem?.88f:1; }

    static readonly int[] Sides={-1,1};
    static string Side(int s)=>s<0?"R":"L";
    Sculpt At(string n)=>parts[n];
    static Color Tone(V n,Color c)=>c.Lerp(Hex(0xa89c86),.42f*Smooth(.1f,1,n.Y*.6f+n.Z*.5f)).Lerp(Hex(0x4c4050),.45f*Smooth(.1f,.9f,-n.Y));

    // ---- flesh ------------------------------------------------------------
    float Trunk(V p)
    {
        V q=P(Abs(p.X),p.Y,p.Z); float d;
        if(fem)
        {
            d=Slab(p,P(0,.08f,0),P(.125f,.2f,.088f),.085f);
            d=Join(d,Ball(p,P(0,-.06f,-.005f),P(.185f,.12f,.135f)),.07f);
            d=Join(d,Ball(p,P(0,.37f,-.005f),P(.2f,.17f,.128f)),.07f);
            d=Join(d,Ball(p,P(0,.36f,.075f),P(.155f,.075f,.082f)),.045f);
            d=Join(d,Rod(q,P(.21f,.49f,-.01f),P(.04f,.6f,-.012f),.05f,.062f),.05f);
            return Join(d,Rod(p,P(0,.52f,0),P(0,.76f,.04f),.075f,.066f),.04f);
        }
        d=Slab(p,P(0,.1f,0),P(.172f,.2f,.118f),.1f);
        d=Join(d,Ball(p,P(0,.395f,-.012f),P(.27f,.185f,.165f)),.08f);
        d=Join(d,Ball(q,P(.205f,.32f,-.04f),P(.082f,.17f,.105f)),.05f);
        d=Join(d,Rod(q,P(.22f,.515f,-.02f),P(.045f,.66f,-.018f),.062f,.074f),.05f);
        d=Join(d,Rod(p,P(0,.54f,0),P(0,.76f,.045f),.1f,.088f),.04f);
        d=Join(d,Ball(q,P(.108f,.425f,.092f),P(.128f,.085f,.07f)),.016f);
        for(int i=0;i<3;i++) d=Join(d,Ball(q,P(.05f,.085f+i*.08f,.108f+.007f*i),P(.05f,.043f,.04f)),.011f);
        for(int i=0;i<3;i++) d=Join(d,Rod(q,P(.128f+.01f*i,.13f+.07f*i,.09f),P(.182f+.01f*i,.17f+.07f*i,.015f),.03f,.032f),.014f);
        d=Carve(d,Rod(p,P(0,.51f,.18f),P(0,.34f,.19f),.005f,.009f),.02f);
        return Carve(d,Rod(p,P(0,-.1f,-.145f),P(0,.5f,-.185f),.009f,.011f),.028f);
    }
    V On(V from,V dir)
    {
        // A ray that misses the body settles where it passed closest.
        float t=0,best=0,near=9; for(int i=0;i<60 && t<1.5f;i++){ float d=Trunk(from+dir*t); if(d<near){ near=d; best=t; } if(d<.002f) break; t+=d*.7f; }
        return from+dir*best;
    }
    /// <summary>Point on the torso at height y and angle a, lifted by `up`.</summary>
    V Hug(float a,float y,float up=0){ V d=P(Sin(a),0,Cos(a)); return On(d*.5f+Y*y,-d)+d*up; }

    void TrunkSkin(float lo=-.12f,float hi=.76f)
    {
        var m=At("Chest");
        if(bone){ Ribs(m); return; }
        m.Clay(Trunk,P(-.36f,lo,-.24f),P(.36f,hi,.24f),.0105f,Skin,(p,n,c)=>Tone(n,c));
    }
    static void Ribs(Sculpt m)
    {
        for(int i=0;i<13;i++) m.Lathe(new[]{(-.024f,.03f),(-.012f,.046f),(.012f,.046f),(.024f,.03f)},Skin,9,P(0,-.05f+i*.062f,-.055f+.03f*Smooth(.55f,.75f,-.05f+i*.062f)));
        for(int i=0;i<7;i++)
        {
            float y=.2f+i*.052f,w=Curve(i,(0,.155f),(3,.205f),(6,.13f)),z=Curve(i,(0,.12f),(3,.145f),(6,.09f));
            foreach(int s in Sides)
                m.Sweep(new[]{P(s*.03f,y+.03f,-.06f),P(s*w*.8f,y+.03f,-.09f),P(s*w,y,.01f),P(s*w*.72f,y-.035f,z*.8f),P(s*.03f,y-.02f+.01f*i,z)},new[]{.014f,.019f,.019f,.017f,.013f},Skin,7,.7f,Y,14);
        }
        m.Block(P(.05f,.26f,.026f),Skin,P(0,.39f,.135f),Turn(X,-.1f),.01f);
        foreach(int s in Sides)
        {
            m.Sweep(new[]{P(s*.02f,.52f,.12f),P(s*.14f,.545f,.09f),P(s*.27f,.5f,.0f)},new[]{.018f,.016f,.024f},Skin,8,1,null,8);
            m.Shell((u,v)=>P(s*(.08f+.15f*u*(1-.4f*v)),.5f-.22f*v,-.125f-.02f*Sin(u*3)),8,8,.014f,Skin,P(0,.4f,0));
        }
    }
    void Neck()
    {
        if(bone){ var m=At("Chest"); for(int i=0;i<4;i++) m.Lathe(new[]{(-.02f,.03f),(-.01f,.042f),(.01f,.042f),(.02f,.03f)},Skin,9,P(0,.57f+i*.05f,-.01f+.01f*i)); return; }
        At("Chest").Clay(p=>Join(fem?Rod(p,P(0,.48f,0),P(0,.76f,.04f),.078f,.066f):Rod(p,P(0,.48f,0),P(0,.76f,.045f),.102f,.09f),
            Rod(P(Abs(p.X),p.Y,p.Z),P(.2f,.47f,-.01f),P(.03f,.62f,-.012f),.05f,.065f),.05f),P(-.28f,.44f,-.15f),P(.28f,.78f,.17f),.011f,Skin,(p,n,c)=>Tone(n,c));
    }
    void ArmSkin(int s,float lo=-.48f)
    {
        var m=At(Side(s)+"Arm");
        if(bone){ m.Sweep(new[]{P(0,.02f,0),P(0,-.06f,0),P(0,-.33f,0),P(0,-.41f,0)},new[]{.052f,.029f,.026f,.044f},Skin,10,1,null,14); return; }
        m.Clay(p=>
        {
            float d=Rod(p,V.Zero,P(0,-.4f,0),.074f*g,.061f*g);
            d=Join(d,Ball(p,P(s*.01f,-.045f,0),P(.106f,.135f,.112f)*g),.02f);
            if(!fem) d=Join(d,Ball(p,P(-s*.005f,-.21f,.04f),P(.066f,.105f,.062f)),.014f);
            return Join(d,Ball(p,P(s*.01f,-.2f,-.04f),P(.066f,.13f,.058f)*g),.014f);
        },P(-.145f,lo,-.14f),P(.145f,.13f,.14f),.0105f,Skin,(p,n,c)=>Tone(n,c));
    }
    void ForearmSkin(int s)
    {
        var m=At(Side(s)+"Bracer");
        if(bone){ foreach(int k in Sides) m.Sweep(new[]{P(k*.018f,.01f,0),P(k*.026f,-.16f,0),P(k*.018f,-.38f,0)},new[]{.034f,.018f,.026f},Skin,8,1,null,10); return; }
        m.Clay(p=>
        {
            float d=Join(Rod(p,V.Zero,P(0,-.38f,0),.066f*g,.05f*g),Ball(p,P(0,.005f,-.012f),P(.066f,.07f,.07f)*g),.03f);
            d=Join(d,Ball(p,P(s*.024f,-.1f,.016f),P(.063f,.11f,.066f)*g),.014f);
            return Join(d,Ball(p,P(-s*.022f,-.11f,-.014f),P(.06f,.115f,.064f)*g),.014f);
        },P(-.115f,-.45f,-.115f),P(.115f,.1f,.115f),.0105f,Skin,(p,n,c)=>Tone(n,c));
    }
    void Hand(int s,Mat mat)
    {
        var m=At(Side(s)+"Fist"); float k=fem?.9f:1;
        if(bone && mat==Skin)
        {
            for(int i=0;i<4;i++)
            {
                float y=(i-1.5f)*.04f; float A(float t)=>-s*(Mix(-.4f,4.4f,t)+.4f);
                m.Sweep(Trace(12,t=>P(Sin(A(t))*.062f,y,Cos(A(t))*.062f)),new[]{.017f,.012f},Skin,6,1,Y);
                foreach(float t in new[]{.2f,.5f,.8f}) m.Dome(P(Sin(A(t))*.068f,y,Cos(A(t))*.068f),P(Sin(A(t)),0,Cos(A(t))),.017f,Skin,.6f,7);
            }
            m.Sweep(new[]{P(s*.05f,-.07f,-.04f),P(s*.09f,-.05f,.03f),P(s*.02f,0,.1f)},new[]{.018f,.014f},Skin,7,1,null,7);
            m.Block(P(.05f,.14f,.05f),Skin,P(s*.04f,0,-.055f),null,.014f); return;
        }
        // One solid hand: four fingers curled round the haft, thumb across them.
        m.Clay(raw=>
        {
            V p=raw/k; float a=Atan2(p.X*-s,p.Z),len=Sqrt(p.X*p.X+p.Z*p.Z),d=1;
            for(int i=0;i<4;i++)
            {
                float y=(i-1.5f)*.044f,r=.062f+.004f*(1-Abs(i-1.5f))+.013f*Pow(Abs(Cos(a*1.5f+.4f)),5);
                d=Join(d,P((len-r)*1.1f,p.Y-y,0).Length()-.0245f,.012f);
            }
            d=Join(d,Slab(p,P(s*.03f,0,-.044f),P(.066f,.094f,.054f),.04f),.02f);
            d=Join(d,Rod(p,P(s*.066f,-.044f,-.018f),P(s*.088f,-.048f,.044f),.035f,.031f),.015f);
            return k*Join(d,Rod(p,P(s*.088f,-.048f,.044f),P(s*.026f,0,.106f),.029f,.024f),.01f);
        },P(-.15f,-.13f,-.14f),P(.15f,.13f,.155f),.0075f,mat,mat==Skin?(p,n,c)=>Tone(n,c).Lerp(Hex(0x5c4a50),.4f*Pow(Abs(Sin(p.Y*PI/.044f/k)),6)):null);
        if(mat==Skin) m.Dome(P(s*.021f,.004f,.124f)*k,P(-s*.2f,.1f,1),.014f*k,Nail,.5f,8);
    }
    void Hands(Mat mat){ foreach(int s in Sides) Hand(s,mat); }
    void ThighSkin(int s)
    {
        var m=At(Side(s)+"Thigh");
        if(bone){ m.Sweep(new[]{P(0,.02f,0),P(0,-.07f,0),P(0,-.34f,0),P(0,-.42f,0)},new[]{.062f,.034f,.031f,.058f},Skin,10,1,null,14); return; }
        m.Clay(p=>
        {
            float d=Rod(p,V.Zero,P(0,-.41f,0),.112f*g,.072f*g);
            d=Join(d,Ball(p,P(s*.012f,-.15f,.03f),P(.102f,.2f,.1f)*g),.025f);
            return Join(d,Ball(p,P(-s*.012f,-.32f,.035f),P(.06f,.085f,.06f)*g),.02f);
        },P(-.17f,-.49f,-.16f),P(.17f,.12f,.17f),.0125f,Skin,(p,n,c)=>Tone(n,c));
    }
    void ShinSkin(int s)
    {
        var m=At(Side(s)+"Shin");
        if(bone)
        {
            m.Sweep(new[]{P(0,.02f,.01f),P(0,-.06f,.01f),P(0,-.36f,0),P(0,-.42f,0)},new[]{.056f,.03f,.024f,.04f},Skin,9,1,null,14); m.Dome(P(0,0,.05f),Z,.042f,Skin,.6f,9);
            m.Sweep(new[]{P(s*.035f,-.03f,-.02f),P(s*.03f,-.4f,-.012f)},new[]{.013f,.013f},Skin,6); return;
        }
        m.Clay(p=>
        {
            float d=Rod(p,V.Zero,P(0,-.41f,0),.076f*g,.05f*g);
            d=Join(d,Ball(p,P(0,-.12f,-.035f),P(.078f,.13f,.074f)*g),.025f);
            return Join(d,Ball(p,P(0,.0f,.035f),P(.056f,.06f,.05f)*g),.02f);
        },P(-.13f,-.48f,-.14f),P(.13f,.11f,.13f),.0115f,Skin,(p,n,c)=>Tone(n,c));
    }
    void BareFeet()
    {
        foreach(int s in Sides)
        {
            var m=At(Side(s)+"Boot"); float k=fem?.86f:.98f;
            if(bone)
            {
                m.Block(P(.07f,.07f,.09f),Skin,P(0,-.06f,-.05f),null,.02f);
                for(int i=0;i<5;i++) m.Sweep(new[]{P((i-2)*.012f,-.02f,-.01f),P((i-2)*.024f,-.055f,.1f),P((i-2)*.03f,-.09f,.21f-.008f*Abs(i-2))},new[]{.02f,.014f,.011f},Skin,6,1,null,7);
                continue;
            }
            m.Clay(raw=>
            {
                V p=raw/k; float d=Rod(p,P(0,.09f,-.02f),P(0,-.04f,-.02f),.056f,.054f);
                d=Join(d,Ball(p,P(0,-.075f,-.055f),P(.05f,.045f,.058f)),.03f);
                d=Join(d,Rod(p,P(0,-.02f,.02f),P(s*.008f,-.078f,.16f),.05f,.036f),.035f);
                d=Join(d,Slab(p,P(s*.006f,-.092f,.12f),P(.062f,.022f,.066f),.02f),.03f);
                for(int i=0;i<5;i++) d=Join(d,Ball(p,P(s*(-.045f+i*.024f),-.09f,.205f-.009f*i),P(i==0?.02f:.014f,.017f,.03f)),.006f);
                return Max(d,-.11f/k-p.Y)*k;
            },P(-.12f,-.125f,-.14f),P(.12f,.16f,.25f),.0088f,Skin,(p,n,c)=>Tone(n,c));
        }
    }

    // ---- garments ---------------------------------------------------------
    /// <summary>A garment that hugs the torso between two heights.</summary>
    V Coat(float u,float v,float y0,float y1,float off,float fold)
    {
        float a=u*Tau,y=Mix(y0,y1,v); V p=Hug(a,Min(y,.56f),off),d=P(Sin(a),0,Cos(a));
        p.Y=y; if(y>.53f) p-=d*Min(1.6f*(y-.53f),.12f);
        return p+d*(fold*(Sin(a*7+v*5)*.6f+Sin(a*13-v*9)*.4f));
    }
    void Vest(Mat mat,float y0=-.08f,float y1=.56f,float off=.012f,float fold=.004f,string trims="v0 v1",Mat edge=null,float tw=.02f)
        =>At("Chest").Shell((u,v)=>Coat(u,v,y0,y1,off,fold),44,20,.01f,mat,P(0,.3f,0),true,trims,tw,.009f,edge??Strap);
    void Baldric(int slant,Mat mat,Mat stud,float w=.05f,float lift=.02f)
    {
        var m=At("Chest");
        foreach(int face in Sides)
        {
            var path=Trace(24,t=>{ float x=Mix(-slant*.17f,slant*.19f,t),y=Mix(.585f,.02f,t); V o=P(x*1.6f,y,face*.5f); return On(o,P(-x*1.1f,Min(y,.54f)-y,-face*.5f).Normalized())+P(0,0,face*lift); });
            m.Ribbon(path,path.Select(p=>(p-P(p.X*.3f,p.Y,0)).Normalized()).ToArray(),w,.012f,mat);
            for(int i=3;i<22;i+=4) m.Dome(path[i]+P(0,0,face*.01f),P(path[i].X,0,face*.25f),.011f,stud,.6f,8);
        }
    }
    void Belt(Mat mat,Mat metal,float w=.075f,float y=.05f,int studs=12,bool pants=true)
    {
        var m=At("Belt"); float x=fem?.2f:.226f,z=fem?.152f:.168f;
        if(pants) m.Lathe(new[]{(-.18f,x*.84f,z*.88f),(-.09f,x*1.02f,z*1.04f),(0,x,z),(.08f,x*.92f,z*.92f)},Trouser,26,2.3f);
        m.Lathe(new[]{(y-w*.5f,x*1.04f,z*1.05f),(y-w*.5f+.006f,x*1.1f,z*1.12f),(y+w*.5f-.006f,x*1.08f,z*1.1f),(y+w*.5f,x*1.02f,z*1.02f)},mat,40,2.3f);
        for(int i=0;i<studs;i++){ var d=Super((i+.5f)*Tau/studs,2.3f); if(d.Y<.85f) m.Dome(P(d.X*x*1.09f,y,d.Y*z*1.11f),P(d.X,0,d.Y),.014f,metal,.6f,8); }
        V c=P(0,y,z*1.13f);
        m.Lathe(new[]{(-.012f,.052f),(.01f,.058f),(.02f,.05f),(.02f,.036f),(.008f,.032f)},metal,8,c,Turn(X,PI/2),20);
        m.Block(P(.078f,.014f,.014f),metal,c+Z*.02f,null,.003f);
    }
    void Pouch(float a,float size=1)
    {
        var m=At("Belt"); float x=fem?.215f:.243f,z=fem?.165f:.183f; V c=P(Sin(a)*x,-.02f,Cos(a)*z)+P(Sin(a),0,Cos(a))*.026f; var t=Turn(Y,a);
        m.Block(P(.085f,.1f,.055f)*size,Strap,c,t,.014f); m.Block(P(.092f,.05f,.064f)*size,Leather,c+Y*.03f*size,t,.011f); m.Dome(c+t*P(0,.012f,.032f)*size,t*Z,.011f,Brass,.6f,8);
    }
    void Trousers(Mat mat,float r=1)
    {
        foreach(int s in Sides)
        {
            float k=(fem?.9f:1)*r;
            At(Side(s)+"Thigh").Shell((u,v)=>
            {
                float a=u*Tau,q=Curve(v,(0,.112f),(.15f,.14f),(.5f,.142f),(.85f,.12f),(1,.095f))*k;
                q+=.006f*Sin(a*5+v*9)*Smooth(0,.3f,v)+.006f*Sin(v*26+a*2)*Smooth(.4f,.85f,v);
                return P(Sin(a)*q,.03f-.45f*v,Cos(a)*q);
            },28,16,.014f,mat,P(0,-.2f,0),true);
        }
    }
    /// <summary>Tall boot: shaft with cuff and crossed laces on the shin, shaped foot below.</summary>
    void Boots(Mat mat,Mat cuff,Mat lace,bool toe=false,Mat metal=null)
    {
        foreach(int s in Sides)
        {
            var m=At(Side(s)+"Shin"); float k=fem?.9f:1;
            m.Lathe(new[]{(.05f,.06f*k),(.02f,.088f*k),(-.06f,.1f*k),(-.12f,.096f*k)},Trouser,18);
            float R(float y)=>Curve(y,(.07f,.104f),(.16f,.112f),(.28f,.097f),(.36f,.086f),(.42f,.092f))*k;
            m.Shell((u,v)=>{ float a=u*Tau,y=Mix(.07f,.42f,v),r=R(y)+.004f*Sin(v*30+a)*Smooth(.6f,1,v); return P(Sin(a)*r,-y+.022f*(1-v)*(1-v)*Cos(a),Cos(a)*r-.01f*(1-v)); },26,14,.012f,mat,P(0,-.25f,0),true);
            m.Shell((u,v)=>{ float a=u*Tau,r=R(.09f)+.012f+.012f*(1-v); return P(Sin(a)*r,-.052f-.07f*v+.024f*Cos(a)-(.012f*Abs(Sin(a*3.5f)))*v,Cos(a)*r-.008f); },28,5,.009f,cuff,P(0,-.08f,0),true,"v1",.012f,.007f,lace);
            foreach(int w in Sides)
            {
                var wrap=Trace(34,t=>{ float a=w*t*Tau*1.5f,y=Mix(.15f,.4f,t),r=R(y)+.005f; return P(Sin(a)*r,-y,Cos(a)*r); });
                m.Ribbon(wrap,wrap.Select(Flat).ToArray(),.02f,.008f,lace);
            }
            if(metal!=null)
            {
                m.Shell((u,v)=>{ float a=(u-.5f)*2f,r=(.126f+.01f*Bell(a,.12f))*k; return P(Sin(a)*r*(1-.14f*v),-.13f-.2f*v-.03f*v*Cos(a*1.6f),Cos(a)*r*(1-.12f*v)); },16,9,.012f,metal,P(0,-.25f,0),false,"v0 v1 u0 u1",.018f,.009f,Brass);
                m.Shell((u,v)=>{ float t=(u-.5f)*2.8f,e=(v-.5f)*2.3f,r=.118f*k; return P(Sin(t)*r,-.005f+.09f*Sin(e),.008f+Cos(t)*r*(.55f+.45f*Cos(e))); },18,11,.012f,metal,P(0,0,-.05f),false,"v0 v1 u0 u1",.018f,.009f,Brass);
            }
            else m.Shell((u,v)=>{ float t=(u-.5f)*2.4f,e=(v-.5f)*2f,r=.108f*k; return P(Sin(t)*r,-.005f+.075f*Sin(e),.004f+Cos(t)*r*(.6f+.4f*Cos(e))); },14,9,.011f,Leather,P(0,0,-.05f),false,"v0 v1 u0 u1",.013f,.007f,lace);
            Shoe(s,mat,toe?metal??Iron:null,lace);
        }
    }
    void Shoe(int s,Mat mat,Mat toe,Mat band)
    {
        var m=At(Side(s)+"Boot"); float k=fem?.87f:.96f;
        V Sole(float t,float q){ float c=Cos(t); return P(Sin(t)*(.084f+.02f*Smooth(-.6f,.5f,c))*q*k+s*.01f*Smooth(0,1,c),0,(.062f+c*.195f*q)*k); }
        void Loft(Mat a,params Func<float,V>[] rings)
        {
            var v=new List<V>(); var f=new List<int[]>(); const int n=26;
            foreach(var r in rings) v.AddRange(Loop(n,r));
            Grid(f,rings.Length,n,false,true); Cap(v,f,0,n); Cap(v,f,(rings.Length-1)*n,n); m.Emit(v,f,a,60);
        }
        Loft(Black,t=>Sole(t,1.03f)-Y*.11f,t=>Sole(t,1.05f)-Y*.084f,t=>Sole(t,1)-Y*.078f);
        Loft(mat,t=>Sole(t,1)-Y*.087f,t=>Sole(t,1)-Y*.058f,t=>Sole(t,.95f)*P(1,1,.96f)-Y*.026f,t=>Sole(t,.86f)*P(1.02f,1,.83f)+Y*.004f,t=>Sole(t,.72f)*P(1.1f,1,.63f)+Y*.04f,t=>Sole(t,.62f)*P(1.2f,1,.54f)+P(0,.075f,-.013f),t=>Sole(t,.6f)*P(1.22f,1,.5f)+P(0,.115f,-.02f));
        if(band!=null)
        {
            var strap=Trace(20,t=>{ float a=Mix(-1.62f,1.62f,t),c=Max(0,Cos(a)); return P(Sin(a)*.106f*k+s*.005f,-.075f+.092f*Pow(c,.75f),.115f*k); });
            m.Ribbon(strap,strap.Select(p=>(p-P(0,-.07f,.1f)).Normalized()).ToArray(),.028f,.01f,band); m.Dome(strap[4]+Y*.004f,P(strap[4].X,.03f,0),.013f,Brass,.6f,8);
        }
        if(toe!=null)
            m.Shell((u,v)=>
            {
                float a=(u-.5f)*3f,z=Mix(.13f,.26f,v),c=Max(0,Cos(a)),w=Curve(z,(.1f,.108f),(.18f,.104f),(.24f,.07f),(.27f,.03f)),h=Curve(z,(.1f,.034f),(.18f,-.005f),(.24f,-.038f),(.27f,-.068f));
                return P(Sin(a)*w*k+s*.01f,-.085f+(h+.09f)*Pow(c,.8f),(z+.01f*c)*k);
            },18,8,.011f,toe,P(0,-.09f,.15f),false,"v0",.018f,.009f,Brass);
    }
    void Wraps(Mat mat)
    {
        foreach(int s in Sides)
        {
            var m=At(Side(s)+"Shin"); float k=fem?.9f:1;
            for(int i=0;i<8;i++)
            {
                float y=.13f+.036f*i,r=(.092f-.0045f*i)*k,q=Rand(-.25f,.25f),ph=Rand(0,6);
                m.Ribbon(Loop(22,a=>P(Sin(a)*r,-y+.04f*q*Sin(a+ph),Cos(a)*r-.006f)),Out(22),.044f,.007f,mat,true);
            }
        }
    }
    void Bracers(Mat mat,Mat edge,Mat strap,int spikes=0,Mat plate=null)
    {
        foreach(int s in Sides)
        {
            var m=At(Side(s)+"Bracer"); float k=fem?.88f:1;
            V Guard(float u,float v){ float a=u*Tau,r=Curve(v,(0,.108f),(.25f,.098f),(.8f,.078f),(1,.082f))*k; return P(Sin(a)*r,-.11f-.225f*v+.016f*(1-v)*Cos(2*a),Cos(a)*r); }
            m.Shell(Guard,30,11,.012f,mat,P(0,-.24f,0),true,"v0 v1",.022f,.01f,edge);
            foreach(float v in new[]{.34f,.68f}){ m.Ribbon(Loop(26,a=>Guard(a/Tau,v)),Out(26),.018f,.009f,strap,true); V b=Guard(s>0?.25f:.75f,v); m.Block(P(.018f,.03f,.03f),edge,b+X*s*.008f,null,.005f); }
            if(plate!=null) m.Shell((u,v)=>{ float a=(u-.5f)*1.9f+s*.9f; return Guard(a/Tau,Mix(.06f,.94f,v))*P(1.14f,1,1.14f); },12,9,.01f,plate,P(0,-.22f,0),false,"v0 v1 u0 u1",.016f,.008f,edge);
            for(int i=0;i<spikes;i++){ V p=Guard((i+.5f)/spikes,.5f),o=Flat(p).Normalized(); m.Sweep(new[]{p,p+o*.05f},new[]{.016f,.001f},Iron,4,1,null,0,2,.05f,20); }
        }
    }
    void Sleeves(Mat mat,float len=.2f,float r=1,Mat edge=null,bool torn=false)
    {
        foreach(int s in Sides)
            At(Side(s)+"Arm").Shell((u,v)=>
            {
                float a=u*Tau,q=Curve(v,(0,.05f),(.12f,.1f),(.4f,.118f),(1,.108f))*g*r+.004f*Sin(a*6+v*6);
                float y=.115f-(.115f+len)*v; if(torn) y-=v*v*(.03f*Sin(a*5+s)+.02f*Sin(a*11));
                return P(Sin(a)*q+s*.008f,y,Cos(a)*q);
            },28,12,.01f,mat,P(0,-.08f,0),true,edge==null?"":"v1",.018f,.008f,edge);
    }
    void Pauldron(int s,Mat mat,Mat edge,int plates=2,float size=1,Mat stud=null)
    {
        var m=At("Chest"); size*=fem?.86f:1; var tilt=Turn(Z,-s*.36f); V c=P(s*.318f*(fem?.9f:1),.49f,0);
        for(int i=plates-1;i>=0;i--)
        {
            float z=size*(1-.06f*i); int k=i;
            V Plate(float u,float v)
            {
                float a=u*Tau,e=v*1.62f,r=Sin(Min(e,PI/2))+.07f*Smooth(1.35f,1.62f,e);
                return tilt*(P(Sin(a)*r*.158f,.128f*Cos(e),Cos(a)*r*.178f)*z-Y*(.044f*k*size)+X*(s*.014f*k))+c;
            }
            m.Shell(Plate,34,11,.012f,mat,c,true,"v1",.026f*size,.012f,edge,null,i==0?.03f:.5f);
            for(int j=0;j<8;j++){ V p=Plate((j+.5f)/8,.84f); m.Dome(p,p-c,.0115f,stud??edge,.6f,8); }
        }
    }
    void Skirt(Mat a,Mat b,Mat edge,float len=.24f,int n=9,float gap=.75f,int layers=2,float flare=.3f)
    {
        var m=At("Belt"); float x=fem?.232f:.262f,z=fem?.184f:.206f;
        for(int layer=0;layer<layers;layer++) for(int i=0;i<n;i++)
        {
            float span=(Tau-2*gap)/n,mid=gap+(i+.5f+.5f*layer)*span,ln=len-.05f*layer+Rand(-.012f,.018f); int l=layer;
            if(mid>Tau-gap) continue;
            m.Shell((u,v)=>
            {
                float t=mid+(u-.5f)*span*1.08f*(1-.12f*v),r=1.03f+.03f*l+flare*v*ln/.27f;
                return P(Sin(t)*x*r,-ln*v-.022f*v*(1-Abs(2*u-1)),Cos(t)*z*r);
            },6,7,.01f,layer==0?a:b,P(0,-.1f,0),false,"v1",.014f,.007f,edge);
            if(layer==1){ float r=1.06f+flare*.75f*ln/.27f; m.Dome(P(Sin(mid)*x*r,-.75f*ln,Cos(mid)*z*r),P(Sin(mid),0,Cos(mid)),.012f,edge,.6f,8); }
        }
    }
    /// <summary>Hanging cloth on the apron bone, with an optional rear fall.</summary>
    void Apron(Mat mat,Mat edge,float len=.44f,float w=.12f,bool torn=false,float back=0)
    {
        var m=At("Tabard"); float z0=fem?.168f:.186f;
        V Panel(float u,float v)
        {
            float a=(u-.5f)*2,q=Max(v,0),ww=w+.03f*v,hem=torn?(.05f*Sin(a*9+1)+.035f*Sin(a*21))*Pow(q,6):.03f*Pow(q,8)*(1-Abs(a));
            return P(a*ww+.01f*Sin(v*6)*v,.02f-v*len-hem,z0+.085f*Pow(q,1.3f)-.04f*a*a+.014f*Pow(q,.7f)*Cos(a*6.5f+v));
        }
        m.Shell(Panel,26,18,.009f,mat,P(0,-.3f,-1),false,torn?"":"v1 u0 u1",.018f,.006f,edge);
        if(back>0) m.Shell((u,v)=>{ V p=Panel(u,v*back/len); return P(p.X*1.15f,p.Y,-p.Z+.02f); },22,14,.009f,mat,P(0,-.3f,1),false,torn?"":"v1",.018f,.006f,edge);
    }
    /// <summary>Long skirt all round: robes, tunics and sacks.</summary>
    void Gown(Mat mat,Mat edge,float len,float flare,bool torn=false,float split=0)
    {
        var m=At("Tabard"); float x=fem?.2f:.228f,z=fem?.154f:.17f;
        m.Shell((u,v)=>
        {
            float a=split+u*(Tau-2*split),q=Max(v,0),r=1+flare*Pow(q,1.15f)+.055f*Pow(q,.8f)*Sin(a*9+v*2)+.025f*q*Sin(a*17);
            float hem=torn?(.07f*Abs(Sin(a*4.5f))+.04f*Sin(a*13))*Pow(q,7):.015f*Pow(q,6)*Sin(a*9);
            return P(Sin(a)*x*r,.05f-len*v+hem,Cos(a)*z*r+.03f*q*Max(0,Cos(a)));
        },60,18,.009f,mat,P(0,-.3f,0),split<=0,edge==null?"":split>0?"v1 u0 u1":"v1",.024f,.007f,edge);
    }
    void Scarf(Mat mat,float lift=0,int rolls=3,float r=1)
    {
        var m=At("Chest");
        for(int i=0;i<rolls;i++)
        {
            float y=.555f+lift+.032f*i,rx=(.19f-.028f*i)*g*r,rz=(.155f-.022f*i)*g*r,ph=i*2.1f;
            m.Sweep(Trace(33,t=>{ float a=t*Tau; return P(Sin(a)*rx,y+.02f*Cos(a+PI)+.012f*Sin(a*2+ph),Cos(a)*rz+.006f); }),Enumerable.Range(0,33).Select(j=>(.036f+.006f*Sin(j*1.3f+ph))*g).ToArray(),mat,9,.8f,Y,0,2,.08f,70);
        }
    }
    void Mantle(Mat mat,Mat edge,float drop=.17f)
        =>At("Chest").Shell((u,v)=>
        {
            float a=u*Tau,q=Smooth(0,1,v),rx=Mix(.1f,.352f,Pow(Max(v,0),.75f))*(fem?.9f:1),rz=Mix(.095f,.215f,Pow(Max(v,0),.7f));
            float y=.66f-.14f*q-drop*Pow(Max(v,0),2.4f)-.02f*Abs(Sin(a))*v+(.03f*Sin(a*7)+.02f*Sin(a*15))*Pow(Max(v,0),8),f=1+.03f*v*Sin(a*11+2*v);
            return P(Sin(a)*rx*f,y,Cos(a)*rz*f+.006f);
        },52,14,.011f,mat,P(0,.4f,0),true,edge==null?"":"v1",.022f,.008f,edge);
    void Tufts(string part,Mat mat,float y,float rx,float rz,int n,float len)
    {
        var m=At(part);
        for(int i=0;i<n;i++)
        {
            float a=(i+.5f)/n*Tau; V d=P(Sin(a),0,Cos(a)),at=P(d.X*rx,y+Rand(-.01f,.01f),d.Z*rz); float j=Rand(.85f,1.2f)*len; V side=Y.Cross(d)*Rand(-.2f,.2f)*j;
            m.Sweep(new[]{at,at+d*j*.35f-Y*j*.15f,at+d*j*.42f-Y*j*.6f+side,at+d*j*.25f-Y*j+side*1.4f},new[]{.026f,.031f,.02f,.0015f},mat,6,.6f,d,5,2,.16f);
        }
    }
    void Strips(Mat mat,string part,float y,float r,int n,float w=.036f)
    {
        foreach(int s in Sides) for(int i=0;i<n;i++)
        {
            float yy=y+i*w*.82f,q=Rand(-.012f,.012f),ph=Rand(0,6),rr=r*(1-.02f*i)*g;
            At(Side(s)+part).Ribbon(Loop(20,a=>P(Sin(a)*rr,-yy+q*Sin(a+ph),Cos(a)*rr)),Out(20),w,.006f,mat,true);
        }
    }
    /// <summary>Iron slave collar and manacles with broken links.</summary>
    void Collar()
    {
        var m=At("Chest"); float k=fem?.8f:1;
        m.Lathe(new[]{(-.03f,.1f*k),(-.03f,.128f*k),(-.022f,.136f*k),(.022f,.134f*k),(.03f,.126f*k),(.03f,.1f*k)},Iron,26,P(0,.64f,.012f),Turn(X,.12f));
        void Link(Sculpt q,V c,Basis f,float r=.022f)=>q.Sweep(Trace(13,t=>c+f*P(Sin(t*Tau)*r*.62f,Cos(t*Tau)*r,0)),new[]{r*.24f,r*.24f},Iron,6);
        V o=P(0,.625f,.15f*k); Link(m,o,Turn(Y,PI/2),.028f); for(int i=1;i<4;i++) Link(m,o+P(.003f*i,-.036f*i,.008f),Turn(Y,i%2*PI/2),.024f);
        foreach(int s in Sides)
        {
            var b=At(Side(s)+"Bracer"); b.Lathe(new[]{(-.3f,.05f*g),(-.3f,.075f*g),(-.29f,.082f*g),(-.25f,.082f*g),(-.24f,.075f*g),(-.24f,.05f*g)},Iron,20);
            for(int i=0;i<4;i++) Link(b,P(s*(.088f*g+.004f*i),-.29f-.036f*i,.01f),Turn(Y,i%2*PI/2),.024f);
            At(Side(s)+"Shin").Lathe(new[]{(-.4f,.05f*g),(-.4f,.08f*g),(-.39f,.087f*g),(-.35f,.087f*g),(-.34f,.08f*g),(-.34f,.05f*g)},Rust,20);
        }
    }
    /// <summary>Coarse sleeveless shift: patches, stitches, a rope at the waist.</summary>
    void Tunic(Mat mat,Mat low,bool rag)
    {
        var m=At("Chest");
        m.Shell((u,v)=>Coat(u,v,-.08f,.555f,.02f+.012f*Smooth(.5f,0,v),.009f),48,20,.011f,mat,P(0,.3f,0),true,"v1",.02f,.009f,low);
        foreach(var(a,y,w,h) in new[]{(.55f,.12f,.12f,.12f),(-.7f,.33f,.1f,.1f),(2.6f,.25f,.14f,.13f)})
        {
            m.Shell((u,v)=>Hug(a+(u-.5f)*w*5,y+(v-.5f)*h,.044f),7,7,.007f,low,P(0,.2f,0));
            for(int i=0;i<8;i++){ float t=i/8f*Tau; V c=Hug(a+Sin(t)*w*2.4f,y+Cos(t)*h*.46f,.05f); m.Sweep(new[]{c-Y*.012f,c+Y*.012f},new[]{.004f,.004f},Black,4); }
        }
        var b=At("Belt"); float x=fem?.205f:.236f,z=fem?.16f:.178f;
        b.Lathe(new[]{(-.18f,x*.8f,z*.84f),(0,x*.95f,z*.95f),(.07f,x*.9f,z*.9f)},mat,24,2.3f);
        for(int k=0;k<2;k++) b.Sweep(Trace(61,t=>{ float a=t*Tau; return P(Sin(a)*x*1.06f,.03f+.022f*k+.01f*Sin(a*2),Cos(a)*z*1.08f); }),new[]{.0135f,.0135f},Rope,7);
        foreach(int s in Sides) b.Sweep(new[]{P(.03f,.035f,z*1.12f),P(.03f+s*.02f,-.06f,z*1.2f),P(.035f+s*.03f,-.2f,z*1.28f)},new[]{.012f,.011f,.015f},Rope,7,1,null,9);
        b.Dome(P(.03f,.04f,z*1.12f),Z,.028f,Rope,.8f,10);
        Gown(mat,null,rag?.42f:.5f,.42f,true);
    }
}

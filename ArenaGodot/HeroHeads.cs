using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

/// <summary>What a head is made of: a roster look or one of the classic sixteen.</summary>
/// <summary>All of a head in one piece, or one share of it for HeroMix.</summary>
public enum HeadPart { All, Face, Hair, Beard, Wear }
public sealed record HeadSpec(LookFace Face,bool Fem,LookEars Ears,LookHorns Horns,string Gear,LookMark Marks,uint HairColor,uint Eye,uint Cloth,uint Skin,HeadArt Art)
{
    public static HeadSpec Of(int look)
    {
        var l=FighterLooks.All[look]; return new(l.Face,l.Fem,l.Ears,l.Horns,l.Gear.ToString(),l.Marks,l.Hair,l.Eye,l.Cloth,l.Skin,HeroFaces.Of(look));
    }
    public static HeadSpec Of(int kind,bool human)
    {
        const uint Amber=0x01ff8a2a,Dark=0x2b1f1a;
        static HeadSpec S(LookFace f,LookEars e,string gear,uint hair,uint eye,uint cloth,LookMark m=0,LookHorns horns=0)=>new(f,false,e,horns,gear,m,hair,eye,cloth,0xc98a66,null);
        const LookFace Hu=LookFace.Human; const LookEars None=LookEars.None;
        var spec=(kind,human) switch
        {
            (0,true)=>S(Hu,None,"Plague",0,Amber,0x713551),
            (0,false)=>S(LookFace.Wolf,LookEars.Cat,"Drape",0x2f2a36,Amber,0x713551),
            (1,_)=>S(Hu,None,"Helm",0xb8521f,Dark,0x812819,LookMark.Beard,LookHorns.Bull),
            (2,true)=>S(Hu,None,"Corinth",0x2a1d16,Dark,0x317276,LookMark.Beard),
            (2,false)=>S(Hu,LookEars.Elf,"Mask",0xe2be79,0x0148b8ff,0x317276),
            (3,true)=>S(Hu,None,"Bandit",0x3a2618,Dark,0x67652e),
            (3,false)=>S(LookFace.Goblin,LookEars.Goblin,"Band",0x2a2418,Amber,0x67652e),
            (4,true)=>S(Hu,None,"Shroud",0x2a1d16,Amber,0xa52d22),
            (4,false)=>S(LookFace.Wolf,LookEars.Fox,"Drape",0xbf5e2b,Amber,0xa52d22),
            (5,true)=>S(Hu,None,"Sallet",0x2a1d16,Dark,0x304569),
            (5,false)=>S(LookFace.Skull,None,"Helm",0,0x0148b8ff,0x304569),
            (6,_)=>S(Hu,None,"Cage",0x4a2a18,Dark,0x812819,LookMark.Beard),
            (7,true)=>S(Hu,None,"Cowl",0x2a1d16,0x01fc593b,0x59324b),
            _=>S(Hu,LookEars.Elf,"Halo",0xede9e4,0x01ff4fb8,0x59324b),
        };
        return spec with{Skin=human?0xc98a66:HeroModels.Kin[kind],Art=HeroFaces.Of(kind,human)};
    }
}

// Heads for the whole roster: one blended-field face per race, then ears, horns,
// carved locks of hair (HeroHair.cs) and headgear (HeroHats.cs). Skin is painted
// grey and tinted in the shader.
public sealed partial class HeroHeads
{
    static readonly Mat Skin=new(0x808080,0,.3f,0,0,0,0,1), Iron=new(0x5d5f6b,1,.5f,0,3,0x43434f), Steel=new(0x7f8896,1,.6f,0,3,0x636a7c),
        Bronze=new(0xb27a34,1,.65f,0,3,0x8a5626,0xd09a48), Gold=new(0xdb9c36,1,.8f,0,0,0,0xf0bd58), Brass=new(0xb9772a,1,.6f), Leather=new(0x5b3423,0,.25f,0,2),
        Bone=new(0xe2d3ac,0,.4f,0,0,0xa98a5c,0xf3e9cd), Horn=new(0x4a372f,0,.45f,0,0,0x2a201e,0xa8957a), Pale=new(0xc9b48c,0,.4f,0,0,0x8d7450,0x3a2f2a),
        Tooth=new(0xe4d7b2,0,.55f), Void=new(0x0c080d), Rag=new(0x8a7a5a,0,.06f,0,1,0x5f5038);
    static readonly int[] Sides={-1,1};
    // For heads put together from parts only one share is sculpted; `mould` still needs the face to grow on.
    readonly HeadPart part; bool mould=>part is HeadPart.Hair or HeadPart.Beard or HeadPart.Wear;
    Sculpt m=new(); readonly HeadSpec s; readonly Mat hair,cloth,dark;
    HairCut cut=>s.Art.Hair;
    // Set by the face, for whatever grows on it: its surface, and where nose, mouth and chin came to lie.
    Func<V,float> flesh=p=>Ball(p,P(0,.04f,-.017f),P(.13f,.16f,.152f)); V nose=P(0,-.066f,.15f),mouth=P(0,-.098f,.12f),chin=P(0,-.168f,.105f); float mouthW=.038f;
    readonly bool hidden,capped;      // hidden: no face shows; capped: the crown is covered
    internal static bool Bare;   // photographs of the faces alone
    HeroHeads(HeadSpec spec,HeadPart share=HeadPart.All)
    {
        s=spec; part=share; uint h=s.HairColor==0?0x3a2f2au:s.HairColor; if((h>>16&255)+(h>>8&255)+(h&255)<100) h=Lift(h);   // black hair still needs painted light
        hair=new(h,0,.28f,0,5,Shade(h,.55f),Lift(h)); if(part!=HeadPart.All) hair=new(0x808080,0,.28f,0,5,Shade(0x808080,.55f),Lift(0x808080),3); uint c=s.Cloth==0?0x6e3b2au:s.Cloth;
        cloth=new(c,0,.08f,0,1,Shade(c,.55f),Lift(c)); dark=new(Shade(c,.6f),0,.08f,0,1,Shade(c,.36f));
        hidden=s.Gear is "Plague" or "Shroud" or "Sallet" or "Cowl"; capped=hidden || s.Gear is "Cap" or "Hood" or "Helm" or "Corinth" or "Drape";
    }
    static uint Shade(uint c,float k){ uint B(int i)=>(uint)Math.Clamp((c>>i&255)*k,0,255); return B(16)<<16|B(8)<<8|B(0); }
    static uint Lift(uint c){ uint B(int i)=>(uint)Math.Clamp((c>>i&255)*1.22f+14,0,255); return B(16)<<16|B(8)<<8|B(0); }

    public static Sculpt Build(HeadSpec spec,int seed,HeadPart part=HeadPart.All)
    {
        Seed(100+seed); var h=new HeroHeads(spec,part);
        if(part!=HeadPart.All)
        {
            h.Face(); if(h.mould){ h.m=new(); Seed(100+seed); }
            if(part==HeadPart.Hair) h.HairDo();
            if(part==HeadPart.Beard) h.BeardDo();
            if(part==HeadPart.Wear){ h.EarPair(); h.HornPair(); h.Wear(); if(spec.Marks.HasFlag(LookMark.Halo)) h.Halo(); }
            return h.m;
        }
        if(!h.hidden) h.Face();
        if(!h.hidden) h.EarPair();
        if(Bare) return h.m;
        h.HornPair(); h.HairDo();
        if(!h.hidden) h.BeardDo();
        h.Wear();
        if(spec.Marks.HasFlag(LookMark.Halo)) h.Halo();
        return h.m;
    }

    static float Lids(float d,V p,V eye,float r,float up,float slant,float low)
    {
        float e=p.X<0?-1:1,ex=Abs(p.X)-eye.X,ey=p.Y-eye.Y,lid=p.DistanceTo(P(e*eye.X,eye.Y,eye.Z))-r-.0036f;
        d=Join(d,Max(lid,-(ey-up-slant*ex)),.005f);
        return Join(d,Max(lid,ey+low-.1f*ex),.005f);
    }
    void Eyes(V at,float r,V? aim=null)
    {
        uint c=s.Eye&0xffffff; bool glow=(s.Eye>>24&1)!=0; float shine=glow?(s.Fem?.18f:.5f):0;
        if(!glow && c==0x2b1f1a) c=s.Fem && ((s.HairColor>>16&255)+(s.HairColor>>8&255))>300?0x3f78b8u:0x6b4226u;
        foreach(int q in Sides)
        {
            V look=((aim??P(-.05f,-.03f,1))*P(q,1,1)).Normalized();
            Eyeball(m,at*P(q,1,1),look,(look+P(.16f,.22f,0)).Normalized(),r,glow?0xc8b48cu:0xcfc2aeu,Lift(Shade(c,1.5f)),c,Shade(c,.3f),shine);
        }
    }
    void Brows(V a,V b,float r,int n=8)
    {
        foreach(int q in Sides)
        {
            V At(float t,float up=0){ V o=a.Lerp(b,t)+Y*(.012f*Sin(t*2.7f)+up); o.X*=q; return o; }
            Clump(new[]{At(-.04f),At(.3f)+Z*r*.5f,At(.68f)+Z*r*.4f,At(1.1f,r*.5f)},r*1.7f,.7f,.75f,0,.35f,null,P(0,.0f,-.02f));
            for(int i=0;i<n/2;i++){ float t=.18f+i*.66f/(n/2); V o=At(t,r*.3f); Clump(new[]{o,o+P(q*r*1.2f,r*1.1f,r*.7f),o+P(q*r*3.4f,r*1.9f,-r*.2f)},r*.85f,.7f,.8f,0,.4f,null,P(0,0,-.02f),2,0,7); }
        }
    }
    void Fangs(Func<float,V> line,int n,float len,float r,bool up=false)
    {
        for(int i=0;i<n;i++){ float t=(i+.5f)/n; V a=line(t); float l=len*Rand(.75f,1.15f); m.Sweep(new[]{a,a+P(0,up?l*.6f:-l*.6f,.003f),a+P(0,up?l:-l,0)},new[]{r,r*.8f,.0008f},Tooth,6,1,null,5); }
    }
    static Color Tone(V n,Color c)=>c.Lerp(Hex(0xa89c86),.36f*Smooth(.1f,1,n.Y*.6f+n.Z*.5f)).Lerp(Hex(0x5c4c54),.3f*Smooth(.1f,.9f,-n.Y));

    void Face()
    {
        switch(s.Face)
        {
            case LookFace.Human:
            {
                Visage(s.Art.Face); break;
            }
            case LookFace.Goblin: Goblin(); break;
            case LookFace.Orc: if(s.Fem) Visage(s.Art.Face); else Orc(false); break;
            case LookFace.Troll: Orc(true); break;
            case LookFace.Skull: Skull(); break;
            case LookFace.Lizard: Lizard(); break;
            case LookFace.Bull: Bull(); break;
            default: Wolf(); break;
        }
    }
    static float HumanEar(float d,V q)
    {
        // A wide shell above, a small lobe below, a rolled rim and the hollow it guards.
        float ear=Join(Ball(q,P(.145f,.010f,-.018f),P(.013f,.029f,.024f)),Ball(q,P(.141f,-.027f,-.007f),P(.010f,.014f,.012f)),.014f);
        ear=Carve(ear,Ball(q,P(.158f,.008f,-.012f),P(.011f,.021f,.015f)),.005f); ear=Join(ear,Rod(q,P(.150f,.018f,-.014f),P(.147f,-.012f,-.012f),.0028f,.0034f),.004f);
        return Join(d,ear,.007f);
    }
    bool PlainEars=>s.Ears==LookEars.None && !capped;

    void Goblin()
    {
        // Nose, chin, jaw and width come from the same presets as human faces.
        var c=s.Art.Face; float nl=1+c.NoseOut*50,droop=c.NoseL*4,nw=c.NoseW,jw=c.Head.Jaw,cl=c.Head.ChinL*3,big=c.Eyes.H; V eye=P(.06f,.016f,.116f); nose=P(0,-.06f+droop*.5f,.15f+.08f*nl); mouth=P(0,-.094f,.17f); chin=P(0,-.172f,.13f); mouthW=.075f;
        m.Clay(flesh=p=>
        {
            p.X/=c.Head.Broad; float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.03f,-.018f),P(.153f,.145f,.155f));
            d=Join(d,Slab(p,P(0,-.085f,.045f),P(.106f*jw,.05f,.088f),.048f),.05f);
            d=Join(d,Rod(p,P(0,-.105f,.075f),P(0,-.150f+cl,.113f+c.Head.ChinOut),.040f,.031f*Mix(1,c.Head.ChinW,.7f)),.035f); if(c.Head.ChinW>1) d=Join(d,Rod(q,P(0,-.140f+cl,.110f+c.Head.ChinOut),P(.036f*c.Head.ChinW,-.138f+cl,.100f),.030f,.026f),.03f);
            d=Join(d,Ball(q,P(.1f,-.022f,.092f),P(.043f,.036f,.043f)),.028f);
            d=Join(d,Rod(q,P(.128f,.092f,.085f),P(.012f,.032f,.15f),.02f,.026f),.018f);
            d=Carve(d,Ball(q,P(.06f,.014f,.162f),P(.037f,.026f,.03f)),.015f);
            float nz=.142f+.084f*nl; d=Join(d,Rod(p,P(0,.035f,.142f),P(0,-.006f+droop*.3f,nz),.021f*Mix(1,nw,.5f),.026f*nw),.02f);
            if(c.Snub<=0) d=Join(d,Rod(p,P(0,-.006f+droop*.3f,nz),P(0,-.068f+droop,nz+.020f*nl),.0265f*nw,.01f),.014f); else d=Join(d,Ball(p,P(0,-.004f,nz),P(.034f*nw,.028f,.026f)),.014f);
            d=Join(d,Ball(q,P(.027f*nw,-.022f,nz-.028f),P(.021f*nw,.018f,.026f)),.012f);
            d=Carve(d,Ball(q,P(.02f*nw,-.041f+.012f*Min(1,c.Snub),nz-.018f+.022f*Min(1,c.Snub)),P(.008f,.008f,.012f)),.005f);
            d=Join(d,Rod(q,P(0,-.118f,.158f),P(.07f,-.1f,.12f),.0155f,.011f),.012f);
            d=Carve(d,Rod(q,P(0,-.094f,.175f),P(.09f,-.076f,.115f),.0085f,.005f),.007f);
            d=Carve(d,Rod(q,P(.045f,-.03f,.175f),P(.1f,-.07f,.13f),.0025f,.002f),.011f);
            foreach(var w in new[]{P(.07f,-.045f,.14f),P(.03f,.09f,.128f)}) d=Join(d,Ball(p,w,V.One*.0085f),.006f);
            return Lids(d,p,eye,.034f,.002f+.010f*(big-1),.3f-.4f*Max(0,big-1),.0105f*Mix(1,big,.6f));
        },P(-.2f,-.225f,-.19f),P(.2f,.2f,.32f),.0044f,Skin,(p,n,k)=>
        {
            float x=Abs(p.X); k=Tone(n,k);
            k=k.Lerp(Hex(0xa08058),.6f*Bell(P(x,p.Y+.03f,p.Z-.150f-.085f*nl).Length(),.045f)).Lerp(Hex(0x54483e),.7f*Bell(P(x-.06f,p.Y-.016f,p.Z-.15f).Length(),.034f));
            return p.Z>.1f?k.Lerp(Hex(0x3a2028),.9f*Bell(p.Y+.094f-.2f*x,.008f)*Smooth(.1f,.085f,x)):k;
        });
        Eyes(eye*P(c.Head.Broad,1,1),.0338f); Brows(P(.022f,.05f+c.BrowY*2,.176f),P(.128f*c.Head.Broad,.108f-c.Slope*.1f+c.BrowY*2,.112f),.0066f*c.BrowT,7);
        Fangs(t=>{ float x=Mix(-.08f,.08f,t); return P(x,-.103f+1.9f*x*x,.166f-5.2f*x*x); },8,.024f,.0068f,true);
        foreach(int q in Sides) m.Sweep(new[]{P(q*.056f,-.102f,.147f),P(q*.064f,-.08f,.16f),P(q*.066f,-.05f,.152f)},new[]{.011f,.01f,.001f},Bone,8,1,null,8);
    }

    void Orc(bool troll)
    {
        V eye=P(.056f,.006f,.126f); var c=s.Art.Face; float jaw=(troll?1.12f:1)*c.Head.Jaw,nw=c.NoseW,no=c.NoseOut*3,nd=c.NoseL*4; nose=P(0,-.052f,.19f); mouth=P(0,-.092f,.17f); chin=P(0,-.178f,.150f); mouthW=.066f;
        m.Clay(flesh=p=>
        {
            p.X/=c.Head.Broad; float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.035f,-.02f),P(.146f,troll?.142f:.155f,.158f));
            d=Join(d,Slab(p,P(0,-.1f,.04f),P(.13f*jaw,.066f,.105f),.055f),.045f);
            d=Join(d,Ball(p,P(0,-.135f+c.Head.ChinL*3,.12f+c.Head.ChinOut),P(.078f*jaw*c.Head.ChinW,.045f,.046f)),.025f);
            d=Join(d,Ball(q,P(.1f,-.018f,.09f),P(.045f,.038f,.045f)),.03f);
            d=Join(d,Ball(p,P(0,-.07f,.12f),P(.074f,.046f,.046f)),.025f);
            d=Join(d,Rod(q,P(.116f,.06f,.105f),P(0,.034f,.158f),(troll?.036f:.028f)+c.Ridge,(troll?.036f:.03f)+c.Ridge),.016f);
            d=Carve(d,Ball(q,P(.057f,.002f,.168f),P(.036f,.02f,.03f)),.014f);
            if(troll)
            {
                d=Join(d,Rod(p,P(0,.03f,.155f),P(0,-.04f+nd*.4f,.238f+no),.026f*Mix(1,nw,.5f),.03f*nw),.016f);
                d=Join(d,Rod(p,P(0,-.04f+nd*.4f,.238f+no),P(0,-.085f+nd,.252f+no),.031f*nw,.026f*nw),.012f);
                d=Join(d,Ball(q,P(.034f*nw,-.048f+nd*.4f,.206f+no*.7f),P(.024f*nw,.021f,.028f)),.01f);
                d=Carve(d,Ball(q,P(.02f*nw,-.074f+nd*.5f,.222f+no*.8f),P(.009f,.009f,.013f)),.006f);
                foreach(var w in new[]{P(.09f,-.05f,.135f),P(-.03f,-.02f,.232f),P(.05f,.1f,.128f)}) d=Join(d,Ball(p,w,V.One*.011f),.007f);
            }
            else
            {
                d=Join(d,Rod(p,P(0,.03f,.155f),P(0,-.026f,.18f+no),.02f,.03f*Mix(1,nw,.5f)),.014f);
                d=Join(d,Ball(q,P(.03f*nw,-.036f,.168f+no*.6f),P(.027f*nw,.02f,.024f)),.008f);
                d=Carve(d,Ball(q,P(.019f*nw,-.046f,.189f+no),P(.0095f,.0085f,.012f)),.006f);
            }
            d=Join(d,Rod(q,P(0,-.076f,.166f),P(.066f,-.094f,.138f),.014f,.011f),.01f);
            d=Join(d,Rod(q,P(0,-.106f,.166f),P(.06f,-.112f,.144f),.0175f,.012f),.01f);
            d=Carve(d,Rod(q,P(0,-.09f,.186f),P(.08f,-.104f,.146f),.0042f,.0036f),.006f);
            d=Carve(d,Rod(q,P(.052f,-.03f,.172f),P(.092f,-.09f,.142f),.003f,.003f),.012f);
            d=Carve(d,Rod(q,P(.011f,.045f,.194f),P(.017f,.08f,.17f),.003f,.003f),.01f);
            return Lids(d,p,eye,.0305f,.0005f,.42f,.0100f);
        },P(-.21f,-.22f,-.2f),P(.21f,.21f,.33f),.0045f,Skin,(p,n,k)=>
        {
            float x=Abs(p.X); k=Tone(n,k).Lerp(Hex(0x9a7a58),.5f*Bell(P(x,p.Y+.04f,p.Z-(troll?.24f:.18f)-no).Length(),.036f)).Lerp(Hex(0x55464a),.6f*Bell(P(x-.056f,p.Y-.01f,p.Z-.155f).Length(),.032f));
            return p.Z>.1f?k.Lerp(Hex(0x70484a),.75f*Bell(p.Y+.09f+.18f*x,.017f)*Smooth(.1f,.07f,x)):k;
        });
        Eyes(eye*P(c.Head.Broad,1,1),.0302f); Brows(P(.02f,.048f+c.BrowY,.19f+c.Ridge),P(.114f*c.Head.Broad,.078f+c.BrowY,.134f+c.Ridge),(troll?.0098f:.0080f)*c.BrowT,7); float tk=c.MouthW;
        if(s.Marks.HasFlag(LookMark.Tusks)) foreach(int q in Sides)
        {
            m.Sweep(new[]{P(q*.046f,-.112f,.15f),P(q*.056f*Mix(1,tk,.4f),-.1f,.188f),P(q*.066f*Mix(1,tk,.6f),Mix(-.1f,-.055f,tk),.2f),P(q*.064f*tk,Mix(-.1f,-.012f,tk),.186f)},new[]{.019f,.0195f,.014f,.0012f},Bone,10,1,null,12);
            m.Sweep(new[]{P(q*.022f,-.103f,.17f),P(q*.023f,-.082f,.184f)},new[]{.007f,.001f},Bone,6);
        }
    }

    void Skull()
    {
        m.Clay(p=>
        {
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.05f,-.005f),P(.132f,.148f,.148f));
            d=Join(d,Rod(q,P(.094f,.078f,.092f),P(.008f,.043f,.147f),.0165f,.019f),.024f);
            d=Join(d,Rod(q,P(.056f,-.033f,.122f),P(.112f,-.012f,.05f),.021f,.016f),.024f);
            d=Join(d,Slab(p,P(0,-.06f,.085f),P(.06f,.045f,.062f),.035f),.025f);
            d=Join(d,Rod(p,P(0,.04f,.146f),P(0,.012f,.153f),.016f,.011f),.012f);
            float jaw=Rod(q,P(.112f,-.04f,.02f),P(.092f,-.145f,.045f),.019f,.022f);
            jaw=Join(jaw,Rod(q,P(.092f,-.145f,.045f),P(.022f,-.176f,.128f),.022f,.025f),.015f);
            jaw=Join(jaw,Ball(p,P(0,-.18f,.128f),P(.04f,.026f,.028f)),.014f);
            d=Join(d,jaw,.022f);
            d=Carve(d,Ball(q,P(.054f,.015f,.146f),P(.0405f,.031f,.056f)),.008f);
            d=Carve(d,Rod(q,P(.004f,-.004f,.165f),P(.0145f,-.036f,.156f),.011f,.0165f),.004f);
            d=Carve(d,Ball(q,P(.106f,-.075f,.085f),P(.03f,.036f,.04f)),.014f);
            d=Carve(d,Ball(q,P(.152f,.05f,.06f),P(.024f,.05f,.05f)),.035f);
            // A blow that never healed.
            return Carve(d,Rod(p,P(.05f,.18f,.06f),P(.03f,.1f,.142f),.004f,.0015f),.004f);
        },P(-.17f,-.225f,-.18f),P(.17f,.215f,.2f),.0044f,Skin,(p,n,c)=>
        {
            float x=Abs(p.X); c=Tone(n,c);
            c=c.Lerp(Hex(0x14090c),Min(1,1.3f*Bell(P(x-.054f,p.Y-.017f,p.Z-.115f).Length(),.04f)));
            c=c.Lerp(Hex(0x14090c),Min(1,1.6f*Bell(P((x-.007f)*1.1f,p.Y+.021f,p.Z-.14f).Length(),.021f)));
            return c.Lerp(Hex(0x4a3a34),.55f*Bell(P(x-.105f,p.Y+.075f,p.Z-.07f).Length(),.035f));
        });
        m.Sweep(new[]{P(-.05f,-.122f,.07f),P(0,-.125f,.112f),P(.05f,-.122f,.07f)},new[]{.02f,.028f,.02f},Void,8,1,null,9);
        for(int i=0;i<11;i++) for(int low=0;low<2;low++)
        {
            float t=(i-5+(low==0?0:.5f))/5f; if(t>1) continue;
            float a=t*1.15f,y0=low==0?-.093f:-.158f,y1=low==0?-.1285f:-.1265f,big=1-.22f*Abs(t); V B(float y,float o)=>P(Sin(a)*(.064f+o),y+.012f*t*t,.074f+Cos(a)*(.072f+o));
            m.Sweep(new[]{B(y0,-.004f),B(Mix(y0,y1,.45f),.002f),B(y1,0)},new[]{.01f*big,.0108f*big,.0072f*big},Tooth,7,.75f,P(Sin(a),0,Cos(a)),5,2.8f,.1f);
        }
        uint c0=s.Eye&0xffffff; Mat ember=new(c0,0,.3f,1),core=new(Lift(Lift(Lift(c0))),0,.3f,1);
        foreach(int q in Sides){ V e=P(q*.0555f,.017f,.108f); m.Dome(e,P(-q*.05f,-.05f,1),.016f,ember,.8f,14); m.Dome(e+Z*.008f,P(-q*.05f,-.05f,1),.0085f,core,.8f,10); }
    }

    /// <summary>Cuts a mouth line along both sides of a muzzle.</summary>
    static float Maw(float d,V p,float y0,float y1,float z0,float z1,float w)
        =>p.Z<z0?d:Carve(d,Abs(p.Y-Mix(y0,y1,Math.Clamp((p.Z-z0)/(z1-z0),0,1)))-.0035f*Smooth(z0,z0+.02f,p.Z),w);

    void Lizard()
    {
        V eye=P(.079f,.05f,.076f);
        m.Clay(p=>
        {
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.03f,-.02f),P(.126f,.122f,.152f));
            d=Join(d,Rod(p*P(.92f,1.12f,1),P(0,.0f,.05f),P(0,-.03f,.262f),.084f,.05f),.05f);
            d=Join(d,Rod(p*P(.95f,1.15f,1),P(0,-.095f,.03f),P(0,-.092f,.24f),.066f,.036f),.018f);
            d=Join(d,Rod(q,P(.062f,.088f,.125f),P(.1f,.075f,.0f),.02f,.028f),.02f);
            d=Join(d,Ball(q,P(.024f,.006f,.285f),P(.016f,.014f,.018f)),.012f);
            d=Carve(d,Ball(q,P(.031f,.008f,.3f),P(.007f,.007f,.01f)),.005f);
            d=Join(d,Ball(q,P(.112f,-.045f,.0f),P(.035f,.05f,.06f)),.03f);
            d=Maw(d,p,-.05f,-.062f,.045f,.32f,.007f);
            return Lids(d,p,eye,.029f,-.001f,-.25f,.0085f);
        },P(-.18f,-.19f,-.19f),P(.18f,.18f,.33f),.0046f,Skin,(p,n,c)=>
        {
            c=Tone(n,c).Lerp(Hex(0xc2b48c),.75f*Smooth(-.05f,-.09f,p.Y)).Lerp(Hex(0x4a4648),.55f*Smooth(.06f,.13f,p.Y));
            return c.Lerp(Hex(0x54504c),.4f*Smooth(.2f,.5f,Sin(p.Z*58)*Smooth(.02f,.08f,Abs(p.X))));
        });
        Eyes(eye,.0286f,P(.75f,.05f,.75f));
        foreach(int q in Sides)
        {
            Fangs(t=>P(q*Mix(.036f,.068f,1-t),-.055f-.006f*t,Mix(.1f,.285f,t)),7,.02f,.006f); Fangs(t=>P(q*Mix(.03f,.06f,1-t),-.068f,Mix(.12f,.27f,t)),5,.016f,.005f,true);
            for(int i=0;i<5;i++) m.Sweep(new[]{P(q*.108f,-.01f-.024f*i,-.03f-.012f*i),P(q*(.16f+.008f*i),-.01f-.026f*i,-.075f),P(q*(.18f+.01f*i),.0f-.03f*i,-.13f)},new[]{.017f,.012f,.001f},Horn,7,.8f,null,7);
        }
        for(int i=0;i<7;i++){ float a=-.75f+i*.36f; V r=P(0,.03f+.118f*Cos(a),-.02f-.148f*Sin(a)),o=P(0,Cos(a),-Sin(a)); m.Sweep(new[]{r,r+o*.045f-Z*.012f,r+o*.085f-Z*.045f},new[]{.021f,.014f,.001f},Horn,6,.5f,X,7); }
    }

    void Bull()
    {
        V eye=P(.09f,.036f,.106f);
        m.Clay(p=>
        {
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.045f,-.02f),P(.15f,.148f,.156f));
            d=Join(d,Rod(p,P(0,.0f,.07f),P(0,-.08f,.225f),.106f,.076f),.06f);
            d=Join(d,Ball(p,P(0,-.082f,.265f),P(.088f,.056f,.05f)),.025f);
            d=Join(d,Rod(p,P(0,-.105f,.03f),P(0,-.15f,.2f),.07f,.048f),.03f);
            d=Carve(d,Ball(q,P(.041f,-.072f,.308f),P(.019f,.015f,.018f)),.01f);
            d=Join(d,Rod(q,P(.128f,.08f,.075f),P(.03f,.072f,.142f),.028f,.03f),.025f);
            d=Maw(d,p,-.105f,-.135f,.12f,.32f,.008f);
            return Lids(d,p,eye,.029f,.005f,.25f,.013f);
        },P(-.19f,-.23f,-.2f),P(.19f,.22f,.33f),.005f,Skin,(p,n,c)=>Tone(n,c).Lerp(Hex(0xb09a88),.7f*Smooth(.225f,.27f,p.Z)).Lerp(Hex(0x2c2226),.8f*Bell(P(Abs(p.X)-.041f,p.Y+.072f,p.Z-.3f).Length(),.02f)));
        Eyes(eye,.0286f,P(.5f,-.02f,.9f)); Brows(P(.035f,.09f,.17f),P(.125f,.1f,.11f),.013f,6);
        m.Sweep(Trace(17,t=>{ float a=Mix(-2.6f,2.6f,t); return P(Sin(a)*.034f,-.118f-Cos(a)*.03f,.312f+.006f*Cos(a)); }),new[]{.007f,.007f},Gold,9);
        for(int i=0;i<34;i++)
        {
            // Shaggy poll between the horns.
            float a=i*2.4f,r=Sqrt(i/34f); V o=P(Sin(a)*r*.1f,.185f-.05f*r*r,.02f+Cos(a)*r*.1f); Lock(o,o+P(o.X*.3f,.02f,.03f),o+P(o.X*.5f,-.03f,.06f+.03f*Cos(a)),o+P(o.X*.6f,-.085f,.07f+.05f*Cos(a)),.018f);
        }
        for(int i=0;i<12;i++){ float t=i/11f*2-1; V o=P(t*.06f,-.16f,.13f+.04f*(1-t*t)); Lock(o,o+P(0,-.04f,.012f),o+P(-t*.01f,-.09f,.012f),o+P(-t*.03f,-.14f-.03f*(1-t*t),0),.017f); }
    }

    void Wolf()
    {
        bool cat=s.Ears==LookEars.Cat,fox=s.Ears==LookEars.Fox; float L=cat?.175f:fox?.262f:.25f,w=fox?.86f:1; V eye=P(.06f,.026f,.115f);
        m.Clay(p=>
        {
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.03f,-.012f),P(.148f,.148f,.154f));
            d=Join(d,Rod(p,P(0,-.022f,.075f),P(0,-.046f,L),.074f*w,(cat?.05f:.038f)*w),.045f);
            d=Join(d,Rod(p,P(0,-.095f,.05f),P(0,-.105f,L-.03f),.052f*w,.03f*w),.02f);
            if(cat) d=Join(d,Ball(q,P(.03f,-.062f,.185f),P(.036f,.03f,.036f)),.015f);
            d=Join(d,Ball(q,P(.092f,-.03f,.07f),P(.05f,.05f,.055f)),.035f);
            d=Join(d,Rod(q,P(.1f,.078f,.088f),P(.018f,.04f,.146f),.019f,.022f),.02f);
            d=Carve(d,Ball(q,P(.06f,.024f,.158f),P(.032f,.02f,.026f)),.014f);
            d=Maw(d,p,-.075f,-.078f,.1f,L+.05f,.006f);
            return Lids(d,p,eye,.0288f,.005f,.4f,.0115f);
        },P(-.18f,-.19f,-.19f),P(.18f,.2f,.33f),.0046f,Skin,(p,n,c)=>
        {
            float x=Abs(p.X); c=Tone(n,c);
            c=c.Lerp(Hex(fox?0xe8dcc8u:0xb4aca0u),(fox?.95f:.6f)*Smooth(-.03f,-.075f,p.Y+.25f*Max(0,.1f-x)));
            return c.Lerp(Hex(0x3c3438),.7f*Bell(P(x-.06f,p.Y-.026f,p.Z-.145f).Length(),.027f));
        });
        Eyes(eye,.0285f);
        m.Dome(P(0,-.034f,L+.018f),P(0,.3f,1),.0275f*w,new Mat(0x1c1418,0,.8f),.9f,14);
        foreach(int q in Sides)
        {
            m.Sweep(new[]{P(q*.03f*w,-.07f,L-.02f),P(q*.034f*w,-.1f,L-.012f),P(q*.032f*w,-.128f,L-.022f)},new[]{.0085f,.0075f,.001f},Tooth,8,1,null,7);
            Fangs(t=>P(q*Mix(.058f,.036f,t)*w,-.077f,Mix(.12f,L-.04f,t)),4,.014f,.0048f);
            // Ruff of fur along the jaw.
            for(int row=0;row<3;row++) for(int i=0;i<7;i++)
            {
                float t=i/6f; V o=P(q*Mix(.12f,.085f,t),Mix(.05f,-.12f,t),.06f-.04f*row-.03f*t); float l=Rand(.07f,.1f);
                V dir=P(q*.8f,-.45f-.5f*t,-.45f).Normalized(); m.Sweep(new[]{o,o+dir*l*.45f+X*q*.012f,o+dir*l*.8f,o+dir*l-Y*.012f},new[]{.017f,.019f,.012f,.001f},row==0 && fox?new Mat(0xe6d8c0):hair,6,.6f,null,6,2,.16f);
            }
        }
        if(cat) foreach(int q in Sides) for(int i=0;i<3;i++) m.Sweep(new[]{P(q*.045f,-.058f+.01f*i,.2f),P(q*.12f,-.06f+.022f*i,.22f),P(q*.19f,-.075f+.034f*i,.2f)},new[]{.0018f,.0015f,.0006f},Tooth,4,1,null,7);
    }
}

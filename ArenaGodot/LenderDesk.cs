using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using V2=Godot.Vector2;
using Part=Gladiator.MeshPart;

public partial class Gladiator
{
    public sealed partial class MeshPart
    {
        /// <summary>A sheet of parchment, hide or ribbon. `path` runs down the middle as (y,z); its front looks towards +Z.</summary>
        public void Sheet(V2[] path,float x0,float half,float thick,uint color,float torn=0,Func<V,V,Color,Color> paint=null)
        {
            Shape(s=>
            {
                const int nu=30; int rows=path.Length; var v=new List<V>(); var f=new List<int[]>();
                float Nick(float a)=>torn*(.45f*Sin(a*31+x0*7)+.35f*Sin(a*77+1)+.35f*Sin(a*143+2));
                for(int j=0;j<rows;j++)
                {
                    V2 d=(path[Math.Min(rows-1,j+1)]-path[Math.Max(0,j-1)]).Normalized(); V n=new V(0,d.X,d.Y).Cross(V.Right).Normalized();
                    float left=half+Nick(path[j].X+j*.013f),right=half+Nick(path[j].X+j*.013f+5);
                    for(int side=0;side<2;side++) for(int i=0;i<=nu;i++)
                    {
                        float u=side==0?1-2f*i/nu:-1+2f*i/nu,x=u>0?u*right:u*left; V p=new(x0+x,path[j].X,path[j].Y);
                        // The last rows end in a torn edge.
                        if(j==rows-1)p+=new V(0,d.X,d.Y)*(Nick(x*1.3f+9)*1.5f);
                        p.Z+=torn*.35f*Sin(x*17+path[j].X*9)*Sculpt.Smooth(.0f,.5f,Abs(u)); v.Add(p+n*(side==0?thick:-thick)*.5f);
                    }
                }
                int c=(nu+1)*2; Sculpt.Grid(f,rows,c,false,true); s.Emit(v,f,Paint(color),46,paint,.02f);
            });
            for(int j=1;j<path.Length;j++) Box(new V(x0,(path[j].X+path[j-1].X)*.5f,(path[j].Y+path[j-1].Y)*.5f),new V(half*2,Abs(path[j].X-path[j-1].X)+.001f,thick),color);
        }
    }
}

/// <summary>The lender's desk, what lies on it, and the contract he pushes across it.</summary>
static class LenderDesk
{
    const uint Gold=Treasure.Gold,Pale=Treasure.Pale,Deep=Treasure.Deep,Iron=Treasure.Iron,Ruby=Treasure.Lit|0xe01226;
    const uint Wood=0x4b2119,Dark=0x26100e,Black=0x0d0709,Bone=0xd8c79c,OldBone=0xb39d70,Vellum=0xe6d4a6,Wax=Treasure.Gloss|0x9d1713,Red=0x9a1418;
    static V P(float x,float y,float z=0)=>new(x,y,z);

    // ---- the desk ------------------------------------------------------------
    /// <summary>Origin on the floor under the middle of the top; the front faces +Z, the top lies at 1.089.</summary>
    public static ArrayMesh Desk()
    {
        var p=new Part();
        for(int j=0;j<5;j++) p.Box(P(0,.994f,.488f-j*.247f),P(3.78f,.190f,.243f),j%2==0?Wood:0x431c15u);
        // One quiet moulding round the top.
        p.Tube(P(-1.90f,1.060f,.612f),P(1.90f,1.060f,.612f),.016f,.016f,Deep,12);p.Box(P(0,.915f,.590f),P(3.80f,.050f,.05f),Dark);
        foreach(int q in new[]{-1,1}){ p.Tube(P(q*1.89f,1.060f,-.62f),P(q*1.89f,1.060f,.60f),.016f,.016f,Deep,12);p.Orb(P(q*1.90f,1.055f,.612f),P(.034f,.034f,.034f),Deep,12,8); }
        // Carcass: planks, plinth, sides.
        for(int j=0;j<17;j++) p.Box(P((j-8)*.196f,.48f,.430f),P(.190f,.84f,.090f),j%3==0?Dark:Wood);
        p.Box(P(0,.055f,.480f),P(3.62f,.110f,.22f),Dark);
        foreach(int q in new[]{-1,1})
        {
            p.Box(P(q*1.66f,.47f,-.05f),P(.12f,.86f,.98f),Wood);
            foreach(float z in new[]{-.42f,.30f}){ p.Box(P(q*1.73f,.47f,z),P(.03f,.82f,.06f),Deep);for(int k=0;k<4;k++)p.Orb(P(q*1.75f,.17f+k*.2f,z),V.One*.018f,Gold,8,5); }
            Panel(p,q);Post(p,q);
        }
        Glutton(p);
        // Books of old debts at both ends, for the candles to stand on.
        foreach(int q in new[]{-1,1}) for(int j=0;j<3;j++)
        {
            float y=1.130f+j*.094f,x=q*(1.44f+(j%2==0?.008f:-.012f)),z=-.33f; uint hide=new[]{0x5a1a1cu,0x2c2140u,0x3a2414u}[j];
            p.Box(P(x,y-.034f,z),P(.46f,.016f,.37f),hide);p.Box(P(x,y+.034f,z),P(.46f,.016f,.37f),hide);p.Box(P(x,y,z-.180f),P(.46f,.084f,.022f),hide);
            for(int k=0;k<4;k++) p.Box(P(x,y-.021f+k*.014f,z+.004f),P(.43f-.006f*(k%2),.0125f,.350f+.006f*(k%2)),k%2==0?Vellum:0xcdb684);
            foreach(int f in new[]{-1,1}){ p.Box(P(x+f*.213f,y+.036f,z+.168f),P(.042f,.018f,.042f),Gold);p.Box(P(x+f*.213f,y-.036f,z+.168f),P(.042f,.018f,.042f),Gold);p.Tube(P(x+f*.12f,y+.040f,z+.186f),P(x+f*.12f,y-.040f,z+.186f),.010f,.010f,Gold,8); }
            p.Orb(P(x,y,z+.183f),P(.026f,.022f,.010f),Gold,10,6);p.Orb(P(x,y,z+.191f),V.One*.009f,Ruby,8,5);
        }
        // The hide everything is signed on.
        p.Box(P(0,1.0915f,.190f),P(1.92f,.006f,.80f),0x3a171d);
        foreach(int f in new[]{-1,1})
        {
            p.Tube(P(-.94f,1.095f,.190f+f*.385f),P(.94f,1.095f,.190f+f*.385f),.0055f,.0055f,Deep,8);p.Tube(P(f*.945f,1.095f,-.195f),P(f*.945f,1.095f,.575f),.0055f,.0055f,Deep,8);
        }
        return p.Bake();
    }
    /// <summary>A plain sunk panel with a raised field.</summary>
    static void Panel(Part p,int q)
    {
        const float a=.62f,b=1.42f,lo=.22f,hi=.78f,z=.480f; float mid=q*(a+b)*.5f,y0=(lo+hi)*.5f;
        p.Box(P(mid,y0,z-.002f),P(b-a,hi-lo,.012f),Black);p.Box(P(mid,y0,z+.008f),P(b-a-.12f,hi-lo-.12f,.026f),0x3a1814);
        foreach(float y in new[]{lo,hi})p.Box(P(mid,y,z+.012f),P(b-a+.08f,.054f,.046f),Wood);
        foreach(float x in new[]{a,b})p.Box(P(q*x,y0,z+.012f),P(.054f,hi-lo,.046f),Wood);
    }
    /// <summary>A stout corner post with iron shoes.</summary>
    static void Post(Part p,int q)
    {
        p.Box(P(q*1.72f,.48f,.470f),P(.20f,.86f,.20f),Dark);
        foreach(float y in new[]{.10f,.84f}){ p.Box(P(q*1.72f,y,.470f),P(.225f,.10f,.225f),Iron);foreach(int s in new[]{-1,1})p.Orb(P(q*1.72f+s*.075f,y,.586f),V.One*.014f,Iron,8,5); }
    }
    /// <summary>The desk's own face: a horned glutton whose open mouth is the money drawer.</summary>
    static void Glutton(Part p)
    {
        const float z=.480f; const uint Carved=0x5e2c1e,Shade=0x431c15;
        p.Orb(P(0,.560f,z),P(.400f,.300f,.105f),Shade,28,12);p.Orb(P(0,.330f,z),P(.370f,.215f,.120f),Shade,28,11);
        p.Orb(P(0,.335f,z+.092f),P(.262f,.128f,.040f),Black,24,9);
        // Lips, then teeth.
        var lip=new V[21]; for(int i=0;i<=20;i++){ float a=i*Tau/20; lip[i]=P(Cos(a)*.272f,.335f+Sin(a)*.138f,z+.112f-.030f*Abs(Cos(a))); } p.Bend(lip,.028f,.028f,Carved,10);
        for(int i=-5;i<=5;i++)
        {
            float x=i*.043f,e=Sqrt(Max(0,1-x*x/.070f)); bool fang=Abs(i)==4;
            p.Tube(P(x,.335f+.128f*e,z+.112f),P(x*.97f,.335f+.128f*e-(fang?.105f:.052f),z+.126f),fang?.023f:.019f,fang?.002f:.010f,OldBone,9);
            if(Abs(i)<5)p.Tube(P(x,.335f-.126f*e,z+.112f),P(x*.97f,.335f-.126f*e+(Abs(i)==3?.074f:.034f),z+.124f),.018f,Abs(i)==3?.002f:.009f,OldBone,9);
        }
        foreach(int s in new[]{-1,1})
        {
            p.Orb(P(s*.235f,.480f,z+.075f),P(.105f,.072f,.055f),Carved,16,8);
            p.Orb(P(s*.150f,.615f,z+.082f),P(.088f,.046f,.034f),Black,16,8);p.Orb(P(s*.150f,.610f,z+.104f),P(.054f,.033f,.022f),Ruby,14,8);p.Orb(P(s*.144f,.610f,z+.124f),P(.007f,.028f,.006f),Black,8,6);
            p.Bend(new[]{P(s*.030f,.608f,z+.128f),P(s*.105f,.662f,z+.132f),P(s*.200f,.700f,z+.104f),P(s*.285f,.690f,z+.050f)},.034f,.014f,Carved,10);p.Bend(new[]{P(s*.070f,.578f,z+.112f),P(s*.150f,.566f,z+.112f),P(s*.232f,.592f,z+.080f)},.012f,.008f,Carved,8);
            p.Bend(new[]{P(s*.250f,.730f,z+.040f),P(s*.365f,.785f,z+.085f),P(s*.470f,.760f,z+.120f),P(s*.530f,.665f,z+.130f),P(s*.500f,.590f,z+.140f)},.055f,.006f,OldBone,12);
            for(int k=0;k<4;k++){ float t=.10f+k*.075f; p.Orb(P(s*(.268f+t*.42f),.742f+t*.17f,z+.045f+t*.18f),P(.018f,.056f-.007f*k,.054f-.007f*k),OldBone,12,7); }
            p.Bend(new[]{P(s*.375f,.560f,z+.02f),P(s*.460f,.560f,z+.05f),P(s*.535f,.505f,z+.03f)},.050f,.008f,Shade,10);
            p.Orb(P(s*.038f,.492f,z+.150f),P(.034f,.027f,.028f),Carved,10,6);p.Orb(P(s*.036f,.484f,z+.172f),P(.013f,.010f,.009f),Black,8,5);
        }
        p.Tube(P(0,.625f,z+.108f),P(0,.500f,z+.150f),.030f,.044f,Carved,12);
        // The house's eight burns on its brow.
        p.Orb(P(0,.765f,z+.050f),P(.098f,.106f,.050f),Shade,18,9);
        foreach(int s in new[]{-1,1}){ var ring=new V[13]; for(int i=0;i<=12;i++){ float a=i*Tau/12; ring[i]=P(Cos(a)*.026f,.765f+s*.027f+Sin(a)*.026f,z+.102f); } p.Bend(ring,.0085f,.0085f,Gold,8); }
    }

    // ---- the account book -----------------------------------------------------
    /// <summary>Lies on y=0; the written pages are laid on it at .0715.</summary>
    public static ArrayMesh Ledger()
    {
        var p=new Part(); const uint hide=0x5c1418;
        p.Box(P(0,.012f),P(.97f,.022f,.75f),hide);p.Box(P(0,.012f),P(.92f,.024f,.70f),0x3b0c10);
        foreach(int q in new[]{-1,1})
        {
            for(int j=0;j<6;j++) p.Box(P(q*(.221f+.0022f*(j%3)),.0275f+j*.0082f),P(.436f,.0078f,.664f+.004f*(j%2)),j%2==0?Vellum:0xc9b27e);
            foreach(int f in new[]{-1,1})
            {
                V c=P(q*.462f,.014f,f*.352f); p.Box(c,P(.060f,.032f,.060f),Gold);p.Orb(c+P(0,.016f,0),P(.016f,.010f,.016f),Ruby,10,6);
                p.Box(c+P(-q*.048f,0,f*.018f),P(.050f,.028f,.024f),Gold);p.Box(c+P(q*.018f,0,-f*.048f),P(.024f,.028f,.050f),Gold);
            }
        }
        p.Tube(P(0,.030f,-.375f),P(0,.030f,.375f),.022f,.022f,hide,12);foreach(float z in new[]{-.368f,.368f}){ p.Tube(P(0,.032f,z-.010f),P(0,.032f,z+.010f),.031f,.031f,Gold,14); }
        p.Sheet(new[]{new V2(0,0),new V2(-.05f,.004f),new V2(-.10f,.002f),new V2(-.145f,.006f)},0,.001f,.001f,Red);
        p.Box(P(.062f,.004f,.405f),P(.036f,.005f,.115f),Red);p.Orb(P(.062f,.007f,.466f),P(.017f,.009f,.017f),Gold,10,6);
        return p.Bake();
    }
    /// <summary>Renewal notes: a stack of torn sheets, tied and sealed. Top at .068.</summary>
    public static ArrayMesh Notes()
    {
        var p=new Part();
        for(int i=0;i<8;i++) p.Box(P(.007f*Sin(i*2.3f),.005f+i*.0077f,.006f*Cos(i*1.7f)),P(.300f+.006f*Sin(i*3.1f),.0070f,.212f+.006f*Cos(i*2.7f)),i%2==0?Vellum:0xcbb37f);
        p.Box(P(0,.034f),P(.322f,.070f,.022f),Red);p.Box(P(0,.034f),P(.022f,.070f,.232f),Red);
        foreach(int q in new[]{-1,1}){ p.Bend(new[]{P(0,.070f,.004f),P(q*.034f,.092f,.020f),P(q*.066f,.082f,.034f),P(q*.050f,.072f,.012f),P(0,.070f,0)},.0055f,.0055f,Red,8);p.Bend(new[]{P(0,.070f,.010f),P(q*.026f,.072f,.050f),P(q*.040f,.069f,.082f)},.0055f,.004f,Red,8); }
        for(int i=0;i<9;i++){ float a=i*Tau/9; p.Orb(P(Cos(a)*.032f,.071f,Sin(a)*.032f),P(.014f+.004f*Sin(i*2f),.007f,.014f),Wax,8,5); }
        p.Tube(P(0,.069f),P(0,.080f),.035f,.032f,Wax,18);p.Orb(P(0,.080f),P(.016f,.007f,.018f),Gold,10,6);
        return p.Bake();
    }
    /// <summary>A skull full of ink with a raven's quill.</summary>
    public static ArrayMesh Inkwell()
    {
        var p=new Part();
        p.Turn(V.Zero,new (float,float)[]{(0,.078f),(.010f,.082f),(.020f,.066f),(.028f,.050f)},Gold,20);
        p.Orb(P(0,.078f,0),P(.058f,.054f,.064f),Bone,18,11);p.Orb(P(0,.050f,.036f),P(.038f,.026f,.032f),Bone,12,7);
        foreach(int s in new[]{-1,1}){ p.Orb(P(s*.024f,.076f,.052f),P(.015f,.014f,.012f),Black,9,6);p.Orb(P(s*.024f,.075f,.062f),V.One*.004f,Ruby,6,4); }
        p.Orb(P(0,.060f,.064f),P(.006f,.009f,.006f),Black,6,4);for(int k=-2;k<=2;k++)p.Box(P(k*.0095f,.040f,.066f-.0014f*k*k),P(.0080f,.013f,.007f),0xf0e4c0);
        p.Turn(P(0,.118f),new (float,float)[]{(0,.040f),(.008f,.044f),(.016f,.038f),(.018f,.028f)},Gold,18);p.Tube(P(0,.132f),P(0,.134f),.028f,.028f,Black,14);
        V a=P(.004f,.125f,0),b=P(.055f,.230f,.03f),c=P(.125f,.330f,.07f),d=P(.215f,.410f,.10f); p.Bend(new[]{a,b,c,d},.0055f,.0018f,Bone,8);
        for(int k=0;k<20;k++)
        {
            float t=k/19f; V at=b.Lerp(c,Min(1,t*2)).Lerp(c.Lerp(d,Max(0,t*2-1)),t),along=(d-b).Normalized(),side=along.Cross(P(.3f,.2f,1).Normalized()).Normalized(); float w=.052f*Sin(PI*(.12f+.84f*t));
            foreach(int s in new[]{-1,1})p.Bend(new[]{at,at+side*s*w*.6f+along*.016f,at+side*s*w+along*.046f},.0085f,.0015f,k%3==0?0x34283eu:0x1b1524u,6);
        }
        return p.Bake();
    }

    // ---- the contract -------------------------------------------------------------
    public const float SheetW=.86f,SheetD=.74f;
    static Color Aged(V v,V n,Color c)
    {
        float side=Abs(v.X)/.452f,edge=Sculpt.Smooth(.86f,1.0f,side)+Sculpt.Smooth(-.355f,-.420f,v.Y)+.35f*Sculpt.Smooth(.350f,.385f,v.Y);
        float blot=.5f+.5f*Sin(v.X*13+2.1f*Sin(v.Y*9+1))*Sin(v.Y*11+1.7f*Sin(v.X*7)),fine=.5f+.5f*Sin(v.X*61+3*Sin(v.Y*37))*Sin(v.Y*53+2*Sin(v.X*29));
        c=c.Lerp(new Color("b98d4e"),.20f*blot+.07f*fine);return c.Lerp(new Color("3a1508"),Math.Clamp(edge*(.62f+.25f*fine),0,.88f));
    }
    /// <summary>A scroll of old hide on a bone rod: centre at the origin, facing +Z.</summary>
    public static ArrayMesh Scroll()
    {
        var p=new Part(); const float top=.375f,r=.036f; var path=new List<V2>();
        for(int i=26;i>0;i--){ float a=i*.40f,k=r*(1-.30f*i/26); path.Add(new V2(top+k*Sin(a),r-k*Cos(a)-.010f)); }
        for(int i=0;i<=34;i++){ float y=top-i*(top+.380f)/34; path.Add(new V2(y,-.010f+.0035f*Sin(y*15))); }
        float z0=path[^1].Y; for(int i=1;i<=9;i++){ float a=i*.17f; path.Add(new V2(-.380f-.060f*Sin(a),z0+.060f*(1-Cos(a)))); }
        p.Sheet(path.ToArray(),0,.446f,.005f,Vellum,.0075f,Aged);
        p.Tube(P(-.485f,top,.026f),P(.485f,top,.026f),.017f,.017f,Bone,12);
        foreach(int q in new[]{-1,1})
        {
            p.Tube(P(q*.462f,top,.026f),P(q*.482f,top,.026f),.040f,.040f,Gold,18);p.Orb(P(q*.505f,top,.026f),P(.026f,.034f,.034f),Gold,14,9);p.Orb(P(q*.528f,top,.026f),V.One*.015f,Ruby,10,6);
            foreach(int s in new[]{-1,1})p.Bend(new[]{P(q*.498f,top+s*.020f,.030f),P(q*.515f,top+s*.055f,.034f),P(q*.548f,top+s*.068f,.030f)},.014f,.002f,Gold,8);
            // Iron staples at the foot.
            p.Orb(P(q*.405f,-.335f,.002f),P(.016f,.016f,.010f),Iron,10,6);
        }
        // Ribbon tails under the seal.
        foreach(int s in new[]{-1,1})
        {
            var tail=new V2[9]; for(int i=0;i<9;i++){ float t=i/8f; tail[i]=new V2(-.275f-.215f*t,.004f+.012f*Sin(t*7+s)+.050f*t*t); }
            p.Sheet(tail,.281f+s*.030f,.021f,.003f,Red);
        }
        return p.Bake();
    }
    /// <summary>The wax the player signs with. Radius .08, facing +Z; the label is written over it.</summary>
    public static ArrayMesh Seal(bool ready)
    {
        var p=new Part(); uint wax=ready?Treasure.Gloss|0xb01a14:0x5b4a3e,rim=ready?Treasure.Gloss|0x8a100d:0x473930;
        p.Tube(P(0,0,-.004f),P(0,0,.014f),.078f,.074f,rim,34);
        for(int i=0;i<17;i++){ float a=i*Tau/17,r=.076f+.006f*Sin(i*2.7f); p.Orb(P(Cos(a)*r,Sin(a)*r,.004f),P(.017f+.005f*Sin(i*1.9f),.017f+.004f*Cos(i*2.3f),.011f),wax,9,6); }
        p.Orb(P(.030f,-.092f,.002f),P(.013f,.024f,.009f),wax,9,6);
        for(int i=0;i<30;i++){ float a=i*Tau/30; p.Orb(P(Cos(a)*.063f,Sin(a)*.063f,.016f),P(.0065f,.0065f,.006f),wax,8,5); }
        foreach(int s in new[]{-1,1})p.Bend(new[]{P(s*.018f,.036f,.014f),P(s*.036f,.046f,.017f),P(s*.044f,.060f,.015f)},.0085f,.002f,wax,8);
        return p.Bake();
    }
}

public partial class Game
{
    // ---- the contract in the room ----
    MeshInstance3D scroll,sealLive,sealDull; Cellar scrollRoom; float sealWarm;
    void ShowContract(DeskProp? on)
    {
        if(!HeroModels.Enabled || cellar==null)return;
        if(on is not {} p){ if(scroll!=null && IsInstanceValid(scroll))scroll.Visible=false; return; }
        if(scrollRoom!=cellar || !IsInstanceValid(scroll))
        {
            MeshInstance3D Make(ArrayMesh m,Node3D to){ var n=new MeshInstance3D{Mesh=m,MaterialOverride=Cellar.Furnish(),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};to.AddChild(n);return n; }
            scroll=Make(LenderDesk.Scroll(),cellar);sealLive=Make(LenderDesk.Seal(true),scroll);sealDull=Make(LenderDesk.Seal(false),scroll);scrollRoom=cellar;
        }
        var (c,x,u)=PropFrame(p);scroll.Transform=new Transform3D(new Basis(x,u,x.Cross(u).Normalized()),c);scroll.Visible=true;
        bool hot=CanSign && hotProp==PContract*16 && SignButton.HasPoint(mouse);sealWarm+=((hot?1:0)-sealWarm)*.25f;
        var s=SealOnContract.GetCenter();var at=new V((s.X/p.Px-.5f)*p.W,(.5f-s.Y/p.Py)*p.D,.004f+.012f*sealWarm);
        foreach(var m in new[]{sealLive,sealDull}){ m.Position=at;m.Scale=V.One*(1+.07f*sealWarm); }
        sealLive.Visible=CanSign;sealDull.Visible=!CanSign;
    }

    // ---- old paper ----
    static ImageTexture agedPaper;
    /// <summary>Stains, fibres and darkened edges laid over a flat sheet of any colour.</summary>
    void AgePaper(Rect2 r,float strength=1)
    {
        if(agedPaper==null)
        {
            const int w=256,h=256; var im=Image.CreateEmpty(w,h,true,Image.Format.Rgba8);
            var cloud=new FastNoiseLite{Seed=8,Frequency=.012f,FractalOctaves=4};var fibre=new FastNoiseLite{Seed=3,Frequency=.09f,FractalOctaves=3};
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float e=Min(Min(x,w-1-x),Min(y,h-1-y))+7*cloud.GetNoise2D(x*3,y*3),edge=Exp(-Max(0,e)/9f),stain=Max(0,cloud.GetNoise2D(x,y)),ring=Exp(-Pow((new V2(x-196,y-60).Length()-26+3*fibre.GetNoise2D(x,y))/2.2f,2));
                im.SetPixel(x,y,new Color(.52f,.25f,.06f,Math.Clamp(.60f*edge+.24f*stain+.13f*Abs(fibre.GetNoise2D(x*.5f,y*2))+.10f*ring,0,.8f)));
            }
            im.GenerateMipmaps();agedPaper=ImageTexture.CreateFromImage(im);
        }
        pen.DrawTextureRect(agedPaper,r,false,new Color(1,1,1,strength));
    }
}

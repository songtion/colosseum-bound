using Godot;
using System;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;

// Beards and moustaches for HeroHeads, built from the same broad clumps as the hair.
// They root on whatever face was sculpted, through `flesh`, and hang from its mouth and chin.
public sealed partial class HeroHeads
{
    BeardCut beard=>s.Art.Beard;
    /// <summary>Where a level ray from outside meets the face, by azimuth.</summary>
    V Jaw(float a,float y,float up=0)
    {
        V d=P(Sin(a),0,Cos(a)),c=P(0,y,-.004f); float r=.27f; for(int i=0;i<90 && r>.01f;i++){ float k=flesh(c+d*r); if(k<.0004f) break; r-=Max(.0005f,k*.8f); } return c+d*(r+up);
    }
    /// <summary>A clump rooted on the jaw, pushed out by `lift` and drawn to a tip.</summary>
    void Whisker(float a,float y,V tip,float wide,float lift=.012f,float blunt=0,float thick=.32f)
    {
        V o=Jaw(a,y),n=P(Sin(a),0,Cos(a)); Clump(new[]{o-n*.006f+Y*.016f,o+n*lift-Y*.004f,o.Lerp(tip,.55f)+n*lift*1.05f,tip},wide,thick,.6f,blunt,.40f*Rand(.85f,1.15f),null,P(0,o.Y+.2f,-.03f));
    }
    /// <summary>Height of the jaw's edge at an azimuth: the chin in front, the ear at the side.</summary>
    float Edge(float a)=>Mix(chin.Y+.016f,.0f,Pow(Min(1,Abs(a)/1.50f),2.3f));
    /// <summary>Long clumps from the cheek line over the jaw, hanging `len` below the chin and `side` below the ears.</summary>
    void Mass(float len,float side,float wide,float point=.55f,float from=0,float to=1.42f,float out_=.013f,float top=.036f)
    {
        for(int layer=0;layer<2;layer++)
        {
            int n=15-layer; for(int i=0;i<n;i++)
            {
                float t=(i+.5f)/n*2-1,a=t*to; if(Abs(a)<from) continue; float k=Abs(t),y1=Edge(a),y0=y1+top*(1-.22f*layer)+Rand(-.004f,.004f); if(Abs(a)<.62f) y0=Min(y0,mouth.Y-.0175f-.004f*layer);
                V n_=P(Sin(a),0,Cos(a)),o=Jaw(a,y1+.004f,out_*(1+.3f*layer)); float l=Mix(len,side,Pow(k,.8f))*(1-.22f*layer)*Rand(.84f,1.10f); V tip=P(o.X*Mix(point,1.0f,k),o.Y-l,o.Z+Mix(.004f,-.004f,k)+.10f*Min(l,.1f)*(1-k));
                Clump(new[]{Jaw(a,y0,-.003f),Jaw(a,Mix(y0,y1,.45f),out_*.85f),o,o.Lerp(tip,.55f)+n_*(.10f*l+.002f),tip},wide*(1-.30f*k)*(layer==0?1:.74f)*Rand(.9f,1.12f),.36f,.55f,0,.40f*Rand(.8f,1.2f),null,P(0,o.Y+.2f,-.03f));
            }
        }
    }
    /// <summary>The solid body of a beard: the jaw itself, grown outward and clear of the mouth.</summary>
    void Base(float thick,float from=0,float top=.040f)=>m.Clay(p=>
    {
        float a=Abs(Atan2(p.X,p.Z+.004f)),d=Max(flesh(p)-thick*Smooth(1.60f,1.1f,a),Max(p.Y-Edge(a)-top,-.004f-p.Z)); d=Max(d,-Ball(p,mouth+P(0,-.001f,.02f),P(mouthW+.006f,.0165f,.06f))); return from>0?Max(d,(from-a)*.09f):d;
    },P(-.16f,-.24f,-.02f),P(.16f,.06f,.18f),.0050f,new Mat(Shade(hair.Hex,.62f),0,.15f,0,5,0,0,hair.Slot));
    /// <summary>Moustache: each side sweeps from under the nose over the corner of the mouth.</summary>
    void Stache(float wide,float reach,float drop,float curl=0,int n=3)
    {
        float mw=mouthW,y0=Mix(mouth.Y,nose.Y,.62f); foreach(int q in Sides) for(int i=0;i<n;i++)
        {
            float k=i/Max(1,n-1f),x1=q*(mw*.72f),x2=q*(mw+reach*(1-.28f*k)); V a=Before(q*.004f,y0-.002f*i,-.003f),b=Before(x1*.6f,y0-.002f-.004f*i,.009f),c=Before(q*(mw+.004f),mouth.Y+.004f-.007f*i-drop*.25f,.010f),d=Before(x2,mouth.Y-drop*(1-.25f*k)+curl,curl>0?.014f:.008f);
            Clump(curl>0?new[]{a,b,c-Y*.004f,Before(x2*.96f,mouth.Y-drop-.004f,.012f),d}:new[]{a,b,c,d},wide*(1-.16f*i),.55f,.55f,0,.45f,null,P(0,y0+.05f,0));
        }
    }
    void BeardDo()
    {
        V c=chin; float w=mouthW;
        switch(beard)
        {
            case BeardCut.Full: Base(.0105f); Mass(.115f,.045f,.0225f); Stache(.0135f,.020f,.026f); Soul(.012f,.040f); break;
            case BeardCut.Boxed: Base(.0085f); Mass(.026f,.022f,.0185f,.86f,0,1.40f,.0105f); Stache(.0110f,.010f,.020f); Soul(.010f,.030f); break;
            case BeardCut.Goatee: for(int i=0;i<7;i++){ float t=i/6f*2-1; Whisker(t*.50f,c.Y+.018f+.012f*t*t,P(t*.014f,c.Y-.068f-.018f*(1-Abs(t)),c.Z+.004f),.0165f,.010f); } Soul(.0105f,.045f); Stache(.0085f,.008f,.018f,0,2); break;
            case BeardCut.VanDyke: for(int i=0;i<5;i++){ float t=i/4f*2-1; Whisker(t*.34f,c.Y+.018f,P(t*.006f,c.Y-.060f,c.Z+.010f),.0140f,.008f); } Soul(.0075f,.034f); Stache(.0075f,.026f,.004f,.022f,2); break;
            case BeardCut.Tuft: for(int i=0;i<5;i++){ float t=i/4f*2-1; Whisker(t*.36f,c.Y+.014f,P(t*.016f,c.Y-.040f-.03f*(1-Abs(t)),c.Z),.0150f,.007f); } break;
            case BeardCut.Chops: Base(.0110f,.62f); Mass(.040f,.044f,.0235f,.96f,.62f,1.46f,.014f,.052f); break;
            case BeardCut.Horseshoe: Stache(.0150f,.012f,.030f); foreach(int q in Sides) for(int i=0;i<3;i++){ V a=Before(q*(w+.006f+.006f*i),mouth.Y+.004f,.004f); Clump(new[]{a,Before(q*(w+.008f+.005f*i),mouth.Y-.030f,.010f),P(q*(w*.92f+.004f*i),c.Y-.030f-.012f*i,c.Z+.004f-.006f*i)},.0130f,.55f,.7f,0,.4f,null,P(0,-.02f,0)); } break;
            case BeardCut.Walrus: Stache(.0200f,.026f,.034f,0,4); break;
            case BeardCut.Forked:
                Base(.0110f); Mass(.040f,.042f,.0225f); Stache(.0140f,.022f,.030f); Soul(.011f,.035f); foreach(int q in Sides){ for(int i=0;i<4;i++) Whisker(q*(.10f+.13f*i),c.Y+.010f+.004f*i,P(q*(.050f+.008f*i),c.Y-.150f+.018f*i,c.Z+.030f-.006f*i),.0230f,.014f); Tie(P(q*.043f,c.Y-.090f,c.Z+.026f),P(q*.1f,-1,.1f),.0225f); } break;
            case BeardCut.Braided:
                Base(.0110f); Mass(.066f,.045f,.0230f); Stache(.0150f,.030f,.040f); Soul(.012f,.040f); Rope(new[]{Jaw(0,c.Y+.010f)+P(0,-.030f,-.004f),P(0,c.Y-.085f,c.Z+.018f),P(0,c.Y-.165f,c.Z+.014f)},.0270f,.0190f,5,P(0,c.Y-.1f,-.05f));
                foreach(int q in Sides) Rope(new[]{Jaw(q*.62f,c.Y+.022f)+P(0,-.026f,0),P(q*.066f,c.Y-.075f,c.Z-.004f),P(q*.060f,c.Y-.125f,c.Z)},.0180f,.0140f,5,P(0,c.Y-.1f,-.05f),Bronze); break;
            case BeardCut.Dwarf:
                Base(.0150f); Mass(.165f,.080f,.0280f,.70f,0,1.46f,.020f,.044f); Stache(.0190f,.050f,.060f,0,4); Soul(.014f,.050f); foreach(int q in Sides) Rope(new[]{Before(q*(w+.010f),mouth.Y-.030f,.018f),P(q*.066f,c.Y-.060f,c.Z+.034f),P(q*.060f,c.Y-.170f,c.Z+.036f)},.0200f,.0160f,6,P(0,c.Y-.1f,-.05f));
                Rope(new[]{P(0,c.Y-.060f,c.Z+.040f),P(0,c.Y-.130f,c.Z+.048f),P(0,c.Y-.225f,c.Z+.036f)},.0290f,.0210f,6,P(0,c.Y-.1f,-.05f)); break;
            case BeardCut.Wild:
                Base(.0120f); Mass(.190f,.090f,.0260f,.62f,0,1.46f,.017f,.044f); Stache(.0150f,.030f,.046f); Soul(.013f,.050f); for(int i=0;i<9;i++){ float t=i/8f*2-1,a=t*1.1f; Whisker(a,Edge(a)+.012f,P(Sin(a)*.115f+Rand(-.02f,.02f),c.Y-.10f-.13f*(1-Abs(t))*Rand(.8f,1.2f),c.Z+.020f-.05f*Abs(t)),.0170f,.026f); } break;
        }
    }
    /// <summary>The patch under the lower lip.</summary>
    void Soul(float wide,float len){ V o=Before(0,mouth.Y-.0165f,-.002f); foreach(int q in new[]{-1,1,0}) Clump(new[]{o+X*q*wide*.6f,o+P(q*wide*.7f,-.012f,.010f),o+P(q*wide*.4f,-len*(q==0?1:.8f),.010f)},wide,.55f,.6f,0,.4f,null,P(0,0,-.05f)); }
}

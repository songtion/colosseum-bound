using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static System.MathF;

/// <summary>Sculpts the pieces of the interface: riveted iron, planks, tusks, stakes and enamel.
/// Every piece is a small height field lit from the upper left, drawn at twice its size on screen.
/// --ui-bake saves them under UiArt; the game only loads them.</summary>
static class UiForge
{
    public const string Folder="res://UiArt/";
    public const int Fine=2;
    public struct Spot { public float H,A,Gloss; public Color C; public Spot(float h,Color c,float a=1,float gloss=.25f){ H=h; C=c; A=a; Gloss=gloss; } }
    delegate Spot Clay(float x,float y);
    static Color Hex(uint v)=>Color.Color8((byte)(v>>16),(byte)(v>>8),(byte)v);
    static Color Mul(Color c,float k)=>new(c.R*k,c.G*k,c.B*k,c.A);
    static float Clamp01(float v)=>Math.Clamp(v,0,1);
    static float Step(float a,float b,float x){ float t=Clamp01((x-a)/(b-a)); return t*t*(3-2*t); }
    static float Mix(float a,float b,float t)=>a+(b-a)*t;
    static float Hash(int x,int y){ uint h=(uint)(x*374761393+y*668265263+913); h=(h^h>>13)*1274126177; return ((h^h>>16)&0xffff)/65535f; }
    static float Noise(float x,float y,int px=0,int py=0)
    {
        int i=(int)Floor(x),j=(int)Floor(y); float u=x-i,v=y-j; u=u*u*(3-2*u); v=v*v*(3-2*v);
        int W(int k,int p)=>p>0?((k%p)+p)%p:k;
        float a=Hash(W(i,px),W(j,py)),b=Hash(W(i+1,px),W(j,py)),c=Hash(W(i,px),W(j+1,py)),d=Hash(W(i+1,px),W(j+1,py));
        return Mix(Mix(a,b,u),Mix(c,d,u),v);
    }
    static float Cloud(float x,float y)=>Noise(x,y)*.5f+Noise(x*2.1f+7,y*2.1f+3)*.3f+Noise(x*4.3f+1,y*4.3f+9)*.2f;

    /// <summary>Distance inside a rectangle with cut or rounded corners.</summary>
    static float Cut(float x,float y,float w,float h,float cut){ float a=Math.Min(x,w-x),b=Math.Min(y,h-y); return Math.Min(Math.Min(a,b),(a+b-cut)*.7071f); }
    static float Round(float x,float y,float w,float h,float r)
    {
        float qx=Abs(x-w/2)-w/2+r,qy=Abs(y-h/2)-h/2+r; return -(Sqrt(Math.Max(qx,0)*Math.Max(qx,0)+Math.Max(qy,0)*Math.Max(qy,0))+Math.Min(Math.Max(qx,qy),0)-r);
    }
    static float Dome(float d,float r)=>d>=r?0:Sqrt(1-d*d/(r*r));
    static float Seg(float x,float y,float ax,float ay,float bx,float by,out float t)
    { float dx=bx-ax,dy=by-ay; t=Clamp01(((x-ax)*dx+(y-ay)*dy)/(dx*dx+dy*dy)); float ex=x-ax-dx*t,ey=y-ay-dy*t; return Sqrt(ex*ex+ey*ey); }

    // Materials.
    static Color Iron(float x,float y)
    {
        float n=Cloud(x*.11f,y*.11f),s=Noise(x*.9f,y*.16f),rust=Step(.58f,.80f,Cloud(x*.06f+40,y*.07f+11));
        var c=new Color(.30f,.295f,.305f)*(.66f+.55f*n+.18f*(s-.5f)); return c.Lerp(new Color(.27f,.165f,.105f),rust*.55f);
    }
    static Color Wood(float along,float across,float seed)
    {
        float g=Noise(along*.035f+seed*9,across*.75f+seed*31)*.6f+Noise(along*.09f+seed*5,across*1.9f)*.4f,w=Cloud(along*.03f+seed*3,across*.08f+seed);
        var c=new Color(.335f,.195f,.118f).Lerp(new Color(.175f,.088f,.052f),Step(.30f,.72f,g)); c*=.70f+.55f*w; float crack=Step(.80f,.90f,Noise(along*.022f+seed*17,across*.55f+seed*7)); return Mul(c,1-.55f*crack);
    }
    static Color Bone(float along,float across)
    {
        float g=Noise(along*.05f,across*.9f)*.6f+Noise(along*.02f+4,across*.35f)*.4f; return new Color(.83f,.79f,.65f).Lerp(new Color(.50f,.43f,.29f),Step(.42f,.85f,g)*.8f);
    }
    static Spot Rivet(Spot s,float x,float y,float cx,float cy,float r)
    {
        float d=Sqrt((x-cx)*(x-cx)+(y-cy)*(y-cy)); if(d>r*1.45f) return s;
        if(d>r){ s.C=Mul(s.C,Mix(.35f,1,(d/r-1)/.45f)); return s; }
        s.H+=r*.8f*Dome(d,r); s.C=Mul(new Color(.36f,.35f,.355f),.95f); s.Gloss=.9f; return s;
    }

    static Image Render(int w,int h,Clay f)
    {
        int W=w*Fine,H=h*Fine; var data=new byte[W*H*4]; const int S=2; float step=1f/(Fine*S);
        var light=new Vector3(-.46f,-.70f,.55f).Normalized(); var half=(light+new Vector3(0,0,1)).Normalized();
        Parallel.For(0,H,y=>
        {
            for(int x=0;x<W;x++)
            {
                float r=0,g=0,b=0,a=0;
                for(int j=0;j<S;j++) for(int i=0;i<S;i++)
                {
                    float px=(x*S+i+.5f)*step,py=(y*S+j+.5f)*step; var s=f(px,py); if(s.A<=0) continue;
                    const float e=.35f; float dx=(f(px+e,py).H-f(px-e,py).H)/(2*e),dy=(f(px,py+e).H-f(px,py-e).H)/(2*e);
                    var n=new Vector3(-dx,-dy,1).Normalized(); float lit=Math.Max(0,n.Dot(light)),flat=light.Z;
                    float k=.42f+.58f*lit/flat; k=k>1?1+(k-1)*.85f:k; float spec=Pow(Math.Max(0,n.Dot(half)),26)*s.Gloss-Pow(half.Z,26)*s.Gloss*.8f;
                    r+=Clamp01(s.C.R*k+Math.Max(0,spec)*.55f)*s.A; g+=Clamp01(s.C.G*k+Math.Max(0,spec)*.53f)*s.A; b+=Clamp01(s.C.B*k+Math.Max(0,spec)*.50f)*s.A; a+=s.A;
                }
                int o=(y*W+x)*4; if(a>0){ r/=a; g/=a; b/=a; } data[o]=(byte)(r*255+.5f); data[o+1]=(byte)(g*255+.5f); data[o+2]=(byte)(b*255+.5f); data[o+3]=(byte)(a/(S*S)*255+.5f);
            }
        });
        var im=Image.CreateFromData(W,H,false,Image.Format.Rgba8,data); im.FixAlphaEdges(); im.GenerateMipmaps(); return im;
    }

    // ---- frames: the middle third repeats, so rivets keep their spacing at any size ----
    /// <summary>The riveted iron frame of the menus.</summary>
    static Spot IronFrame(float x,float y)
    {
        const float n=128,cut=15,band=10; float d=Cut(x,y,n,n,cut); if(d<0) return default;
        float a=Math.Min(x,n-x),b=Math.Min(y,n-y); if(d<1.1f) return new(0,Colors.Black);
        // Dented outer lip.
        float dent=Step(.70f,.9f,Noise(x*.12f+3,y*.12f+8))*1.1f*Step(5,2,d); d-=dent; if(d<1.1f) return new(0,Colors.Black);
        float corner=Math.Min((27-a)*.9f,(27-b)*.9f),plate=corner>0 && d<band+5?1:0,width=band+plate*4.4f;
        if(d>width+1.2f){ float s=.74f*(1-Step(width+1,width+10,d)); return new(0,Colors.Black,s); }
        if(d>width) return new(0,Colors.Black);
        float h=2.2f*Step(1,3.2f,d)*Step(width,width-2.2f,d)+plate*.9f+.5f*Cloud(x*.35f,y*.35f); var o=new Spot(h,Iron(x,y),1,.35f);
        if(plate>0 && (corner<1.6f)) o.C=Mul(o.C,.45f);
        float u=x>32&&x<96?((x-32)%32)-16:99,v=y>32&&y<96?((y-32)%32)-16:99;
        if(b<a && u<90) o=Rivet(o,u,b,0,6,2.1f); else if(a<b && v<90) o=Rivet(o,a,v,6,0,2.1f);
        return Rivet(o,a,b,14.2f,14.2f,3.1f);
    }
    /// <summary>Beams with iron nails, capped with iron at the corners: the windows of the console.</summary>
    static Spot WoodFrame(float x,float y)
    {
        const float n=128,band=12; float d=Cut(x,y,n,n,6); if(d<0) return default; if(d<1.1f) return new(0,Colors.Black);
        float a=Math.Min(x,n-x),b=Math.Min(y,n-y); bool flat=b<a;
        if(d>band+1.2f) return new(0,Colors.Black,.8f*(1-Step(band+1,band+9,d)));
        if(d>band) return new(0,Colors.Black);
        var c=flat?Wood(x,y,y<n/2?.31f:.77f):Wood(y,x,x<n/2?.53f:.12f); float g=c.R*5;
        var o=new Spot(2.4f*Step(1,3.4f,d)*Step(band,band-2.6f,d)+g*.55f,c,1,.08f);
        float miter=Abs(a-b); if(a<26 && b<26 && a+b<33){ o=new Spot(3.1f*Step(1,3,d)*Step(band,band-1.6f,d)*Step(33.5f,31.5f,a+b)+.4f*Cloud(x*.4f,y*.4f),Iron(x+50,y+20),1,.35f); if(a+b>31.6f) o.C=Mul(o.C,.4f); return Rivet(o,a,b,8.2f,8.2f,2.8f); }
        if(miter<.7f) o.C=Mul(o.C,.5f);
        float u=((flat?x:y)-32)%32-16; if((flat?x:y) is >32 and <96) o=flat?Rivet(o,u,b,0,6.4f,1.9f):Rivet(o,a,u,6.4f,0,1.9f); return o;
    }
    /// <summary>A shallow iron rim around a black well, as on the resource bar.</summary>
    static Spot WellFrame(float x,float y)
    {
        float d=Round(x,y,48,48,6.5f); if(d<0) return default; if(d<1) return new(0,Colors.Black);
        if(d<4.4f){ float t=(d-1)/3.4f; return new(1.9f*Sin(t*PI),Iron(x*1.3f,y*1.3f)*1.35f,1,.6f); }
        if(d<5.5f) return new(0,Colors.Black); return new(0,Colors.Black,.7f*(1-Step(5,11,d)));
    }
    /// <summary>The thin bright rim of tooltips and chosen boxes, in grey so it can take any colour.</summary>
    static Spot TipFrame(float x,float y)
    {
        float d=Round(x,y,48,48,6.5f); if(d<0) return default; if(d<1) return new(0,Colors.Black);
        if(d<3.9f){ float t=(d-1)/2.9f; return new(1.35f*Sin(t*PI),new Color(.86f,.86f,.86f),1,.5f); }
        if(d<4.9f) return new(0,Colors.Black); return new(0,Colors.Black,.5f*(1-Step(4.5f,9,d)));
    }
    /// <summary>Bevelled steel around command icons and cards.</summary>
    static Spot SteelFrame(float x,float y)
    {
        float d=Math.Min(Math.Min(x,48-x),Math.Min(y,48-y)); if(d<1) return new(0,Colors.Black);
        if(d<4.6f){ float t=(d-1)/3.6f; return new(2.1f*(t<.45f?t/.45f:1)*(t>.78f?(1-t)/.22f:1),new Color(.50f,.50f,.52f)*(.8f+.4f*Cloud(x*.2f,y*.2f)),1,.7f); }
        if(d<5.6f) return new(0,Colors.Black); return new(0,Colors.Black,.45f*(1-Step(5.6f,10,d)));
    }
    static Spot KeyFrame(float x,float y)
    {
        const float n=64; float d=Cut(x,y,n,n,9); if(d<0) return default; if(d<1) return new(0,Colors.Black);
        if(d<6.4f){ float t=(d-1)/5.4f; return new(2.3f*Step(0,.38f,t)*Step(1,.70f,t)+.4f*Cloud(x*.4f,y*.4f),Iron(x,y)*1.05f,1,.5f); }
        if(d<7.6f) return new(0,Colors.Black); return default;
    }
    /// <summary>Deep enamel with a lit rim, in grey so it can take any colour.</summary>
    static Spot KeyFace(float x,float y)
    {
        const float n=64; float d=Cut(x,y,n,n,3); if(d<0) return default; float k=.60f+.10f*Cloud(x*.10f,y*.10f);
        float edge=1-Step(.4f,2.8f,d); float side=y<n*.5f && Math.Min(x,n-x)>y?1.25f:y>n*.5f && Math.Min(x,n-x)>n-y?.62f:.86f; k=Mix(k,side,edge*.85f); k*=1+.20f*Step(30,6,y);
        return new(0,new Color(k,k,k),1,0);
    }
    /// <summary>A sunken leather tile with a skull pressed into it.</summary>
    static Spot SlotFrame(float x,float y)
    {
        float d=Round(x,y,48,48,3); if(d<0) return default; if(d<1) return new(0,Colors.Black);
        var c=new Color(.115f,.082f,.066f)*(.75f+.6f*Cloud(x*.16f,y*.16f)); float h=-2.6f*Step(1,5.5f,d); return new(h+.5f*Cloud(x*.5f,y*.5f),c,1,.10f);
    }

    // ---- skull ----
    static float Skull(float x,float y,out bool hole)
    {
        // Unit space, about -1..1 on both axes. Returns a height, 0 outside.
        float ax=Abs(x); hole=false; float h=0;
        float cr=Sqrt(x*x/(.62f*.62f)+(y+.28f)*(y+.28f)/(.56f*.56f)); h=Math.Max(h,Dome(cr,1));
        float ck=Sqrt((ax-.38f)*(ax-.38f)/(.24f*.24f)+(y-.12f)*(y-.12f)/(.18f*.18f)); h=Math.Max(h,.72f*Dome(ck,1));
        float jw=Mix(.40f,.24f,Clamp01((y-.1f)/.72f)); if(y>.02f && y<.80f && ax<jw) h=Math.Max(h,.62f*Sqrt(Math.Max(0,1-(ax/jw)*(ax/jw)))*Step(.82f,.70f,y));
        float tusk=Seg(ax,y,.30f,.52f,.40f,.98f,out float t1); float tr=.085f*(1-t1*.9f); if(tusk<tr) h=Math.Max(h,.75f*Dome(tusk,tr)+.1f);
        float horn=9; for(int i=0;i<5;i++){ float u0=i/5f,u1=(i+1)/5f; V2(u0,out float x0,out float y0); V2(u1,out float x1,out float y1); float q=Seg(ax,y,x0,y0,x1,y1,out float t); float r=.17f*(1-(u0+(u1-u0)*t)*.93f); if(q<r){ h=Math.Max(h,.8f*Dome(q,r)); horn=q; } }
        float ex=(ax-.25f)*.92f-(y+.10f)*.38f,ey=(y+.10f)*.92f+(ax-.25f)*.38f; if(ex*ex/(.19f*.19f)+ey*ey/(.12f*.12f)<1 && horn>8){ hole=true; h*=.25f; }
        if(y>.10f && y<.32f && ax<(y-.08f)*.42f){ hole=true; h*=.3f; }
        if(y>.44f && y<.70f && ax<.22f){ float q=(ax+.001f)%.10f; if(q>.082f || Abs(y-.57f)<.018f){ hole=true; h*=.55f; } }
        return h;
        static void V2(float u,out float hx,out float hy){ hx=.48f+.56f*Sin(u*1.9f); hy=-.52f+.18f*Sin(u*2.6f)-.62f*u*u; }
    }

    // ---- one-off pieces ----
    static Spot Planks(float x,float y)
    {
        // Eight planks of different widths; the grain repeats every 256 units.
        float[] edge={0,37,66,101,130,168,196,229,256}; x=((x%256)+256)%256; int i=0; while(x>=edge[i+1]) i++;
        float seam=Math.Min(x-edge[i],edge[i+1]-x),yy=((y%256)+256)%256,u=yy/256;
        var c=Wood(yy,x,.13f*i+.07f).Lerp(Wood(yy-256,x,.13f*i+.07f),Step(.86f,1,u)); c*=.62f+.22f*Hash(i,5);
        var s=new Spot(1.5f*Step(0,2.6f,seam)+c.R*4,c,1,.05f); if(seam<1.1f) s.C=Mul(c,.25f);
        float mid=(edge[i]+edge[i+1])/2,ny=40+Hash(i,2)*170; return Rivet(s,x,yy,mid,ny,2.0f);
    }
    /// <summary>The iron band along the top: plain rivets, then a plate with two pyramid studs.</summary>
    static Spot Beam(float x,float y)
    {
        const float h=20,period=160; x=((x%period)+period)%period; float d=Math.Min(y,h-y); if(d<1) return new(0,Colors.Black);
        float px=Abs(x-80),plate=px<31?1:0; float wrap=Step(142,160,x); var c=Iron(x,y).Lerp(Iron(x-period,y),wrap);
        var s=new Spot(2.4f*Step(1,4,d)+plate*1.6f*Step(31,29,px)+.4f*Cloud(x*.4f,y*.4f)*(1-wrap),c*(plate>0?1.12f:.95f),1,.4f);
        if(px>30 && px<32.2f) s.C=Mul(s.C,.35f);
        if(plate>0){ float qx=Abs(px-14.5f),qy=Abs(y-h/2),m=Math.Max(qx,qy); if(m<7.4f){ s.H=4.5f+(7.4f-m)*.95f; s.C=Iron(x+9,y+3)*1.3f; s.Gloss=.7f; } else if(m<8.3f) s.C=Mul(s.C,.4f); return s; }
        foreach(float at in new[]{12f,34f,126f,148f}) s=Rivet(s,x,y,at,h/2,2.2f); return s;
    }
    static Spot Tusk(float x,float y)
    {
        const float w=36,h=290; float t=1-y/h,mid=w*.5f+3.5f*Sin(t*3.0f)-1,r=14.2f*Pow(Math.Max(0,1-t),.62f)*(.94f+.06f*Cos(t*8))+.2f; float q=(x-mid)/r; if(Abs(q)>1) return default;
        foreach(float at in new[]{.10f,.46f,.72f})
        {
            float b=(y-h*(1-at)); float bw=at<.2f?9:6; if(Abs(b)<bw){ if(Abs(q)>.98f || Abs(b)>bw-1) return new(0,Colors.Black); var s=new Spot(r*.8f*Sqrt(Math.Max(.02f,1-q*q))+1.4f*Step(bw,bw-2.5f,Abs(b)),Iron(x+at*90,y)*1.05f,1,.6f); return Rivet(s,x,b,mid,0,2.2f); }
        }
        if((1-Abs(q))*r<1.1f) return new(0,new Color(.05f,.03f,.02f)); var c=Bone(y,x*1.2f+3*Sin(y*.03f)); c=Mul(c,Mix(1,.62f,Step(.72f,0,t)*.7f)); return new(r*.75f*Sqrt(Math.Max(.02f,1-q*q))+.5f*Noise(y*.06f,x*1.1f),c,1,.35f);
    }
    /// <summary>Four sharpened logs of a palisade, side by side.</summary>
    static Spot Stakes(float x,float y)
    {
        int i=(int)(x/32); float cx=i*32+16+4*(Hash(i,3)-.5f),top=3+7*Hash(i,7),r=10.5f+3.5f*Hash(i,4),neck=top+12+3*Hash(i,9); const float h=34;
        float half=y<neck?r*Step(-.25f,1,(y-top)/(neck-top)+.02f)*(y<top?0:1):r; half=y<neck?r*Clamp01((y-top)/(neck-top)):r; float q=(x-cx)/Math.Max(.01f,half); if(y<top || Abs(q)>1) return default; if((1-Abs(q))*half<1) return new(0,Colors.Black);
        if(y<neck+3-4*Math.Abs(q)){ var c=new Color(.70f,.57f,.36f)*(.65f+.55f*Noise(x*1.1f,y*.12f+i*9)); return new(half*.9f*(1-Abs(q))+.6f*Noise(x*1.1f,y*.12f),c,1,.12f); }
        var w=Wood(y,x,i*.21f+.4f)*.8f; if(y>h-9 && y<h-3){ w=Iron(x,y); return new(r*.7f*Sqrt(1-q*q)+1,w,1,.4f); } return new(r*.7f*Sqrt(1-q*q)+w.R*4,w,1,.06f);
    }
    /// <summary>An iron spearhead that points out from the left of a menu button.</summary>
    static Spot Arrow(float x,float y)
    {
        const float h=44; float cy=Abs(y-h/2),H=0; bool on=false;
        float tip=(x-2)/17; if(x>2 && x<19 && cy<tip*8.5f){ H=(tip*8.5f-cy)*.55f; on=true; }
        if(x>=19 && x<26){ float w=8.5f-(x-19)*.72f; if(cy<w){ H=(w-cy)*.6f; on=true; } }
        float barb=Seg(x,cy,20,9,31,14,out float t); float br=3.6f*(1-t*.55f); if(barb<br){ H=Math.Max(H,(br-barb)*.8f+.4f); on=true; }
        if(x>=24 && x<=46 && cy<4.6f){ H=Math.Max(H,4.2f*Sqrt(1-cy*cy/21.2f)); on=true; }
        if(!on) return default; var s=new Spot(H,Iron(x+20,y)*1.12f,1,.55f); if(H<.55f) s.C=Mul(s.C,.18f); return Rivet(s,x,y,24,h/2,3);
    }
    /// <summary>Two links of a heavy chain; it repeats downwards.</summary>
    static Spot Chain(float x,float y)
    {
        const float w=30,p=56; Spot best=default; float top=-1;
        for(int k=-1;k<=1;k++)
        {
            float yy=y-k*p; float d=Abs(Round(x-4,yy-1,22,33,10.5f)-3.8f); if(d<3.8f){ float H=3.6f*Dome(d,3.8f)+(yy<17?1.5f:-1.5f)+3; if(H>top){ top=H; best=new(H,Iron(x+k*7,y+9)*1.05f,1,.6f); if(d>3.1f) best.C=Mul(best.C,.15f); } }
            float q=Abs(x-w/2),e=yy-31; if(q<4 && e>-5 && e<30){ float H=3.2f*Sqrt(1-q*q/16)+(e<12?-1.6f:1.6f)+3; if(e<-3.6f || e>28.6f) H=0; if(H>top){ top=H; best=new(H,Iron(x+30,y)*.95f,1,.6f); if(q>3.2f) best.C=Mul(best.C,.15f); } }
        }
        return best;
    }
    static Clay SkullPiece(int size,bool pressed)=>(x,y)=>
    {
        float u=(x/size*2-1)*1.12f,v=(y/size*2-1)*1.08f-.10f; float h=Skull(u,v,out bool hole); if(h<=0) return default;
        if(pressed) return new(h*size*.10f,Mul(new Color(.15f,.115f,.095f),hole?.42f:1),Step(0,.18f,h),.1f);
        if(h<.10f) return new(0,new Color(.04f,.02f,.02f)); var c=Bone(v*40,u*30); if(hole) c=new Color(.07f,.02f,.02f);
        // A band of war paint over the brow.
        if(!hole && Abs(u)<.17f && v<-.18f && v>-.78f && Abs(Abs(u)-.05f)<.075f) c=c.Lerp(new Color(.55f,.05f,.04f),.85f);
        return new(h*size*.24f+.5f*Noise(x*.4f,y*.4f),c,1,.3f);
    };

    static readonly Dictionary<string,(int W,int H,Clay F)> pieces=new()
    {
        ["iron"]=(128,128,IronFrame),["wood"]=(128,128,WoodFrame),["well"]=(48,48,WellFrame),["tip"]=(48,48,TipFrame),["steel"]=(48,48,SteelFrame),
        ["key"]=(64,64,KeyFrame),["face"]=(64,64,KeyFace),["slot"]=(48,48,SlotFrame),["planks"]=(256,256,Planks),["beam"]=(160,20,Beam),["tusk"]=(36,290,Tusk),
        ["stakes"]=(128,34,Stakes),["arrow"]=(48,44,Arrow),["chain"]=(30,56,Chain),["skull"]=(96,96,SkullPiece(96,false)),["mark"]=(64,64,SkullPiece(64,true))
    };
    static Font letters,small;
    static Font Nexon(string file)=>new FontVariation{BaseFont=GD.Load<Font>("res://Art/"+file),Fallbacks=new Godot.Collections.Array<Font>{GD.Load<Font>("res://Art/Galmuri.ttf")}};
    /// <summary>Titles, names and figures: Nexon Warhaven, a hard-edged battlefield face.</summary>
    public static Font Letters()=>letters??=Nexon("NexonWarhaven.ttf");
    /// <summary>Small print: Nexon Lv.2 Gothic stays clear below twenty points.</summary>
    public static Font Small()=>small??=Nexon("NexonLv2Gothic.ttf");
    public static Font Face(int size)=>size>=20?Letters():Small();
    static readonly Dictionary<string,Texture2D> ready=new();
    public static Texture2D Get(string name)
    {
        if(ready.TryGetValue(name,out var t)) return t; string path=Folder+name+".res"; t=ResourceLoader.Exists(path)?GD.Load<Texture2D>(path):null;
        if(t==null){ var(w,h,f)=pieces[name]; t=ImageTexture.CreateFromImage(Render(w,h,f)); } return ready[name]=t;
    }
    public static bool BakeAll()
    {
        if(!OS.GetCmdlineUserArgs().Contains("--ui-bake")) return false; string dir=ProjectSettings.GlobalizePath(Folder); DirAccess.MakeDirRecursiveAbsolute(dir);
        var look=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--ui-look="));
        foreach(var(name,p) in pieces){ var im=Render(p.W,p.H,p.F); if(look!=null) im.SavePng(look[10..]+"/"+name+".png"); var err=ResourceSaver.Save(ImageTexture.CreateFromImage(im),Folder+name+".res",ResourceSaver.SaverFlags.Compress); GD.Print($"{name} {p.W}x{p.H} {err}"); }
        return true;
    }
}

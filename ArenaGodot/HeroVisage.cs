using Godot;
using System;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;

// The human face. The features sit in the head rather than on it: a smooth mask, almond
// eyes cut into lids that lie flush with the cheek, a low nose bridge and small lips.
// Lashes, brows and lip colour are laid on the finished surface, as on a hand-painted model.
public sealed partial class HeroHeads
{
    /// <summary>Depth of the surface at (x,y), looking from the front.</summary>
    static float FrontOf(Func<V,float> f,float x,float y)
    {
        float z=.24f; for(int i=0;i<90 && z>0;i++){ float d=f(P(x,y,z)); if(d<.0004f) break; z-=Max(.0005f,d*.8f); } return z;
    }
    /// <summary>male 0..1 squares the jaw; rough 0..1 weathers it; gaunt hollows the cheeks.</summary>
    void Visage(float male,float rough,float gaunt)
    {
        bool ghoul=s.Eye==0x0169ff6a,tusk=s.Marks.HasFlag(LookMark.Tusks); float M(float f,float m)=>Mix(f,m,male); float jaw=(1+.05f*rough)*(tusk?1.06f:1);
        const float R=.036f; V eye=P(M(.0475f,.0475f),0,.0805f); float wide=M(.0272f,.0252f),up=M(.0158f,.0116f)-.0012f*rough,low=M(.0100f,.0078f),tilt=M(.0034f,.0022f);
        float U(float x)=>(x-eye.X)/wide;
        float Hi(float x){ float u=U(x); return up*(1-Pow(Abs(u),2.6f))+tilt*u; } float Lo(float x){ float u=U(x); return -low*(1-Pow(Abs(u),2.1f))+tilt*u; }
        float Skull(V p)
        {
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.040f,-.017f),P(M(.129f,.134f),M(.160f,.166f),M(.151f,.155f)));
            d=Join(d,Ball(p,P(0,-.022f,.028f),P(M(.090f,.097f),M(.118f,.126f),.098f)),.03f);
            d=Join(d,Rod(q,P(M(.069f,.086f)*jaw,-.056f,.004f),P(M(.009f,.017f),M(-.124f,-.138f),M(.086f,.088f)),M(.024f,.030f)*jaw,M(.020f,.024f)),M(.045f,.035f));
            d=Join(d,Ball(p,P(0,M(-.127f,-.141f),M(.092f,.095f)),P(M(.019f,.026f),.018f,.020f)),.024f);
            d=Join(d,Ball(q,P(.057f,-.030f,.078f),P(.036f,.032f,.036f)),.03f); d=Join(d,Ball(q,P(.040f,-.068f,.068f),P(.036f,.036f,.038f)),.03f);                     // cheekbone
            if(gaunt>0) d=Carve(d,Ball(q,P(.088f,-.078f,.098f),P(.028f,.036f,.022f)*(.5f+.6f*gaunt)),.03f);
            d=Join(d,Rod(q,P(.084f,.034f,.092f),P(.020f,.028f,.121f),M(.006f,.011f)+.004f*rough,M(.007f,.012f)+.004f*rough),.022f); // brow
            d=Carve(d,Ball(q,P(eye.X-.002f,.003f,.148f),P(.037f,.024f,.032f)),.022f);               // the socket
            d=Join(d,Rod(p,P(0,M(.012f,.026f),M(.116f,.120f)),P(0,M(-.035f,-.040f),M(.1335f,.1395f)+.004f*rough),M(.0065f,.0088f)+.002f*rough,M(.0082f,.0108f)+.0025f*rough),.016f);
            d=Join(d,Ball(p,P(0,M(-.0385f,-.0435f),M(.1365f,.1425f)+.005f*rough),P(M(.0105f,.0135f)+.003f*rough,.0095f,.0105f)),.008f);
            d=Join(d,Ball(q,P(M(.0098f,.0135f)+.003f*rough,M(-.0425f,-.0485f),M(.1265f,.1300f)+.003f*rough),P(.0072f+.002f*rough,.0058f,.0090f)),.006f);
            float my=M(-.0745f,-.0835f);
            d=Join(d,Ball(p,P(0,my-.002f,.086f),P(.040f,.032f,.0330f)),.034f);
            d=Join(d,Rod(q,P(0,my+.0052f,.1178f),P(M(.0175f,.021f),my+.0018f,.108f),M(.0044f,.0032f),.0016f),.006f);
            d=Join(d,Rod(q,P(0,my-.0056f,.1168f),P(M(.0135f,.017f),my-.0030f,.109f),M(.0056f,.0044f),.0026f),.006f);
            d=Carve(d,Rod(q,P(0,my-.0002f,.1255f),P(M(.0190f,.0235f),my+.0016f,.1125f),.0016f,.0010f),.0028f);
            if(rough>.5f) d=Carve(d,Rod(q,P(.024f,-.044f,.134f),P(.043f,-.082f,.116f),.0014f,.001f),.010f);
            if(PlainEars) d=HumanEar(d,q*P(M(1.08f,1.02f),M(1.1f,1),1));
            return d;
        }
        float Cut(V p)
        {
            float x=Abs(p.X),d=Skull(p); if(p.Z<.05f) return d;
            // Lids wrap the eyeball and fade into the socket; the almond is then cut through them.
            float lid=p.DistanceTo(P(Sign(p.X)*eye.X,0,eye.Z))-R-.0030f; d=Join(d,Max(lid,Max(Abs(x-eye.X)-wide*1.12f,Abs(p.Y)-.019f)),.007f);
            return Carve(d,Max(Max(p.Y-Hi(x),Lo(x)-p.Y),.06f-p.Z),.0022f);
        }
        float my0=M(-.0745f,-.0835f); uint lipc=male>.5f?0x86605au:0xa65058u;
        m.Clay(Cut,P(-.175f,-.185f,-.19f),P(.175f,.225f,.18f),.0033f,Skin,(p,n,c)=>
        {
            float x=Abs(p.X),y=p.Y; c=c.Lerp(Hex(0x9c8c80),.25f*Smooth(.1f,1,n.Y*.6f+n.Z*.5f)).Lerp(Hex(0x64545a),.22f*Smooth(.1f,.9f,-n.Y)); if(p.Z<.04f) return c;
            float B(float a,float b,float w,float h)=>Exp(-((x-a)*(x-a)/(w*w)+(y-b)*(y-b)/(h*h)));
            c=c.Lerp(Hex(0xb07468),M(.42f,.24f)*B(.062f,-.034f,.022f,.014f)+.30f*B(0,-.042f,.012f,.010f));
            float u=U(x); if(Abs(u)<1.25f)
            {
                float edge=Min(1,1.25f-Abs(u))*4; edge=Min(1,edge);
                c=c.Lerp(Hex(ghoul?0x2e262cu:0x6a4a4cu),edge*(M(.45f,.40f)+.3f*(ghoul?1:0))*Smooth(.013f,.001f,y-Hi(x))*Smooth(-.004f,.001f,y-Hi(x)));      // lid
                c=c.Lerp(Hex(0x5a3c3e),edge*.55f*Bell(y-Hi(x)-.0068f,.0016f));                                                                       // crease
                c=c.Lerp(Hex(ghoul?0x3a3036u:0x7a5656u),edge*(ghoul?.9f:.28f)*Bell(y-Lo(x)+.003f,.0035f));
            }
            c=c.Lerp(Hex(0x4a3032),.75f*Exp(-(Pow((x-M(.0068f,.009f))/.0032f,2)+Pow((y-M(-.0465f,-.053f))/.0020f,2))));                                     // nostrils
            float half=M(.0190f,.0235f); if(x<half)
            {
                float t=x/half,top=my0+M(.0098f,.0078f)*(1-t*t)-.0020f*Bell(x,.0035f),bot=my0-M(.0112f,.0088f)*(1-t*t);
                float lip=Smooth(top+.0012f,top-.0006f,y)*Smooth(bot-.0014f,bot+.0008f,y); c=c.Lerp(Hex(ghoul?0x4a3a40u:lipc),lip*M(.55f,.35f));
                c=c.Lerp(Hex(0x4a2428),Bell(y-my0,.0013f)*.85f*Smooth(1,.8f,t));
            }
            if(male>.5f && !ghoul && rough>.3f && y<-.05f) c=c.Lerp(Hex(0x5c5452),.26f*rough*Smooth(-.06f,-.09f,y));
            return c;
        });
        // Lips are laid on as their own thin strokes, so thinning never smears them.
        float half0=M(.0200f,.0262f),smile=M(.0022f,.0006f); float Lx(float x,float y)=>FrontOf(Skull,Abs(x),y);
        if(!ghoul)
        {
            var upper=new Mat(male>.5f?0x8a6258u:0xa84c54u,0,.18f,0,0,0,0,male>.5f?1:0); var lower=new Mat(male>.5f?0x93695fu:0xc0646au,0,.45f,0,0,0,0,male>.5f?1:0);
            m.Sweep(Trace(17,t=>{ float x=Mix(-half0,half0,t),k=Abs(x)/half0,y=my0+.0030f*(1-k*k)-.0012f*Bell(x,.0032f)+smile*k*k; return P(x,y,Lx(x,y)+.0002f); }),TaperRow(17,t=>{ float k=Abs(t*2-1); return M(.0036f,.0028f)*(1-Pow(k,2.4f))*(1-.16f*Bell(k,.12f)); }),upper,7,.55f,Z);
            m.Sweep(Trace(15,t=>{ float x=Mix(-half0*.86f,half0*.86f,t),k=Abs(x)/(half0*.86f),y=my0-.0044f*(1-k*k)+smile*.8f*k*k; return P(x,y,Lx(x,y)+.0004f); }),TaperRow(15,t=>M(.0048f,.0036f)*(1-Pow(Abs(t*2-1),2.2f))),lower,7,.6f,Z);
            m.Sweep(Trace(17,t=>{ float x=Mix(-half0,half0,t),k=Abs(x)/half0,y=my0+.0002f-.0008f*Bell(x,.004f)+smile*k*k*1.05f; return P(x,y,Lx(x,y)+.0020f*(1-k*k)+.0008f); }),TaperRow(17,t=>.0011f*(1-.6f*Pow(Abs(t*2-1),3))),new Mat(0x4a1f24,0,.1f),5,.8f,Z);
        }
        // Eyes: painted, with a shadow from the upper lid, a bright lower iris and two lights.
        uint ic=s.Eye&0xffffff; bool glow=(s.Eye>>24&1)!=0;
        if(!glow && ic==0x2b1f1a){ uint h=s.HairColor; ic=(h>>16&255)+(h>>8&255)>300?0x3f7fc0u:(h&255)>40?0x4a7a4au:0x7a4a26u; }
        Color dark=Hex(Shade(ic,.36f)),mid=Hex(ic),lit=Hex(Lift(Lift(Shade(ic,1.35f)))); float iris=M(.0118f,.0092f);
        foreach(int side in Sides)
        {
            V e=P(side*eye.X,0,eye.Z); var v=new System.Collections.Generic.List<V>(); var f=new System.Collections.Generic.List<int[]>(); const int A=30,N=40;
            for(int i=0;i<A;i++) for(int j=0;j<N;j++){ float a=Mix(.012f,1.05f,Pow(i/(A-1f),1.25f)),b=j*Tau/N; v.Add(e+P(Sin(a)*Cos(b),Sin(a)*Sin(b),Cos(a))*R); }
            Grid(f,A,N,false,true); var cap=new int[N]; for(int j=0;j<N;j++) cap[j]=j; f.Add(cap); var tail=new int[N]; for(int j=0;j<N;j++) tail[j]=(A-1)*N+j; f.Add(tail);
            float ix=side*eye.X-side*.0012f,iy=M(.0022f,.0010f);
            m.Emit(v,f,new Mat(0xe6dcd2,0,.55f,glow?.35f:.12f),180,(p,_,c)=>
            {
                float dx=p.X-ix,dy=p.Y-iy,r=Sqrt(dx*dx+dy*dy)/iris; c=c.Lerp(Hex(0x8a6e74),.75f*Smooth(up-.0075f,up-.001f,p.Y));
                if(r<1.12f)
                {
                    var k=dark.Lerp(mid,Smooth(.55f,-.35f,dy/iris)).Lerp(lit,.85f*Smooth(-.1f,-.75f,dy/iris)*Smooth(1,.7f,r)); if(r<.42f) k=glow?mid.Lerp(Colors.White,.5f):Hex(0x120c10); else if(r>.84f) k=k.Lerp(Hex(0x1a1014),.8f*Smooth(.84f,.95f,r));
                    c=k.Lerp(c,Smooth(1,1.12f,r));
                }
                if(Pow((p.X-ix+.0042f)/.0030f,2)+Pow((dy-.0040f)/.0034f,2)<1) return Colors.White;
                return Pow((p.X-ix-.0040f)/.0017f,2)+Pow((dy+.0046f)/.0017f,2)<1?new Color(.95f,.95f,1):c;
            },0);
            // Lash line, its flick, and a faint lower lash.
            float Zl(float x,float y)=>eye.Z+Sqrt(Max(0,(R+.0030f)*(R+.0030f)-(x-eye.X)*(x-eye.X)-y*y)); var ink=new Mat(male>.5f?0x2a1c1cu:0x140e12u,0,.2f);
            float a0=eye.X-wide*.93f,a1=eye.X+wide*1.0f;
            m.Sweep(Trace(13,t=>{ float x=Mix(a0,a1,t),y=Hi(x)+.0002f; return P(side*x,y,Zl(x,y)+.0004f); }),TaperRow(13,t=>M(.0021f,.0013f)*(.35f+.65f*Sin(PI*Min(1,t*.72f+.12f)))),ink,6,.8f);
            if(male<.5f) m.Sweep(new[]{P(side*(a1-.006f),Hi(a1-.006f),Zl(a1-.006f,0)+.0008f),P(side*(a1+.001f),tilt+.0022f,Zl(a1,0)+.0010f),P(side*(a1+.0062f),tilt+.0060f,Zl(a1+.004f,0)-.0008f)},new[]{.0019f,.0017f,.0003f},ink,6,.7f,null,8);
            // Brow: a flat, tapering stroke that follows the forehead.
            var bm=new Mat(s.HairColor==0?0x2a1c18u:Shade(s.HairColor,(s.HairColor>>16&255)>144?.62f:.85f),0,.12f);
            float b0=M(.0165f,.0150f),b1=M(.080f,.082f),by=M(.0345f,.0265f)-.002f*rough,arch=M(.0085f,.0055f),slope=ghoul?.22f:M(.02f,.12f);
            m.Sweep(Trace(13,t=>{ float x=Mix(b0,b1,t),y=by+arch*Sin(PI*Pow(t,.8f)*.95f)+slope*(x-b0)*.35f-.004f*t*t; return P(side*x,y,FrontOf(Skull,x,y)+.0008f); }),
                TaperRow(13,t=>(M(.0040f,.0058f)+.0014f*rough)*(t<.12f?.6f+3.3f*t:1-.82f*Pow((t-.12f)/.88f,1.6f))),bm,7,.42f,Z);
            if(tusk) m.Sweep(new[]{P(side*.021f,my0-.010f,.113f),P(side*.025f,my0+.002f,.127f),P(side*.027f,my0+.019f,.127f)},new[]{.0062f,.0056f,.0008f},Bone,8,1,null,8);
        }
        if(ghoul) Fangs(t=>P(Mix(-.02f,.02f,t),my0+.002f,.122f-.05f*Pow(t-.5f,2)),5,.012f,.0042f);
    }
    static float[] TaperRow(int n,Func<float,float> f){ var r=new float[n]; for(int i=0;i<n;i++) r[i]=Max(.0003f,f(i/(n-1f))); return r; }
    static float Sign(float x)=>x<0?-1:1;
}

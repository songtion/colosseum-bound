using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;

// Ears, horns and hair for HeroHeads. Hair is built from broad clumps, not strands: each has an
// arched, grooved back and a painted dark root, band of light and pointed tip.
public sealed partial class HeroHeads
{
    void EarPair()
    {
        if(s.Gear is "Hood" && s.Ears is LookEars.Small) return;
        foreach(int q in Sides) switch(s.Ears)
        {
            case LookEars.Elf: case LookEars.Small: case LookEars.Goblin:
            {
                var(len,rise,back,wide)=s.Ears switch{LookEars.Elf=>(.17f,.105f,-.1f,.04f),LookEars.Goblin=>(.27f,.055f,-.05f,.066f),_=>(.075f,.045f,-.055f,.036f)};
                float x0=s.Face is LookFace.Human?.128f:.135f;
                V Ear(float u,float v)
                {
                    float a=(u-.5f)*2,w=wide*Pow(Max(0,1-v),.7f)*(1+.9f*v)+.001f;
                    return P(q*(x0+len*v-.01f*a*a),rise*v+.02f*v*v+a*w,back*v-.03f*(1-a*a)*(1-.6f*v)+.012f*a);
                }
                m.Shell(Ear,11,12,.009f,Skin,P(q*(x0+len*.5f),.05f,.4f));
                m.Sweep(Trace(10,t=>Ear(1,t*.97f)+Z*.003f),new[]{.0075f,.002f},Skin,6);
                if(s.Ears!=LookEars.Small) foreach(float t in q>0?new[]{.28f,.42f}:new[]{.35f}){ V p=Ear(0,t); m.Sweep(Trace(11,k=>p+P(0,-.009f+.014f*Cos(k*Tau),.014f*Sin(k*Tau))),new[]{.004f,.004f},Gold,6); }
                break;
            }
            case LookEars.Cat: case LookEars.Fox: case LookEars.Wolf:
            {
                float tall=s.Ears==LookEars.Cat?.115f:s.Ears==LookEars.Fox?.155f:.135f; V c=P(q*.084f,.15f,0),up=P(q*.34f,1,-.08f).Normalized(),side=up.Cross(Z).Normalized()*q;
                V Cup(float u,float v){ float a=(u-.5f)*3.9f,w=.05f*(1-Pow(Math.Clamp(v,0,1),1.35f))+.0012f; return c+up*(tall*v)+side*(Sin(a)*w)-Z*(Cos(a)*w*.75f)+Z*.012f*v; }
                m.Shell(Cup,16,11,.008f,hair,c+up*tall*.4f+Z*.3f);
                m.Shell((u,v)=>Cup(Mix(.13f,.87f,u),v*.9f)+Z*.007f,10,8,.004f,new Mat(s.Ears==LookEars.Fox?0xe8dcc6u:0xa8706au,0,.1f),c+up*tall*.4f+Z*.3f);
                for(int i=0;i<4;i++){ V o=c+side*(.014f*(i-1.5f))-Z*.004f; m.Sweep(new[]{o,o+up*.04f+Z*.02f,o+up*.08f+Z*.014f},new[]{.009f,.0075f,.0008f},new Mat(Lift(Lift(hair.Hex)),0,.1f,0,0,0,0,hair.Slot),5,.6f,null,6,2,.12f); }
                break;
            }
            case LookEars.Rabbit:
            {
                V Long(float u,float v)
                {
                    float a=(u-.5f)*3.7f,w=.034f*Pow(Sin(PI*Math.Clamp(.13f+.87f*v,0,.999f)),.6f)+.001f; V o=P(q*(.056f+.075f*v+.02f*Sin(v*3)),.165f+.3f*v,-.015f-.09f*v*v);
                    return o+P(Sin(a)*w,0,-Cos(a)*w*.7f);
                }
                m.Shell(Long,14,18,.008f,hair,P(q*.09f,.3f,.3f)); m.Shell((u,v)=>Long(Mix(.15f,.85f,u),Mix(.03f,.93f,v))+Z*.006f,9,14,.004f,new Mat(0xd49a96,0,.1f),P(q*.09f,.3f,.3f));
                break;
            }
            case LookEars.Bear:
            {
                V c=P(q*.112f,.165f,-.01f); m.Dome(c-Z*.012f,P(q*.25f,.3f,1),.046f,hair,.7f,16); m.Dome(c+P(q*.004f,.004f,.014f),P(q*.25f,.2f,1),.027f,new Mat(Shade(hair.Hex,.5f),0,.1f,0,0,0,0,hair.Slot),.4f,12);
                m.Sweep(Trace(15,t=>c+P(Sin(t*Tau)*.036f,Cos(t*Tau)*.036f,.008f)),new[]{.013f,.013f},hair,7); break;
            }
        }
    }

    /// <summary>Horn with growth rings through a few control points.</summary>
    void Ridged(V[] keys,float r0,float r1,Mat mat,int rings)
    {
        int n=keys.Length,k=rings*4; float K(float t,Func<V,float> f)=>Curve(t*(n-1),keys.Select((p,i)=>((float)i,f(p))).ToArray());
        var pts=Trace(k,t=>P(K(t,p=>p.X),K(t,p=>p.Y),K(t,p=>p.Z)));
        m.Sweep(pts,Enumerable.Range(0,k).Select(i=>{ float t=i/(k-1f); return Mix(r0,r1,Pow(t,.85f))*(1+(i%4 is 1 or 2?.07f:0)*(1-t)); }).ToArray(),mat,12,1,null,0,2,.03f,60);
    }
    void HornPair()
    {
        foreach(int q in Sides) switch(s.Horns)
        {
            case LookHorns.Curl: Ridged(new[]{P(q*.058f,.135f,.07f),P(q*.082f,.205f,.05f),P(q*.108f,.245f,-.02f),P(q*.122f,.23f,-.1f),P(q*.13f,.17f,-.145f),P(q*.142f,.12f,-.13f)},.025f,.003f,Horn,12); break;
            case LookHorns.Ram: Ridged(new[]{P(q*.075f,.13f,.045f),P(q*.13f,.185f,-.01f),P(q*.18f,.15f,-.085f),P(q*.2f,.05f,-.105f),P(q*.2f,-.045f,-.04f),P(q*.2f,-.055f,.05f),P(q*.215f,0,.095f)},.038f,.005f,Horn,16); break;
            case LookHorns.Bull:
            {
                float o=s.Gear=="Helm"?.03f:0; Ridged(new[]{P(q*(.12f+o),.1f,-.005f),P(q*(.2f+o),.115f,.01f),P(q*(.268f+o),.165f,.045f),P(q*(.285f+o),.24f,.085f),P(q*(.268f+o),.305f,.115f)},.037f,.003f,Pale,10);
                if(o>0) m.Lathe(new[]{(-.02f,.044f),(0,.05f),(.018f,.044f)},Gold,18,P(q*.17f,.105f,0),Turn(Z,-q*PI/2)); break;
            }
            case LookHorns.Spike:
                for(int i=0;i<3;i++) m.Sweep(new[]{P(q*(.055f+.028f*i),.145f-.03f*i,-.01f-.045f*i),P(q*(.075f+.042f*i),.2f-.03f*i,-.055f-.055f*i),P(q*(.085f+.052f*i),.25f-.028f*i,-.125f-.06f*i)},new[]{.022f-.003f*i,.015f,.001f},Horn,9,1,null,10);
                break;
        }
    }

    // ---- the clump --------------------------------------------------------
    static readonly V Pate=P(0,.036f,-.016f);
    V Cap0=>P((s.Fem?.139f:.146f)*(s.Face==LookFace.Human || s.Fem?Math.Clamp(s.Art.Face.Head.Broad*s.Art.Face.Head.Fore,.96f,1.12f):1),.17f,.16f);   // hair follows a wide forehead
    static V Dir(float a,float e)=>P(Sin(a)*Sin(e),Cos(e),Cos(a)*Sin(e));
    V On(V d,float up=0){ d=d.Normalized(); return Pate+d*(Cap0+V.One*up); }
    /// <summary>Point over the scalp: azimuth from the face, angle down from the crown.</summary>
    V Scalp(float a,float e,float up=0)=>On(Dir(a,e),up);
    /// <summary>Point on the upright column hanging hair follows below the ears.</summary>
    V Col(float a,float y,float r=0)=>P(Sin(a)*((s.Fem?.137f:.146f)+r),y,Cos(a)*(.152f+r)-.014f);
    void Lock(V a,V b,V c,V d,float r,int k=9)=>m.Sweep(new[]{a,b,c,d},new[]{r*.22f,r,r*.8f,.0012f},hair,7,.55f,(b-Pate).Normalized(),k,2,.13f);
    /// <summary>A smooth line through the keys, sampled at even distances.</summary>
    static V[] Even(V[] keys,int n)
    {
        var a=Enumerable.Range(0,keys.Length).Select(i=>(float)i).ToArray(); (float,float)[] K(Func<V,float> f)=>keys.Select((k,i)=>(a[i],f(k))).ToArray();
        var kx=K(k=>k.X); var ky=K(k=>k.Y); var kz=K(k=>k.Z); int d=n*5; var fine=Enumerable.Range(0,d).Select(i=>{ float t=i*(keys.Length-1f)/(d-1); return P(Curve(t,kx),Curve(t,ky),Curve(t,kz)); }).ToArray();
        var run=new float[d]; for(int i=1;i<d;i++) run[i]=run[i-1]+fine[i].DistanceTo(fine[i-1]);
        var o=new V[n]; int j=0; for(int i=0;i<n;i++){ float want=run[^1]*i/(n-1f); while(j<d-2 && run[j+1]<want) j++; o[i]=fine[j].Lerp(fine[j+1],Math.Clamp((want-run[j])/Max(run[j+1]-run[j],1e-6f),0,1)); }
        return o;
    }
    /// <summary>One broad clump. `wide` is half its width, `root` the share of it at the start, `blunt` keeps
    /// the end from coming to a point, `band` places the painted light, `roll` twists it along its length.</summary>
    void Clump(V[] keys,float wide,float thick=.36f,float root=.6f,float blunt=0,float band=.42f,Mat mat=null,V? centre=null,int ridges=3,float roll=0,int n=0)
    {
        V c0=centre??Pate; mat??=hair; if(n==0) n=Math.Clamp(5+keys.Length*2,8,26); var line=Even(keys,n); int T=wide<.013f?7:11; const int B=4;
        var v=new List<V>(); var f=new List<int[]>(); var dye=new List<Color>(); float phase=Rand(0,Tau),tone=1+Rand(-.15f,.13f);
        Color low=Hex(Shade(mat.Hex,.40f)),mid=Hex(mat.Hex),lit=Hex(Lift(Lift(Lift(mat.Hex))));
        for(int i=0;i<n;i++)
        {
            float t=i/(n-1f); V al=(line[Math.Min(i+1,n-1)]-line[Math.Max(i-1,0)]).Normalized(),q=line[i]-c0; if(q.Y<0) q.Y*=Smooth(.16f,0,-q.Y)*.6f;
            V o=(q-al*q.Dot(al)).Normalized(),side=al.Cross(o).Normalized(); if(roll!=0){ var r=Turn(al,roll*t); o=r*o; side=r*side; }
            float w=wide*Mix(root,1,Smooth(0,.32f,t))*(t<.45f?1:Mix(Pow(Max(0,1-Pow((t-.45f)/.55f,1.8f)),.85f),1-.35f*Smooth(.6f,1,t),blunt))+.0007f,h=w*thick*Mix(.55f,1,Smooth(0,.25f,t))+.0006f;
            for(int j=0;j<T+B;j++)
            {
                bool top=j<T; float x=top?-1+2f*j/(T-1):.72f-1.44f*(j-T)/(B-1f),ridge=.5f+.5f*Cos(x*PI*ridges+phase+t*1.3f),sag=x*x*w*w*3.1f;
                v.Add(line[i]+side*(x*w)+o*((top?h*Pow(Max(0,1-x*x),.55f)*(.80f+.20f*ridge):-h*.3f*(1-x*x))-sag));
                Color c=low.Lerp(mid,.30f+.70f*Smooth(-.08f,.34f,t)); c=c.Lerp(lit,(.26f+.42f*ridge)*Bell(t-band,.18f)*(1-.6f*x*x)); c=c.Lerp(lit,.20f*Smooth(.62f,1,t)*ridge);
                float k=tone*(.76f+.27f*ridge)*(1-.26f*x*x*x*x)*(top?1:.55f); dye.Add(new Color(c.R*k,c.G*k,c.B*k));
            }
        }
        Grid(f,n,T+B,false,true); Cap(v,f,0,T+B); Cap(v,f,(n-1)*(T+B),T+B); Emit(v,f,mat with{Low=0,High=0},wide<.013f?70:58,dye);
    }
    void Emit(List<V> v,List<int[]> f,Mat mat,float angle,List<Color> dye)=>m.Emit(v,f,mat,angle,null,0,dye);

    // ---- layers of clumps --------------------------------------------------
    /// <summary>How far down the scalp hair grows, by azimuth from the face.</summary>
    float Hem(float a){ a=Abs(Mathf.Wrap(a,-PI,PI)); return s.Fem?Curve(a,(0,.99f),(.6f,1.05f),(1,1.2f),(1.35f,1.5f),(1.9f,1.72f),(PI,1.95f)):Curve(a,(0,.90f),(.5f,.88f),(.9f,1.04f),(1.25f,1.45f),(1.8f,1.7f),(PI,1.95f)); }
    /// <summary>Dark mass under the clumps, so no scalp shows between them. It thins out towards the hairline.</summary>
    void Under(float grow=0,float lift=0)=>m.Clay(p=>{ float over=p.Y-(.055f+lift+(s.Fem?.52f:.62f)*p.Z); return Max(Max(Ball(p,Pate,Cap0+V.One*(grow+.001f)),flesh(p)-.0015f-.045f*Smooth(0,.09f,over)),-over); },P(-.19f,-.1f,-.22f),P(.19f,.25f,.18f),.0085f,new Mat(Shade(hair.Hex,.56f),0,.12f,.30f,0,0,0,hair.Slot));
    /// <summary>The skin at the hairline, where combed-back clumps take root.</summary>
    V Root(V d,float up=0){ d=d.Normalized(); float r=.26f; for(int i=0;i<90 && r>.01f;i++){ float k=flesh(Pate+d*r); if(k<.0004f) break; r-=Max(.0005f,k*.8f); } return Pate+d*(r+up); }
    /// <summary>Hair clipped to the skin: a thin painted cap over the true skull.</summary>
    void Shaven(float dark=.62f,float hem=0,Func<V,bool> keep=null)
    {
        var skin=Hex(s.Skin); var h=Hex(Shade(hair.Hex,.8f)); var c=part==HeadPart.All?skin.Lerp(h,dark):h;
        m.Clay(p=>Max(flesh(p)-(part==HeadPart.All?.0032f:.0068f),.058f+hem+.56f*p.Z-.30f*Smooth(.05f,-.02f,p.Z)*.12f-p.Y),P(-.16f,-.09f,-.2f),P(.16f,.22f,.16f),part==HeadPart.All?.007f:.0055f,new Mat(((uint)c.R8<<16)|((uint)c.G8<<8)|(uint)c.B8,0,.1f,0,5,0,0,hair.Slot),null,keep);
    }
    /// <summary>Clumps fall from a parting to both sides; `tail` carries each on past the hairline.</summary>
    void Parted(float px,int n,float wide,float puff,Func<int,float,float,V,V[]> tail,float from=.34f,float blunt=0,int only=0,float band=.40f)
    {
        n=Math.Max(5,n-2); wide*=1.24f; for(int layer=0;layer<2;layer++) foreach(int q in Sides) for(int i=0;i<n-layer && (only==0 || only==q);i++)
        {
            float t=(i+.5f*layer)/(n-1f),a=q*Mix(from,PI-.07f,t)+Rand(-.03f,.03f),e=Mix(.64f,-1.08f,Pow(t,.8f)); V d0=P(px/.14f+q*(.03f+.03f*layer),Cos(e),Sin(e)).Normalized(),d1=Dir(a,tail==Trim?Hem(a):Min(Hem(a),1.50f));
            float up=puff*(layer==0?.7f:1.05f)*Rand(.9f,1.12f); var keys=new List<V>{On(d0,.001f),On(d0.Slerp(d1,.32f),up),On(d0.Slerp(d1,.68f),up*.95f),On(d1,.008f+.006f*layer)};
            keys.AddRange(tail(q,t,a,keys[^1])); if(tail(q,t,a,keys[^1]).Length==0) keys[^1]=On(d1,.001f);
            Clump(keys.ToArray(),wide*(layer==0?1:.74f)*Rand(.9f,1.1f),.42f,.55f,blunt,band*Rand(.85f,1.15f));
        }
    }
    /// <summary>All hair drawn back from the hairline to one knot.</summary>
    void Pulled(V knot,int n=19,float wide=.030f,float puff=.010f,Func<float,bool> keep=null)
    {
        V kd=((knot-Pate)/Cap0).Normalized();
        for(int layer=0;layer<2;layer++) for(int i=0;i<n;i++)
        {
            float a=(i+.5f*layer)/n*Tau; if(a>PI) a-=Tau; if(keep!=null && !keep(a)) continue; V d=Dir(a,Hem(a)-.05f*layer+Rand(-.02f,.02f)); float up=puff*(1+.5f*layer);
            Clump(new[]{Root(Dir(a,Hem(a)+.05f-.04f*layer),-.003f),On(d.Slerp(kd,.12f),.003f),On(d.Slerp(kd,.36f),up),On(d.Slerp(kd,.65f),up*1.3f),knot+(On(kd)-Pate).Normalized()*.004f},wide*(layer==0?1:.7f),.30f,.8f,.5f,.36f*Rand(.8f,1.2f));
        }
    }
    /// <summary>A bundle of clumps along one line, opening towards the tips.</summary>
    void Bundle(V[] spine,int n,float r0,float r1,float wide,float spread=.02f,float blunt=0,V? centre=null)
    {
        for(int i=0;i<n;i++)
        {
            float a=i*2.4f,k=Sqrt((i+.5f)/n); var o=P(Sin(a)*k,0,Cos(a)*k); float l=Rand(.88f,1.08f); var p=new V[spine.Length];
            for(int j=0;j<p.Length;j++){ float t=j/(p.Length-1f); p[j]=spine[0]+(spine[j]-spine[0])*Mix(1,l,t)+o*Mix(r0,r1,Sin(PI*Min(1,t*1.1f)))*(1-.35f*t)+o*spread*t; }
            Clump(p,wide*Rand(.85f,1.1f),.5f,.5f,blunt,.35f+Rand(-.05f,.12f),null,centre??spine[1]);
        }
    }
    void Tie(V at,V along,float r,Mat mat=null)=>m.Lathe(new[]{(-.014f,r*.84f),(-.008f,r),(.008f,r),(.014f,r*.84f)},mat??Gold,14,at,new Basis(new Quaternion(Y,along.Normalized())));
    /// <summary>A plait along a line: broad lobes folding over each other, a ring and a tuft at the end.</summary>
    void Rope(V[] keys,float r0,float r1,int links,V centre,Mat ring=null,bool tuft=true)
    {
        var p=Even(keys,links*2+1);
        for(int i=0;i<links;i++)
        {
            float t=i/(links-1f),r=Mix(r0,r1,t); V a=p[i*2],b=p[i*2+1],c=p[Math.Min(i*2+2,links*2)],al=(c-a).Normalized(),q=b-centre,o=(q-al*q.Dot(al)).Normalized(),sd=al.Cross(o); float L=a.DistanceTo(c);
            foreach(int k in Sides) foreach(int face in Sides) Clump(new[]{b+sd*(k*r*1.02f)-al*L*.85f+o*(face*r*.15f),b+sd*(k*r*.72f)+o*(face*r*.62f)-al*L*.1f,b-sd*(k*r*.12f)+o*(face*r*.50f)+al*L*.95f},r*.66f,.62f,.7f,.3f,.45f,null,b-o*(face*r*2),2,0,6);
        }
        V end=p[^1],dir=(p[^1]-p[^3]).Normalized(); Tie(end,dir,r1*1.05f,ring); if(!tuft) return;
        for(int i=0;i<5;i++){ float a=i*Tau/5; V o=P(Sin(a),0,Cos(a))*r1*.5f; Clump(new[]{end+o*.5f,end+dir*r1*1.6f+o*1.5f,end+dir*r1*3.6f+o*.7f},r1*.62f,.55f,.6f,0,.4f,null,end-o,2,0,6); }
    }
    /// <summary>A matted rope of hair with a few metal rings.</summary>
    void Dread(V[] keys,float r,int rings=1)
    {
        var p=Even(keys,18); var rr=Enumerable.Range(0,18).Select(i=>r*(1-.28f*i/17f)*(i%2==0?1.07f:.93f)*(i==17?.45f:1)).ToArray(); m.Sweep(p,rr,hair,8,1,null,0,2,.16f);
        for(int i=0;i<rings;i++){ int k=9+i*4+(int)Rand(0,3); if(k<16) Tie(p[k],p[k+1]-p[k],r*1.12f,i%2==0?Gold:Bronze); }
    }
    /// <summary>A point in front of the forehead or face.</summary>
    V Before(float x,float y,float up=.012f)=>P(x,y,FrontOf(flesh,Math.Clamp(x,-.098f,.098f),y)+up);

    // ---- front pieces ------------------------------------------------------
    /// <summary>A few broad clumps over the forehead from an off-centre parting.</summary>
    void Fringe(float px=.03f,float low=.052f,int n=7,float wide=.021f,float sweep=.018f)
    {
        for(int i=0;i<n;i++)
        {
            float t=n==1?0:i/(n-1f)*2-1,x=.092f*t; int side=x<px?-1:1; float k=Abs(x-px)/(.092f+Abs(px)),y=low+.018f*(1-k)*Rand(.4f,1.2f)-.030f*k*k; V o=On(P(px/.14f+.30f*t,.90f,.42f),.006f);
            Clump(new[]{o,On(P(Mix(px,x,.6f)/.14f,.66f,.80f),.016f),Before(x+side*sweep*.35f,Mix(.115f,y,.35f),.018f),Before(x+side*sweep,y,.010f)},wide*Rand(.88f,1.1f),.34f,.6f,0,.5f*Rand(.8f,1.15f));
        }
    }
    void Blunt(float y=.050f,int n=8,float wide=.0195f)
    {
        for(int i=0;i<n;i++){ float t=i/(n-1f)*2-1,x=.094f*t; Clump(new[]{On(P(.35f*t,.92f,.36f),.006f),On(P(x/.15f,.62f,.78f),.018f),Before(x,.095f-.012f*t*t,.019f),Before(x*1.02f,y-.010f*t*t+Rand(-.002f,.002f),.013f)},wide,.32f,.6f,.92f,.55f); }
    }
    /// <summary>Strands that frame the cheeks in front of the ears.</summary>
    void Framing(float to,float wide=.018f,int n=2,float x0=.05f,bool blunt=false,int only=0)
    {
        foreach(int q in Sides) for(int i=0;i<n && (only==0||only==q);i++)
        {
            float o=.010f*i; Clump(new[]{On(P(q*(x0/.14f+.1f*i),.86f,.50f),.006f),Before(q*(.078f+o),.105f-.01f*i,.020f),P(q*(.116f+o),.040f,.088f-.018f*i),P(q*(.122f+o),-.06f,.082f-.014f*i),P(q*(.112f+o),to+.03f*i,.090f-.010f*i)},wide*(1-.12f*i),.42f,.5f,blunt?.8f:0,.42f);
        }
    }
    /// <summary>Everything thrown over one side of the brow, falling past the eye.</summary>
    void Swoop(int q,float to,int n=6,float wide=.030f,float eye=.055f)
    {
        for(int i=0;i<n;i++)
        {
            float t=i/(n-1f),x=q*Mix(eye-.012f,.112f,t); V o=On(P(-q*Mix(.40f,.22f,t),.86f,Mix(.62f,.10f,t)),.004f);
            Clump(new[]{o,On(P(q*Mix(-.10f,.18f,t),.90f,Mix(.70f,.34f,t)),.024f+.004f*t),t<.75f?Before(x*.92f,.085f-.02f*t,.026f):P(x*1.08f,.075f,.10f),P(q*Mix(eye+.022f,.128f,t),Mix(.005f,-.01f,t),Mix(.136f,.075f,t)),P(q*Mix(eye+.052f,.134f,t),Mix(to*.55f,to,t),Mix(.104f,.066f,t))},wide*Rand(.92f,1.08f),.36f,.55f,0,.40f);
        }
    }

    // ---- styles ------------------------------------------------------------
    static readonly V[] Nothing=Array.Empty<V>();
    /// <summary>Straight fall down the back and sides.</summary>
    Func<int,float,float,V,V[]> Down(float side,float back,float flare=.010f,float start=1.02f)=>(q,t,a,o)=>
    { float A=Max(Abs(a),start+.30f*t),l=Mix(side,back,Smooth(.05f,.6f,t))*Rand(.80f,1.08f); return new[]{Col(q*A,-.01f,.012f+.004f*t),Col(q*A,Mix(.03f,-l,.50f),.014f+flare*.5f),Col(q*A,-l,flare)-Z*.02f*t}; };
    Func<int,float,float,V,V[]> Wavy(float side,float back,float amp=.016f)=>(q,t,a,o)=>
    { float A=Max(Abs(a),1.02f+.30f*t),l=Mix(side,back,Smooth(.05f,.6f,t))*Rand(.80f,1.08f),h=Rand(-.5f,.5f); return Enumerable.Range(0,5).Select(i=>{ float k=i/4f; return Col(q*(A+amp*3.2f*Sin(k*7+h)),Mix(-.005f,-l,k),.014f+amp*Sin(k*8.5f+h+1)+.012f*k)-Z*.02f*t*k; }).ToArray(); };
    /// <summary>Short: ends curl in to the nape and round the ears.</summary>
    static V[] Trim(int q,float t,float a,V o)=>Nothing;
    void HairDo()
    {
        if(s.HairColor==0 || hidden || s.Gear is "Corinth" || cut==HairCut.None) return;
        if(capped){ Escaping(); return; }
        bool band=s.Gear is "Band" or "Circlet" or "Crown" or "Halo" or "Bandit";
        switch(cut)
        {
            // ---- mostly women
            case HairCut.Sweep:
                Under(); Parted(-.055f,9,.032f,.018f,Down(.20f,.30f,.012f)); Swoop(1,-.215f); break;
            case HairCut.Waves:
                Under(.004f); Parted(.03f,9,.034f,.024f,Wavy(.27f,.36f,.018f)); if(!band) Fringe(.035f,.066f,4,.022f,.03f); break;
            case HairCut.Hime:
                Under(); Parted(0,10,.031f,.016f,Down(.27f,.40f,.004f),.5f,.75f); Framing(-.135f,.020f,1,.09f,true); Blunt(); break;
            case HairCut.Veil:
                Under(); Parted(0,10,.031f,.014f,Down(.28f,.40f,.006f),.26f); break;
            case HairCut.Bob:
                Under(.006f); Parted(.03f,9,.034f,.026f,(q,t,a,o)=>{ float A=Max(Abs(a),.98f+.3f*t),l=Mix(.155f,.13f,t)*Rand(.9f,1.12f); return new[]{Col(q*A,-.005f,.022f),Col(q*A,-l*.60f,.026f),Col(q*(A-.10f),-l,.004f)}; }); Fringe(.03f,.056f,6,.022f,.024f); break;
            case HairCut.Pixie:
                Under(); Parted(-.035f,9,.029f,.022f,(q,t,a,o)=>{ V d=(o-Pate).Normalized(); return new[]{o+P(d.X*.012f,-.045f,d.Z*.010f-.004f),o+P(d.X*.034f,-.095f*Smooth(.02f,.10f,o.Y+.09f),d.Z*.030f)}; },.4f); Fringe(-.04f,.046f,6,.023f,.03f);
                Ruffle(9,.016f,.045f,1.15f); break;
            case HairCut.Pony:
            {
                V k=P(0,.165f,-.150f); Under(); Pulled(k); Tie(k+P(0,.012f,-.018f),P(0,.5f,-1),.034f); Bundle(new[]{k,k+P(0,.055f,-.075f),k+P(0,.01f,-.150f),k+P(0,-.17f,-.150f),k+P(0,-.40f,-.095f)},9,.024f,.044f,.031f); Framing(-.15f,.0165f,1); if(!band) Fringe(.05f,.075f,3,.017f,.04f); break;
            }
            case HairCut.Twins:
                Under(); foreach(int q in Sides){ V k=P(q*.130f,.095f,-.085f); Pulled(k,19,.029f,.010f,a=>Sign(a)==q || Abs(a)<.12f); V kd=((k-Pate)/Cap0).Normalized(); for(int i=0;i<9;i++){ float e=Mix(.80f,-1.72f,i/8f); V d=P(q*.015f,Cos(e),Sin(e)); Clump(new[]{On(d,-.002f),On(d.Slerp(kd,.35f),.010f),On(d.Slerp(kd,.7f),.014f),k},.032f,.34f,.8f,.5f,.38f); } Tie(k+P(q*.014f,.004f,-.008f),P(q,.2f,-.5f),.027f,Brass); Bundle(new[]{k,k+P(q*.055f,.012f,-.018f),k+P(q*.085f,-.10f,-.020f),k+P(q*.075f,-.25f,.005f),k+P(q*.045f,-.36f,.02f)},7,.018f,.030f,.026f,.012f); }
                Fringe(0,.054f,7,.019f,.012f); Framing(-.09f,.014f,1); break;
            case HairCut.TopBun:
            {
                V k=P(0,.215f,-.05f); Under(); Pulled(k,19,.030f,.012f); Knob(k+Y*.022f,.062f,.066f); Tie(k,Y,.050f,Leather); Framing(-.30f,.026f,2,.055f); break;
            }
            case HairCut.LowBun:
            {
                V k=P(0,-.005f,-.195f); Under(); Pulled(k,21,.034f,.014f); Knob(k-Z*.022f,.050f,.056f); Framing(-.12f,.016f,1); if(!band) Fringe(.02f,.07f,4,.021f,.035f); break;
            }
            case HairCut.Crown:
            {
                Under(); Parted(0,9,.031f,.014f,(q,t,a,o)=>t<.28f?new[]{o+P(q*.02f,-.03f,-.03f),Col(q*1.9f,-.01f,.012f)}:Down(.24f,.32f)(q,t,a,o)); var ring=Loop(17,a=>On(Dir(a,.98f-.10f*Cos(a)),.028f)); Rope(ring.Append(ring[0]).ToArray(),.022f,.022f,21,Pate,Gold,false);
                Framing(-.17f,.0155f,1); break;
            }
            case HairCut.SideBraid:
            {
                Under(); Parted(-.045f,9,.031f,.018f,(q,t,a,o)=>new[]{Col(q>0?Mix(1.2f,1.8f,t):-Mix(1.35f,2.9f,t),.0f,.014f),P(q>0?.13f:.02f,-.10f,q>0?-.03f:-.155f)}); Rope(new[]{P(.115f,-.075f,-.07f),P(.150f,-.13f,.01f),P(.148f,-.21f,.085f),P(.135f,-.31f,.125f)},.034f,.022f,9,P(.06f,-.2f,0)); Fringe(-.045f,.060f,5,.022f,.032f); Framing(-.12f,.015f,1,.05f,false,-1); break;
            }
            case HairCut.SideShave:
                Shaven(.55f); Under(-.004f,.045f); foreach(int i in new[]{0,1,2}){ float e=.35f+.26f*i; Clump(new[]{On(Dir(-1.0f-.05f*i,1.30f),-.012f),On(Dir(-1.45f,1.25f-.05f*i),-.010f),On(Dir(-2.2f,1.3f),-.008f),On(Dir(-2.8f,1.5f),.0f)},.010f,.5f,.8f,.4f); }
                for(int layer=0;layer<2;layer++) for(int i=0;i<10-layer;i++)
                {
                    // Everything from the far side goes over the top and down past the other ear.
                    float t=(i+.5f*layer)/9f,z=Mix(.70f,-.95f,t),a=Mix(.55f,2.9f,t); V d0=P(-.42f,.80f,z).Normalized(),d1=Dir(a,Hem(a)); float A=Max(a,.95f+.3f*t),l=Mix(.24f,.33f,t)*Rand(.9f,1.08f);
                    Clump(new[]{On(d0,.001f),On(d0.Slerp(d1,.28f),.034f+.006f*layer),On(d0.Slerp(d1,.62f),.036f),On(d1,.026f),Col(A,-.02f,.026f),Col(A,-l*.6f,.030f),Col(A,-l,.012f)},.036f*(layer==0?1:.72f),.38f,.5f,0,.36f);
                }
                if(!band) for(int i=0;i<3;i++) Clump(new[]{On(P(-.30f+.1f*i,.8f,.60f),.004f),On(P(-.05f+.12f*i,.72f,.80f),.034f),Before(.055f+.018f*i,.07f,.030f),P(.105f+.010f*i,-.015f,.098f-.01f*i),P(.118f+.008f*i,-.11f-.02f*i,.080f)},.025f,.36f,.5f); break;
            case HairCut.Crest:
                Shaven(.5f); foreach(int q in Sides) for(int i=0;i<3;i++) Rope(new[]{On(Dir(q*(.62f+.24f*i),.98f+.13f*i),-.006f),On(Dir(q*(1.3f+.2f*i),.78f+.2f*i),-.004f),On(Dir(q*(2.4f),.85f+.2f*i),0),P(q*.02f,.07f-.03f*i,-.175f)},.0125f,.010f,11,Pate,Bronze,false);
                for(int layer=0;layer<3;layer++) for(int i=0;i<9;i++){ float t=i/8f,e=Mix(.85f,-1.0f,t); int q=layer-1; V d=P(q*.12f,Cos(e),Sin(e)).Normalized(),o=On(d,0); float l=Mix(.11f,.16f,Sin(PI*t))*(q==0?1.12f:.95f); Clump(new[]{o-d*.012f,o+d*l*.42f+P(q*.022f,0,.016f),o+d*l*.85f+P(q*.034f,.012f,-l*.36f),o+d*l*.80f+P(q*.04f,-.012f,-l*.95f)},.032f,.5f,.7f,0,.5f,null,o-P(q*.3f+.001f,0,0)); }
                Rope(new[]{P(0,.05f,-.180f),P(.02f,-.04f,-.215f),P(.03f,-.17f,-.225f),P(.035f,-.33f,-.20f)},.036f,.022f,10,P(0,-.1f,-.05f)); break;
            case HairCut.Curls:
                Under(.012f); Parted(.02f,8,.036f,.040f,(q,t,a,o)=>{ float A=Max(Abs(a),1.05f+.3f*t),l=Mix(.20f,.27f,t)*Rand(.9f,1.1f)*(s.Fem?1:.60f); return Enumerable.Range(0,6).Select(i=>{ float k=i/5f; return Col(q*(A+.10f*Sin(k*11+t*9)),Mix(0,-l,k),.044f+.018f*Sin(k*12+t*7)+.012f*k); }).ToArray(); });
                for(int i=0;i<13;i++){ float a=1.0f+i*(Tau-2f)/12f+Rand(-.1f,.1f); V o=Scalp(a,.55f+.35f*(i%3)*.5f,.026f),d=(o-Pate).Normalized(),sd=Y.Cross(d).Normalized()*(i%2==0?1:-1); Clump(new[]{o-d*.016f,o+d*.020f+sd*.020f-Y*.020f,o+d*.040f-sd*.014f-Y*.060f,o+d*.042f+sd*.016f-Y*.105f,o+d*.052f-sd*.006f-Y*.150f},.027f,.46f,.55f); }
                Framing(-.10f,.019f,1); break;
            case HairCut.Mane:
                Under(.012f); Parted(-.02f,9,.038f,.040f,(q,t,a,o)=>{ float A=Max(Abs(a),1.05f+.35f*t),l=Mix(.24f,.36f,t)*Rand(.82f,1.15f); return new[]{Col(q*A,-.005f,.044f),Col(q*(A+Rand(-.08f,.08f)),-l*.5f,.052f),Col(q*(A+Rand(-.12f,.12f)),-l,.050f)-Z*.02f*t}; });
                Ruffle(17,.030f,.17f,1.0f); if(!band) Fringe(-.02f,.050f,5,.025f,.035f); else Framing(-.14f,.020f,2); break;
            // ---- mostly men
            case HairCut.Cornrows:
                Shaven(.72f); for(int i=0;i<9;i++){ float x=(i-4)/4f,ax=Abs(x),ex=x*.125f; V F(float t){ float e=Mix(.92f-.10f*ax*ax,-1.75f,t); return On(P(x*.80f*Mix(.92f,1,Sin(PI*t)),Cos(e)*(1-.38f*ax*ax)+.02f,Sin(e)*(1-.2f*ax*ax)),-.010f+.008f*Smooth(0,.1f,t)); } var p=Trace(9,F); Rope(p,.0165f,.0150f,17,Pate,null,false); }
                for(int i=0;i<9;i++){ float x=(i-4)*.021f; Dread(new[]{P(x*1.05f,-.02f,-.172f+.2f*x*x),P(x*1.15f,-.10f,-.185f+.6f*x*x),P(x*1.2f,-.24f-.02f*(i%2),-.190f)},.0125f,2); } break;
            case HairCut.Slick:
                Under(-.002f); Back(.010f,.0f,.032f,12); break;
            case HairCut.SlickLong:
                Under(-.002f); Back(.012f,.30f,.032f,12); break;
            case HairCut.Undercut:
                Shaven(.62f); for(int layer=0;layer<2;layer++) for(int i=0;i<8;i++){ float x=(i-3.5f+.5f*layer)/3.6f; V d0=P(x*.50f,.80f,.66f-.10f*x*x); Clump(new[]{On(d0,-.004f),On(P(x*.52f+.05f,.95f,.36f),.034f+.008f*layer),On(P(x*.46f+.09f,.98f,-.18f),.034f+.006f*layer),On(P(x*.34f+.08f,.62f,-.78f),.014f),On(P(x*.26f+.05f,.30f,-.95f),.006f)},.032f*(layer==0?1:.75f),.42f,.7f,0,.30f); } break;
            case HairCut.Quiff:
                Shaven(.8f); Under(-.004f,.045f); Parted(-.045f,8,.026f,.010f,Trim,.55f); for(int i=0;i<9;i++){ float t=i/8f,a=Mix(-.66f,.66f,t); Clump(new[]{Root(Dir(a,Hem(a)+.05f),-.003f),On(P(Mix(-.36f,.46f,t),.72f,.72f-.10f*t),.018f),On(P(Mix(-.30f,.56f,t),.86f,.72f),.040f-.008f*t),On(P(Mix(-.14f,.74f,t),.98f,.36f),.046f-.012f*t),On(P(Mix(.10f,.95f,t),.86f,-.10f),.020f)},.028f,.44f,.7f,0,.38f); } break;
            case HairCut.Curtain:
                Under(.004f); Parted(.012f,9,.031f,.024f,(q,t,a,o)=>{ float A=Max(Abs(a),.92f+.4f*t),l=Mix(.075f,.11f,t)*Rand(.85f,1.15f); return new[]{Col(q*A,.012f,.026f),Col(q*A,-l*.5f,.024f),Col(q*(A-.06f),-l,.014f)}; },.30f); break;
            case HairCut.LongPart:
                Under(.002f); Parted(.006f,9,.032f,.016f,Down(.30f,.36f,.008f),.30f); break;
            case HairCut.HalfUp:
            {
                V k=P(0,.115f,-.172f); Under(); Parted(0,9,.031f,.012f,Down(.27f,.36f,.008f),.9f); Pulled(k,19,.028f,.018f,a=>Abs(a)<1.5f); Tie(k-Z*.006f,Z,.024f); Bundle(new[]{k,k+P(0,.012f,-.035f),k+P(0,-.09f,-.050f),k+P(0,-.24f,-.035f)},5,.012f,.022f,.024f,.01f); break;
            }
            case HairCut.Veiled:
                Under(.002f); Parted(-.05f,9,.032f,.018f,Down(.28f,.34f,.008f),.30f); Swoop(1,-.24f,5,.026f,.062f); break;
            case HairCut.Mohawk:
                Shaven(.42f); for(int i=0;i<11;i++) foreach(int q in new[]{-1,1,0}){ float t=i/10f,e=Mix(.86f,-1.45f,t),l=Mix(.125f,.10f,t)*(q==0?1.14f:.92f)*Rand(.92f,1.08f); V d=P(q*.075f,Cos(e),Sin(e)).Normalized(),o=On(d,-.006f); Clump(new[]{o-d*.01f,o+d*l*.45f+X*q*.013f,o+d*l*.85f+X*q*.012f-Z*l*.22f,o+d*l*1.08f+X*q*.006f-Z*l*.62f},.026f,.55f,.8f,0,.5f,null,o-P(q*.3f+.001f,0,0),2); } break;
            case HairCut.Crop:
                Shaven(.8f); Under(-.004f,.02f); Parted(0,10,.026f,.010f,Trim,.62f); for(int layer=0;layer<2;layer++) for(int i=0;i<8-layer;i++)
                {
                    // Combed forward to a short, straight edge over the brow.
                    float t=(i+.5f*layer)/7f*2-1,x=.62f*t; Clump(new[]{On(P(x*.45f,.98f,-.10f),.004f),On(P(x*.75f,.86f,.42f),.018f+.004f*layer),On(P(x,.66f,.74f-.12f*t*t),.018f),Before(.092f*t,.108f-.014f*t*t+Rand(-.005f,.004f)+.010f*layer,.010f)},.026f,.40f,.65f,.35f,.45f);
                } break;
            case HairCut.Buzz: Shaven(.78f); break;
            case HairCut.Receding:
                Fallen(); break;
            case HairCut.TopKnot:
            {
                V k=P(0,.205f,-.085f); Shaven(.7f); Under(-.004f,.035f); Pulled(k,17,.030f,.008f); Knob(k+P(0,.016f,-.006f),.036f,.040f); Tie(k,P(0,1,-.3f),.030f,Leather); m.Sweep(new[]{k+P(-.085f,.034f,0),k+P(.085f,.012f,.01f)},new[]{.0042f,.0042f},Brass,7);
                Clump(new[]{On(P(-.25f,.78f,.6f),.002f),Before(-.05f,.115f,.022f),Before(-.082f,.045f,.018f),P(-.112f,-.055f,.088f)},.010f,.45f,.6f); Clump(new[]{On(P(.22f,.78f,.6f),.002f),Before(.06f,.11f,.022f),Before(.090f,.035f,.014f),P(.115f,-.025f,.080f)},.009f,.45f,.6f); break;
            }
            case HairCut.WarBraid:
                Shaven(.55f); for(int layer=0;layer<2;layer++) for(int i=0;i<7;i++){ float x=(i-3f+.5f*layer)/3.2f; Clump(new[]{On(P(x*.40f,.76f,.70f),-.002f),On(P(x*.42f,.96f,.30f),.018f),On(P(x*.30f,.90f,-.45f),.020f),P(x*.012f,.105f,-.180f)},.027f*(layer==0?1:.7f),.4f,.8f,.4f,.34f); }
                Rope(new[]{P(0,.115f,-.172f),P(0,.05f,-.225f),P(0,-.10f,-.240f),P(0,-.36f,-.215f)},.040f,.024f,12,P(0,-.05f,-.05f)); foreach(int q in Sides) Rope(new[]{On(Dir(q*.95f,.98f),-.006f),On(Dir(q*1.6f,1.02f),0),On(Dir(q*2.4f,1.15f),0),P(q*.03f,.02f,-.185f)},.0145f,.013f,11,Pate,Bronze,false); break;
            case HairCut.Shaggy:
                Under(.008f); Parted(-.02f,9,.036f,.030f,(q,t,a,o)=>{ float A=Max(Abs(a),.98f+.4f*t),l=Mix(.13f,.23f,t)*Rand(.8f,1.15f); return new[]{Col(q*A,0,.034f),Col(q*(A+Rand(-.07f,.07f)),-l*.5f,.040f),Col(q*(A+Rand(-.1f,.1f)),-l,.036f)-Z*.015f*t}; },.42f);
                Ruffle(17,.022f,.13f,.9f);
                if(!band) for(int i=0;i<4;i++){ float x=-.06f+.045f*i; Clump(new[]{On(P(-.05f+x*2.5f,.86f,.50f),.004f),On(P(x*6,.72f,.76f),.028f),Before(x*1.25f,.075f-.012f*(i%2),.018f)},.021f,.42f,.6f); } break;
            case HairCut.Dreads:
                Shaven(.8f); Under(-.004f,.02f); for(int i=0;i<34;i++)
                {
                    float a=i*2.4f,e=.12f+1.55f*Sqrt((i+.5f)/34f); if(Abs(Mathf.Wrap(a,-PI,PI))<.85f && e>.75f) continue; V d=Dir(a,e),o=On(d,-.004f); float A=Mathf.Wrap(a,-PI,PI); int q=A<0?-1:1; A=Max(Abs(A),1.12f); float l=Rand(.20f,.33f),r=.016f+.020f*Cos(e);
                    Dread(new[]{o-d.Normalized()*.008f,On(d.Slerp(Dir(q*A,1.35f),.55f),.022f+r*.5f),Col(q*A,.02f,.014f+r),Col(q*(A+Rand(-.1f,.1f)),-l*.5f,.018f+r),Col(q*A,-l,.010f+r)},.0148f,i%3==0?2:i%3==1?1:0);
                } break;
            case HairCut.Tuft:
                for(int i=0;i<9;i++){ float a=i*2.4f,k=Sqrt(i/9f)*.035f; V o=P(Sin(a)*k,.172f,-.03f+Cos(a)*k); Clump(new[]{o,o+P(Sin(a)*.012f,.045f,-.012f),o+P(Sin(a)*.035f,.085f,-.055f),o+P(Sin(a)*.055f,.070f,-.125f)},.020f,.5f,.7f,0,.5f,null,o-P(Sin(a),0,Cos(a))*.1f,2); } Tie(P(0,.182f,-.032f),P(0,1,-.2f),.036f,Leather); break;
        }
    }
    /// <summary>A loose upper layer from the crown, each clump with a bend and length of its own.</summary>
    void Ruffle(int n,float up,float len,float from)
    {
        for(int i=0;i<n;i++)
        {
            float a=from+i*(Tau-2*from)/(n-1f)+Rand(-.12f,.12f),e=.16f+.42f*(i%3)*.5f,l=len*Rand(.75f,1.25f),bend=Rand(-.35f,.35f); V o=Scalp(a+bend,e,up*.6f),b=Scalp(a+bend*.5f,e+.45f,up+.006f),c=Scalp(a,Min(1.5f,e+.95f),up+.012f),d=P(Sin(a),0,Cos(a)); 
            Clump(new[]{o,b,c,c+d*.020f-Y*l*.5f,c+d*.036f+X*bend*.04f-Y*l},.031f*Rand(.8f,1.1f),.44f,.5f,0,.36f*Rand(.8f,1.2f));
        }
    }
    /// <summary>A knot of coiled hair.</summary>
    void Knob(V at,float r,float h)
    {
        m.Dome(at-Y*h*.4f,Y,r*.8f,new Mat(Shade(hair.Hex,.5f),0,.1f,0,0,0,0,hair.Slot),1,12);
        for(int i=0;i<9;i++){ float a=i*Tau/9; V D(float k,float y)=>at+P(Sin(a+k*1.5f)*r*Sqrt(Max(.02f,1-y*y)),y*h*.72f,Cos(a+k*1.5f)*r*Sqrt(Max(.02f,1-y*y))); Clump(new[]{D(0,-.92f),D(.3f,-.4f),D(.62f,.2f),D(1,.80f),at+Y*h*.72f},r*.40f,.5f,.6f,.3f,.55f,null,at,2); }
    }
    /// <summary>Combed straight back from the brow; `fall` lets it hang behind the shoulders.</summary>
    void Back(float puff,float fall,float wide,int n)
    {
        for(int layer=0;layer<2;layer++) for(int i=0;i<n;i++)
        {
            float x=(i+.5f*layer-(n-1)*.5f)/((n-1)*.5f); if(Abs(x)>1.02f) continue; float a=x*1.42f,peak=.045f*Bell(x,.16f); V d0=Dir(a,Hem(a)+peak-.03f*layer); float end=x*(fall>0?1.25f:.9f); V d1=Dir(PI-end*.95f,1.85f),top=P(d0.X*1.02f,Mix(.98f,.30f,x*x),Mix(-.10f,-.45f,x*x)).Normalized();
            var keys=new List<V>{Root(Dir(a,Hem(a)+peak+.05f-.03f*layer),-.003f),On(d0.Slerp(top,.14f),.004f),On(d0.Slerp(top,.5f),puff*(1+.6f*(1-x*x))),On(top,puff*1.2f),On(top.Slerp(d1,.55f),puff),On(d1,fall>0?.010f:.001f)};
            if(fall>0){ float A=PI-Abs(end)*.95f; int q=x<0?-1:1; float l=fall*Rand(.92f,1.08f); keys.Add(Col(q*A,-l*.45f,.012f)); keys.Add(Col(q*A,-l,.006f)-Z*.015f); }
            Clump(keys.ToArray(),wide*(layer==0?1:.7f),.30f,.75f,fall>0?0:.3f,.26f);
        }
    }
    /// <summary>Bald on top, long thin hair from the sides and back.</summary>
    void Fallen()
    {
        for(int i=0;i<18;i++){ float a=Mix(1.25f,Tau-1.25f,(i+Rand(-.25f,.25f))/17f),A=Mathf.Wrap(a,-PI,PI); int q=A<0?-1:1; A=Abs(A); V o=On(Dir(q*A,1.16f+Rand(-.08f,.08f)),-.012f); float l=Rand(.12f,.27f); Clump(new[]{o,Col(q*A,.04f,.002f),Col(q*(A+Rand(-.1f,.1f)),-l*.5f,.006f),Col(q*A,-l,.0f)},Rand(.012f,.021f),.32f,.6f); }
    }
    /// <summary>Only what falls from under a brim.</summary>
    void Escaping()
    {
        bool hood=s.Gear is "Hood";
        switch(cut)
        {
            case HairCut.WarBraid: Rope(new[]{P(0,-.05f,-.165f),P(0,-.15f,-.200f),P(0,-.36f,-.195f)},.038f,.024f,9,P(0,-.1f,0)); goto case HairCut.Crown;
            case HairCut.Crown: foreach(int q in Sides) Rope(new[]{P(q*.128f,-.015f,.058f),P(q*.140f,-.10f,.080f),P(q*.138f,-.20f,.096f),P(q*.130f,-.29f,.108f)},.023f,.017f,8,P(q*.05f,-.1f,0)); break;
            case HairCut.Buzz: case HairCut.Crop: case HairCut.Slick: break;
            default:
                if(hood){ Under(-.002f); foreach(int q in Sides) for(int i=0;i<3;i++) Clump(new[]{P(q*(.030f+.026f*i),.155f-.012f*i,.112f-.006f*i),P(q*(.090f+.014f*i),.09f,.126f-.012f*i),P(q*(.122f+.006f*i),-.01f,.112f-.01f*i),P(q*(.118f+.012f*i),-.12f,.108f-.008f*i),P(q*(.104f+.018f*i),-.23f-.03f*i,.118f)},.024f,.4f,.5f); if(s.Fem) Fringe(.03f,.074f,4,.020f,.03f); }
                else for(int i=0;i<11;i++){ float a=Mix(1.75f,Tau-1.75f,i/10f); V o=Scalp(a,1.7f,-.004f); Clump(new[]{o,Col(a,-.06f,.004f),Col(a,-.13f,.008f),Col(a,-.20f-.05f*Rand(0,1),.004f)},.026f,.36f,.7f); } break;
        }
    }
}

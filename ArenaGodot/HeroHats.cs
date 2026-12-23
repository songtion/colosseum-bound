using Godot;
using System;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// Helmets, hoods, crowns and masks for HeroHeads.
public sealed partial class HeroHeads
{
    static V HatAt(float a,float e,float rx=.176f,float ry=.198f,float rz=.19f)=>P(Sin(a)*Sin(e)*rx,Cos(e)*ry,Cos(a)*Sin(e)*rz)+Pate;
    void Wrap(Func<float,V> path,Mat mat,float w,float h,int n=52){ var p=Loop(n,path); m.Ribbon(p,Away(p,Pate),w,h,mat,true); }
    void Helmet(Mat plate,Mat trim,bool cheeks,bool nasal,float grow=1)
    {
        Sculpt.Surface H2=null;
        V H(float u,float v){ float a=u*Tau,f=Abs(a-Tau*Round(a/Tau)),e=v*(1.28f+.62f*Smooth(.75f,1.6f,f)); V p=HatAt(a,Min(e,1.62f),.178f*grow,.2f*grow,.193f*grow); if(e>1.62f) p.Y-=(e-1.62f)*.2f; return p; }
        H2=m.Plate(H,12,5,.012f,plate,Pate,true,"v1",.026f,.013f,trim,.02f);
        Wrap(a=>H2(a/Tau,.6f),trim,.022f,.011f);
        foreach(float a in new[]{0,PI/2,PI,PI*1.5f}){ var p=Trace(14,t=>H2(a/Tau,Mix(.03f,.95f,t))); m.Ribbon(p,Away(p,Pate),.024f,.01f,trim); for(int i=3;i<13;i+=3) m.Dome(p[i]+(p[i]-Pate).Normalized()*.008f,p[i]-Pate,.0085f,Brass,.7f,8); }
        m.Lathe(new[]{(-.012f,.034f),(.006f,.03f),(.02f,.016f),(.05f,.006f),(.07f,.001f)},trim,14,Pate+Y*.198f*grow);
        if(nasal) m.Prism(new V2[]{new(-.02f,.05f),new(.02f,.05f),new(.0125f,-.03f),new(.0165f,-.05f),new(0,-.064f),new(-.0165f,-.05f),new(-.0125f,-.03f)},-.006f,.006f,trim,.003f,.006f,Turn(X,.04f),P(0,.058f,.182f*grow));
        if(cheeks) foreach(int q in Sides) m.Shell((u,v)=>{ float a=q*Mix(1.02f,1.75f,u); V p=HatAt(a,1.5f,.172f*grow,.2f,.182f*grow); return P(p.X*(1-.12f*v*v),.045f-.18f*v-.02f*Sin(PI*u)*v,p.Z+.012f*v); },11,11,.01f,plate,P(0,-.04f,0),false,"v1 u0 u1",.015f,.009f,trim);
    }
    void HoodUp(bool deep)
    {
        V C=P(0,.02f,-.01f);
        V Shape(float u,float v)
        {
            float a=u*Tau,c=Cos(a),q=Max(v,0); float w=Curve(v,(0,.166f),(.15f,.19f),(.5f,.212f),(.8f,.16f),(1,.02f)),hi=Curve(v,(0,.18f),(.15f,.206f),(.5f,.214f),(.8f,.15f),(1,.02f)),lo=Curve(v,(0,.21f),(.5f,.22f),(.85f,.17f),(1,.02f));
            float z=Curve(v,(0,deep?.245f:.17f),(.15f,deep?.2f:.14f),(.5f,0),(.8f,-.14f),(1,-.2f)),wr=1+(.02f*Sin(a*6+v*8)+.014f*Sin(a*13-v*11))*Smooth(.05f,.35f,v),up=Max(0,c);
            return P(Sin(a)*w*wr*(1-.3f*up*up*(1-q)),C.Y+(c>0?hi:lo)*c*wr+.04f*Pow(up,5)*(1-.4f*q),z-.02f*(1-Abs(Sin(a)))*(1-up)*(1-q));
        }
        m.Shell(Shape,60,24,.012f,cloth,C,true,"v0",.024f,.01f,dark);
        if(deep) m.Shell((u,v)=>{ V p=Shape(u,Mix(.06f,1,v)); return C+(p-C)*P(.93f,.93f,.95f); },30,10,.006f,Void,C,true);
        NeckRolls(.16f,-.165f);
    }
    void NeckRolls(float r0,float y0)
    {
        for(int i=0;i<3;i++){ float r=r0+.022f*i; int k=i; m.Sweep(Trace(33,t=>{ float a=t*Tau; return P(Sin(a)*r*1.12f,y0-.036f*k+.016f*Sin(a*2+k*2)-.02f*Max(0,Cos(a)),Cos(a)*r*.92f); }),new[]{.033f,.033f},k==1?dark:cloth,8,.8f,Y,0,2,.06f,70); }
    }
    /// <summary>How far a head band stands off the scalp to lie over the hair.</summary>
    float Over=>cut switch{HairCut.Curtain or HairCut.Mane or HairCut.Shaggy or HairCut.Curls=>.036f,HairCut.Crown or HairCut.Dreads or HairCut.HalfUp=>.024f,_=>.016f};
    /// <summary>Path of a head band: against the bare forehead, then out over the hair.</summary>
    V Brow(float a){ var d=Dir(a,1.02f+.1f*(1-Cos(a))); return mould?Root(d,.006f).Lerp(On(d,Over),Smooth(.35f,1.05f,Abs(Mathf.Wrap(a,-PI,PI)))):On(d,Over); }
    void Wear()
    {
        switch(s.Gear)
        {
            case "Helm":
            {
                bool black=s.Cloth==0x181418; Helmet(black?new Mat(0x34323c,1,.6f,0,3,0x201e28):Iron,black?Iron:Bronze,true,true,s.Face is LookFace.Orc or LookFace.Troll?1.04f:1); break;
            }
            case "Cap":
                Helmet(Iron,Brass,false,false,.985f); m.Lathe(new[]{(-.02f,.034f),(0,.04f),(.026f,.036f),(.03f,.028f)},Brass,18,P(0,.105f,.19f),Turn(X,PI/2-.15f)); m.Dome(P(0,.108f,.212f),P(0,.15f,1),.027f,new Mat(0xffd46a,0,.4f,1),.7f,14); break;
            case "Hood": HoodUp(false); break;
            case "Drape": NeckRolls(.155f,-.15f); break;
            case "Cowl":
            {
                HoodUp(true); m.Clay(p=>Ball(p,P(0,-.1f,.0f),P(.125f,.13f,.128f)),P(-.14f,-.24f,-.14f),P(.14f,.05f,.14f),.014f,Void); var glow=new Mat(s.Eye&0xffffff,0,.3f,1);
                foreach(int q in Sides){ V e=P(q*.05f,.012f,.13f); m.Sweep(new[]{e-X*q*.03f-Y*.006f,e+Z*.006f,e+P(q*.034f,.014f,-.008f)},new[]{.002f,.0115f,.002f},glow,8,.7f,null,9); }
                m.Prism(new V2[]{new(-.026f,0),new(0,-.05f),new(.026f,0),new(0,.05f)},-.008f,.008f,Gold,.004f,.01f,Turn(X,-.3f),P(0,.225f,.222f)); m.Dome(P(0,.227f,.236f),P(0,.3f,1),.013f,new Mat(0xff5a3a,0,.9f,.8f),.9f,12); break;
            }
            case "Plague": Plague(); break;
            case "Circlet": case "Crown":
            {
                bool crown=s.Gear=="Crown"; float y=crown?.115f:.1f; V R(float a,float up=0){ var p=P(Sin(a)*.156f,y+.012f*Cos(a)+up,Cos(a)*.17f-.016f); return crown || !mould?p:Jaw(a,p.Y,.005f).Lerp(p,Smooth(.35f,1.05f,Abs(Mathf.Wrap(a,-PI,PI)))); }
                m.Ribbon(Loop(48,a=>R(a)),Out(48),crown?.036f:.015f,.012f,Gold,true);
                if(crown) for(int i=0;i<12;i++)
                {
                    float a=i*Tau/12,l=i%3==0?.1f:.06f; V o=R(a,.01f),d=Flat(o).Normalized(); m.Sweep(new[]{o,o+Y*l*.5f+d*.008f,o+Y*l+d*.016f},new[]{.017f,.012f,.001f},Gold,4,.5f,d,0,2,.05f,20);
                    if(i%3!=0) m.Dome(R(a)+d*.012f,d,.0085f,new Mat(0xd02a2a,0,.9f,.3f),.8f,8);
                }
                m.Prism(new V2[]{new(-.018f,0),new(0,-.03f),new(.018f,0),new(0,.032f)},-.005f,.005f,Gold,.003f,.006f,null,R(0)+Z*.01f); m.Dome(R(0)+Z*.016f,Z,.0115f,new Mat(crown?0xff3a3au:0x56c8ffu,0,.9f,.7f),.9f,12); break;
            }
            case "Band":
            {
                var red=s.Cloth==0?new Mat(0x8a2a20,0,.08f,0,1,0x561812):cloth; Wrap(Brow,red,.034f,.01f);
                V k0=Scalp(PI,1.22f,Over+.006f); m.Dome(k0,-Z,.022f,red,.8f,10); foreach(int q in Sides) m.Shell((u,v)=>k0+P(q*(.02f+.05f*v)+(u-.5f)*.03f,-.2f*v-.012f*Sin(v*7),-.02f-.05f*v-.02f*Sin(v*5+q)),5,12,.006f,red,k0+Z); break;
            }
            case "Blind":
                for(int i=0;i<3;i++){ float y=.022f-.022f*i,t=.012f*(i-1); Wrap(a=>P(Sin(a)*.153f,y+t*Sin(a)+.02f*(1-Cos(a)),Cos(a)*.176f-.012f),Rag,.03f,.009f); }
                foreach(int q in Sides) m.Shell((u,v)=>P(q*(.012f+.03f*v)+(u-.5f)*.026f,.03f-.2f*v,-.19f-.045f*Sin(v*3)),5,10,.006f,Rag,P(0,0,0)); break;
            case "Bandit": case "Mask":
                m.Shell((u,v)=>{ float a=(u-.5f)*4.4f; V n=P(Sin(a),0,Cos(a)); return P(n.X*Mix(.142f,.118f,v),-.036f-.142f*v+.016f*Cos(a)*(1-v),Max(-.1f,n.Z*Mix(.155f,.14f,v))+(.03f*Smooth(.6f,1,Cos(a))+.044f*Bell(a,.2f))*(1-.8f*v)+.004f*Sin(a*9+v*8)); },36,12,.008f,cloth,P(0,-.08f,0),false,"v0",.014f,.007f,dark);
                if(s.Gear=="Bandit") Wrap(Brow,dark,.04f,.01f); break;
            case "Shroud": Shroud(); break;
            case "Corinth": Corinth(); break;
            case "Sallet": Sallet(); break;
            case "Cage": Cage(); break;
            case "Halo":
                Wrap(a=>P(Sin(a)*.15f*(1-.16f*Smooth(.1f,-.4f,Cos(a))),.008f+.03f*(1-Cos(a)),Cos(a)*.172f*(1-.16f*Smooth(.1f,-.4f,Cos(a)))-.012f),dark,.056f,.011f); m.Dome(P(0,.008f,.172f),Z,.018f,Gold,.7f,12); Halo(true); break;
        }
    }
    void Halo(bool broken=false)
    {
        var glow=broken?Bronze:new Mat(0xffd469,0,.3f,.9f); V c=broken?P(0,.04f,-.24f):P(0,.31f,-.05f); var f=broken?Basis.Identity:Turn(X,PI/2-.18f); float r=broken?.25f:.145f;
        for(int k=0;k<(broken?2:1);k++){ float a0=broken?.5f+k*PI:0,a1=broken?a0+PI*.86f:Tau; m.Sweep(Trace(49,t=>{ float a=Mix(a0,a1,t); return c+f*P(Sin(a)*r,Cos(a)*r,0); }),new[]{.0115f,.0115f},glow,8); }
        if(broken) for(int i=0;i<16;i++){ float a=i*Tau/16; if(i is 7 or 8 or 9) continue; V d=P(Sin(a),Cos(a),0); m.Sweep(new[]{c+d*r,c+d*(r+(i%2==0?.13f:.07f))},new[]{.015f,.001f},i%4==0?Gold:Bronze,4,.6f,Z,0,2,.05f,20); }
    }
    void Plague()
    {
        m.Clay(p=>
        {
            V q=P(Abs(p.X),p.Y,p.Z); float d=Join(Ball(p,P(0,.03f,-.01f),P(.148f,.175f,.16f)),Slab(p,P(0,-.07f,.04f),P(.105f,.08f,.1f),.06f),.05f);
            d=Join(d,Rod(p,P(0,-.02f,.13f),P(0,-.055f,.25f),.066f,.045f),.03f); d=Join(d,Rod(p,P(0,-.055f,.25f),P(0,-.15f,.36f),.045f,.006f),.02f);
            return Carve(d,Rod(q,P(0,-.075f,.42f),P(.075f,-.07f,.14f),.002f,.002f),.006f);
        },P(-.18f,-.19f,-.19f),P(.18f,.22f,.4f),.006f,new Mat(0x4a3a34,0,.35f,0,2,0x2e2422,0x6d5648));
        foreach(int q in Sides)
        {
            V n=P(q*.42f,.05f,1).Normalized(),c=P(q*.066f,.03f,.135f); var f=new Basis(new Quaternion(Y,n));
            m.Lathe(new[]{(-.02f,.05f),(.014f,.052f),(.026f,.046f),(.026f,.036f),(.01f,.034f)},Bronze,24,c,f); m.Dome(c+n*.012f,n,.035f,new Mat(0xffa52e,0,.95f,.7f),.5f,16);
            for(int i=0;i<8;i++){ float a=i*Tau/8; m.Dome(c+f*P(Sin(a)*.047f,.018f,Cos(a)*.047f),n,.006f,Gold,.8f,6); }
            for(int i=0;i<7;i++){ float t=i/6f; m.Dome(P(q*Mix(.064f,.012f,t),Mix(-.03f,-.1f,t),Mix(.17f,.335f,t)),P(q,.35f,.1f),.0065f,Bronze,.8f,6); }
        }
        m.Sweep(new[]{P(0,.012f,.196f),P(0,-.012f,.262f),P(0,-.075f,.328f),P(0,-.152f,.366f)},new[]{.012f,.013f,.011f,.004f},Bronze,8,1,null,14);
        Wrap(a=>P(Sin(a)*.152f,.015f,Cos(a)*.16f-.012f),Leather,.03f,.01f); HoodUp(false);
    }
    void Shroud()
    {
        m.Clay(p=>Join(Ball(p,P(0,.03f,-.01f),P(.158f,.182f,.172f)),Join(Slab(p,P(0,-.08f,.03f),P(.115f,.08f,.11f),.06f),Ball(p,P(0,-.03f,.16f),P(.028f,.04f,.03f)),.03f),.05f),P(-.19f,-.2f,-.2f),P(.19f,.23f,.22f),.007f,dark);
        for(int i=0;i<9;i++)
        {
            if(i==4) continue; int k=i; float y=.165f-i*.038f+(i==3?.012f:i==5?-.01f:0),t=(i%2==0?1:-1)*(i is 3 or 5?.003f:.02f),rx=.158f*Sqrt(Max(.12f,1-Pow(y/.215f,2)))+.012f,rz=rx*1.1f;
            Wrap(a=>P(Sin(a)*rx,y+t*Sin(a+k)-.012f*Cos(a),Cos(a)*(rz+(k is 5 or 6 or 7 && Cos(a)>0?.018f*Pow(Cos(a),6):0))),i%3==0?dark:cloth,.048f,.011f,40);
        }
        m.Block(P(.2f,.03f,.02f),Void,P(0,.012f,.158f),null,.008f); var glow=new Mat(s.Eye&0xffffff,0,.3f,1);
        foreach(int q in Sides)
        {
            m.Sweep(new[]{P(q*.024f,.008f,.17f),P(q*.05f,.014f,.171f),P(q*.076f,.02f,.162f)},new[]{.002f,.0085f,.002f},glow,8,.7f,null,9);
            m.Shell((u,v)=>P(q*.05f+(u-.5f)*.04f+q*.05f*v,.05f-.36f*v,-.18f-.07f*Sin(v*3)),6,14,.007f,q>0?cloth:dark,V.Zero);
        }
    }
    void Corinth()
    {
        // Hammered bronze to the collarbone: almond eyes, a nose guard, a tall horsehair crest.
        m.Clay(p=>
        {
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float o=Join(Ball(p,P(0,.03f,-.012f),P(.176f,.2f,.19f)),Slab(p,P(0,-.09f,.02f),P(.148f,.1f,.15f),.09f),.05f);
            o=Join(o,Rod(p,P(0,.05f,.17f),P(0,-.075f,.196f),.012f,.014f),.02f);
            float d=Max(o,-o-.013f); d=Max(d,-.185f-p.Y+.12f*Max(0,p.Z-.05f));
            float eye=Slab(q,P(.058f,.005f+.12f*(x-.058f),.16f),P(.042f,.022f,.08f),.02f); d=Join(d,Max(o-.007f,Max(eye-.012f,.02f-p.Z)),.006f); d=Carve(d,eye,.004f);
            return Carve(d,Slab(p,P(0,-.16f,.17f),P(.0125f+.1f*Max(0,-.08f-p.Y),.09f,.09f),.004f),.006f);
        },P(-.2f,-.21f,-.21f),P(.2f,.24f,.22f),.0048f,Bronze);
        foreach(int q in Sides)
        {
            m.Sweep(Trace(16,t=>P(q*Mix(.0f,.172f,t),.12f+.02f*Sin(t*3)-.03f*t,.0f)+Z*(.192f*Sqrt(Max(0,1-Pow(t*.98f,2)))-.01f)),new[]{.006f,.006f},Gold,6);
            m.Sweep(new[]{P(q*.02f,.055f,.196f),P(q*.07f,.075f,.178f),P(q*.12f,.055f,.142f)},new[]{.007f,.009f,.004f},Gold,7,.7f,null,10);
        }
        V C=P(0,.03f,-.012f); var keel=Trace(30,k=>{ float t=Mix(-.95f,1.6f,k); return C+P(0,.205f*Cos(t),-.195f*Sin(t)); }); m.Ribbon(keel,Away(keel,C),.036f,.03f,Gold);
        Mat a=new(0x2f8088,0,.12f,0,0,0x143f4a,0x5fb0b0),b=new(0xe0d2b4,0,.12f,0,0,0xa08c6a);
        for(int i=0;i<60;i++)
        {
            float k=i/59f,e=Mix(-.9f,1.75f,k),l=(.15f+.04f*Sin(k*3))*Rand(.92f,1.08f),side=(i%3-1)*.015f; V d=P(0,Cos(e),-Sin(e)),o=C+d*.215f,back=P(0,-.16f,-.7f)*l;
            m.Sweep(new[]{o+X*side*.5f,o+d*l*.55f+X*side*1.3f+back*.1f,o+d*l+X*side*1.7f+back*.45f,o+d*l*1.08f+X*side*1.4f+back*.8f},new[]{.016f,.022f,.017f,.0015f},i/4%3==2?b:a,6,.7f,X,8,2,.14f);
        }
    }
    void Sallet()
    {
        V C=P(0,.03f,-.015f);
        V Shape(float u,float v){ float a=u*Tau,c=Cos(a),e=Max(v,0)*1.75f,sn=Sin(Min(e,PI/2)),tail=Smooth(0,1,-c)*Smooth(1.2f,1.75f,e); return C+P(Sin(a)*sn*(.178f+.012f*Smooth(1.4f,1.75f,e)),.212f*Cos(e)-.03f*tail,c*sn*.2f-.1f*tail); }
        m.Plate(Shape,12,5,.013f,Steel,C,true,"v1",.026f,.012f,Brass,.02f);
        var ridge=Trace(24,t=>C+P(0,.214f*Cos(Mix(-1.3f,1.5f,t)),-.202f*Sin(Mix(-1.3f,1.5f,t)))); m.Ribbon(ridge,Away(ridge,C),.026f,.034f,Brass);
        // Visor with a dark slit, then a tall bevor under it.
        m.Plate((u,v)=>{ float a=(u-.5f)*3.3f,c=Cos(a); return P(Sin(a)*(.184f+.004f*v),.09f-.08f*v-.02f*Pow(Max(0,c),6)*v,c*.206f-.015f+.056f*Pow(Max(0,c),6)*(.3f+v)); },6,2,.013f,Steel,P(0,.04f,0),false,"v0 v1 u0 u1",.016f,.01f,Brass);
        m.Block(P(.28f,.026f,.12f),Void,P(0,-.004f,.09f),null,.01f);
        m.Plate((u,v)=>{ float a=(u-.5f)*4.4f,c=Cos(a); return P(Sin(a)*(.168f-.012f*v),-.018f-.19f*v,c*(.2f-.03f*v)-.01f+.066f*Pow(Max(0,c),5)*(1-.7f*v)); },8,3,.013f,Steel,P(0,-.1f,0),false,"v0 v1",.016f,.01f,Brass);
        foreach(int q in Sides)
        {
            m.Lathe(new[]{(-.006f,.026f),(.012f,.027f),(.02f,.018f)},Brass,16,P(q*.182f,.045f,0),Turn(Z,-q*PI/2));
            for(int i=0;i<4;i++){ float x=.03f+.026f*i,z=.236f-.02f*i-.5f*x*x; m.Sweep(new[]{P(q*x,-.075f-.004f*i,z),P(q*x,-.115f,z-.01f)},new[]{.0052f,.0052f},Void,6); }
        }
        for(int i=0;i<13;i++){ V o=C+P((i%3-1)*.012f,.19f-.004f*i,-.05f-.01f*i); float l=.3f+.012f*i,x=i%3-1; m.Sweep(new[]{o,o+P(x*.02f,.1f,-.06f),o+P(x*.035f,.04f,-l*.7f),o+P(x*.03f,-.12f,-l)},new[]{.014f,.026f,.022f,.0015f},cloth,7,.55f,null,12,2,.14f); }
    }
    void Cage()
    {
        // Riveted prison mask over a shaggy pit fighter.
        for(int i=0;i<7;i++)
        {
            float a=(i-3)*.42f,r=i==3?.0095f:.0075f; var p=Trace(12,t=>P(Sin(a)*(.182f-.02f*t),Mix(.1f,-.17f,t),Cos(a)*(.212f-.012f*t)));
            m.Sweep(p,new[]{r,r},Iron,8); foreach(int k in new[]{0,11}) m.Dome(p[k],Flat(p[k]),.0145f,Brass,.8f,9);
        }
        foreach(var(y,r,w) in new[]{(.1f,.186f,.034f),(-.035f,.182f,.02f),(-.17f,.168f,.03f)}) m.Ribbon(Loop(48,a=>P(Sin(a)*r,y,Cos(a)*(r+.028f))),Out(48),w,.013f,Iron,true);
        foreach(int q in Sides) m.Sweep(new[]{P(q*.12f,.1f,.06f),P(q*.07f,.2f,.03f),P(0,.24f,0)},new[]{.0095f,.0095f},Iron,7,1,null,9);
        m.Lathe(new[]{(-.012f,.03f),(.006f,.034f),(.018f,.02f)},Brass,14,P(0,.24f,0));
    }
}

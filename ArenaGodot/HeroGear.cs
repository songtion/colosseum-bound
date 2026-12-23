using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// Weapons, shield, cloaks, tails and wings. Weapons are relative to the fist:
// +Y follows the shaft, +Z is the cutting edge, the same sizes as Arsenal.cs.
public static class HeroGear
{
    static readonly Mat Iron=new(0x5d5f6b,1,.5f,0,3,0x43434f), Steel=new(0x98a2ae,1,.7f,0,3), Edge=new(0xc6ccd0,1,.8f), Dark=new(0x3c3b48,1,.5f,0,3), Bronze=new(0xb27a34,1,.65f,0,3,0x8a5626,0xd09a48),
        Gold=new(0xdb9c36,1,.8f,0,0,0,0xf0bd58), Brass=new(0xb9772a,1,.6f), Leather=new(0x4e2d20,0,.25f,0,2), Strap=new(0x7b4a2b,0,.3f,0,2), Wood=new(0x5a3a26,0,.15f,0,1,0x38231a,0x7c5436),
        Bone=new(0xe2d3ac,0,.4f,0,0,0xa98a5c,0xf3e9cd), Ember=new(0xff6a1e,0,.3f,1), Core=new(0xffd98a,0,.3f,1), Ruby=new(0xd8242a,0,.9f,.45f), Blue=new(0x5ac8ff,0,.3f,1), Horn=new(0x4a372f,0,.45f,0,0,0x2a201e,0xa8957a);
    /// <summary>Cape cloth: the shader weaves the crest of the class into it (grain 7).</summary>
    internal static readonly Mat Figured=new(0x808080,0,.08f,0,7,0x3c3840,0x9c9690,2);
    static readonly Mat Cloth=new(0x808080,0,.08f,0,1,0x3c3840,0x9c9690,2), Deep=new(0x58535c,0,.08f,0,1,0x35313a,0x6c6668,2), Skin=new(0x808080,0,.3f,0,0,0,0,1);
    static readonly int[] Sides={-1,1};

    static void Grip(Sculpt m,float lo,float hi,float r,Mat wrap,int turns)
    {
        m.Sweep(new[]{Y*lo,Y*hi},new[]{r,r},Leather,14);
        var p=Trace(turns*18,t=>P(Sin(t*Tau*turns)*r*1.02f,Mix(lo+.012f,hi-.012f,t),Cos(t*Tau*turns)*r*1.02f)); m.Ribbon(p,p.Select(Flat).ToArray(),(hi-lo)/turns*.86f,.006f,wrap);
    }
    static void Ring(Sculpt m,float y,float r,float h,Mat mat,int n=20)=>m.Lathe(new[]{(y-h*.5f,r*.85f),(y-h*.36f,r),(y+h*.36f,r),(y+h*.5f,r*.85f)},mat,n);

    /// <summary>Forged blade through rows of (height, forward shift, half width).</summary>
    static void Blade(Sculpt m,float thick,bool single,(float y,float shift,float w)[] rows,float notch=0,Mat inlay=null)
    {
        const int n=64; var sh=rows.Select(r=>(r.y,r.shift)).ToArray(); var wd=rows.Select(r=>(r.y,r.w)).ToArray(); float y0=rows[0].y,y1=rows[^1].y;
        (float z,float x)[] half=single?new[]{(1f,.02f),(.72f,.32f),(.38f,.8f),(.12f,.92f),(-.28f,.72f),(-.62f,.86f),(-.92f,.95f),(-1f,.6f)}
            :new[]{(1f,.02f),(.74f,.34f),(.4f,.9f),(.24f,.95f),(.1f,.6f),(-.1f,.6f),(-.24f,.95f),(-.4f,.9f),(-.74f,.34f),(-1f,.02f)};
        var v=new List<V>(); var f=new List<int[]>(); int ring=half.Length*2;
        for(int i=0;i<n;i++)
        {
            float t=i/(n-1f),y=Mix(y0,y1,t),w=Max(.0012f,Curve(y,wd)),s=Curve(y,sh),k=thick*(1-.55f*t)*Smooth(1.02f,.86f,t); float chip=notch>0 && i%13 is 5 or 6?notch:0;
            V At(float z,float x)=>P(x*Max(k,.0008f),y,s+w*z-(z>.9f?chip:0));
            foreach(var(z,x) in half) v.Add(At(z,x)); foreach(var(z,x) in half.Reverse()) v.Add(At(z,-x));
        }
        Grid(f,n,ring,false,true); Cap(v,f,0,ring); Cap(v,f,(n-1)*ring,ring);
        m.Emit(v,f,Steel,26,(p,_,c)=>
        {
            float w=Max(.002f,Curve(p.Y,wd)),z=(p.Z-Curve(p.Y,sh))/w; float e=single?Smooth(.42f,.62f,z):Smooth(.45f,.66f,Abs(z));
            c=c.Lerp(Hex(0x565a68),.7f*(single?Bell(z+.28f,.2f):Bell(z,.17f))); return c.Lerp(Hex(0xd6dbdc),e);
        },0);
        if(inlay!=null) foreach(int q in Sides) for(int i=0;i<6;i++)
        {
            float y=Mix(y0,y1,.12f+.095f*i),s=Curve(y,sh)-(single?.28f*Curve(y,wd):0),l=.018f; V c=P(q*thick*(single?.76f:.66f)*(1-.55f*(y-y0)/(y1-y0)),y,s);
            m.Sweep(new[]{c-Y*l,c+Y*l},new[]{.0045f,.0045f},inlay,4,.6f,X); m.Sweep(new[]{c+P(0,-.006f,-.011f),c+P(0,.008f,.011f)},new[]{.004f,.003f},inlay,4,.6f,X);
        }
    }
    static void Guard(Sculpt m,float half,float bend,Mat mat,float y=.15f)
    {
        m.Block(P(.06f,.05f,.1f),mat,Y*y,null,.012f); foreach(int q in Sides) m.Dome(P(q*.03f,y,0),X*q,.022f,Ruby,.7f,12);
        foreach(int q in Sides)
        {
            m.Sweep(new[]{P(0,y,q*.03f),P(0,y+bend*.25f,q*half*.6f),P(0,y+bend,q*half)},new[]{.026f,.019f,.022f},mat,8,.8f,X,10); m.Dome(P(0,y+bend,q*(half+.006f)),Z*q,.027f,Gold,1,12);
        }
    }

    public static Sculpt Knife(bool hook)
    {
        var m=new Sculpt(); Grip(m,-.12f,.12f,.026f,Strap,6); Ring(m,-.13f,.04f,.03f,Brass); m.Dome(Y*-.14f,-Y,.036f,Iron,.9f,12); Ring(m,.125f,.036f,.022f,Gold);
        if(hook){ Guard(m,.085f,.02f,Bronze); Blade(m,.02f,true,new[]{(.165f,0f,.04f),(.27f,-.012f,.046f),(.42f,-.03f,.062f),(.57f,.0f,.066f),(.69f,.075f,.045f),(.775f,.175f,.002f)},.006f); }
        else
        {
            Guard(m,.1f,.045f,Iron); Blade(m,.021f,false,new[]{(.165f,0f,.042f),(.26f,.0f,.056f),(.4f,.0f,.05f),(.56f,.012f,.04f),(.77f,.06f,.0015f)},0,new Mat(0x9a5cff,0,.3f,1));
            for(int i=0;i<3;i++) m.Sweep(new[]{P(0,.24f+.08f*i,-.04f),P(0,.25f+.08f*i,-.075f+.006f*i),P(0,.21f+.08f*i,-.1f+.01f*i)},new[]{.018f,.013f,.001f},Steel,6,.45f,X,7);
        }
        return m;
    }
    public static Sculpt Saber()
    {
        var m=new Sculpt(); Grip(m,-.13f,.12f,.026f,Strap,7); m.Sweep(new[]{P(0,-.12f,0),P(0,-.165f,.01f),P(0,-.185f,.05f)},new[]{.03f,.032f,.012f},Gold,10,1,null,8); Ring(m,.12f,.036f,.022f,Gold); Guard(m,.12f,-.03f,Gold);
        m.Sweep(new[]{P(0,.13f,.1f),P(0,.05f,.115f),P(0,-.07f,.1f),P(0,-.16f,.045f)},new[]{.011f,.013f,.013f,.009f},Gold,8,1,null,14);
        Blade(m,.02f,true,new[]{(.165f,0f,.04f),(.34f,-.02f,.043f),(.6f,-.025f,.05f),(.8f,.005f,.054f),(.93f,.055f,.036f),(1.02f,.115f,.0015f)},0,new Mat(0xff9a3a,0,.3f,1));
        foreach(int q in Sides) m.Shell((u,v)=>P(q*(.03f+.02f*Sin(v*3)),-.17f-.16f*v,.03f+(u-.5f)*.03f+.05f*v),5,9,.005f,new Mat(0x9a2a24,0,.08f,0,1),V.Zero);
        return m;
    }
    public static Sculpt Sword()
    {
        var m=new Sculpt(); Grip(m,-.15f,.12f,.029f,Strap,7); Ring(m,.125f,.04f,.024f,Gold); Ring(m,-.155f,.042f,.02f,Gold);
        m.Lathe(new[]{(-.012f,.044f),(0,.058f),(.012f,.044f)},Gold,8,Y*-.2f,Turn(Z,PI/2),20); m.Dome(P(.012f,-.2f,0),X,.028f,Blue,.6f,12); m.Dome(P(-.012f,-.2f,0),-X,.028f,Blue,.6f,12);
        Guard(m,.19f,.045f,Bronze); Blade(m,.026f,false,new[]{(.17f,0f,.062f),(.3f,0f,.066f),(.6f,0f,.058f),(1.02f,0f,.052f),(1.16f,0f,.042f),(1.3f,0f,.0015f)},0,Blue);
        // Side lugs above the guard.
        foreach(int q in Sides) m.Sweep(new[]{P(0,.225f,q*.05f),P(0,.25f,q*.1f),P(0,.3f,q*.115f)},new[]{.02f,.014f,.001f},Steel,6,.5f,X,7);
        return m;
    }
    public static Sculpt Spear()
    {
        var m=new Sculpt(); m.Sweep(new[]{Y*-.8f,Y*.8f},new[]{.027f,.027f},Wood,14);
        foreach(float g in new[]{0f,-.41f}){ var s=new Sculpt(); Grip(m,g-.1f,g+.1f,.03f,Strap,5); foreach(int q in Sides) Ring(m,g+q*.108f,.038f,.02f,Bronze); }
        Ring(m,-.8f,.042f,.06f,Bronze); m.Sweep(new[]{Y*-.82f,Y*-.96f},new[]{.034f,.001f},Iron,6,1,null,0,2,.05f,20);
        m.Lathe(new[]{(.62f,.03f),(.64f,.05f),(.68f,.046f),(.78f,.052f),(.82f,.066f),(.85f,.05f)},Bronze,16); Ring(m,.68f,.056f,.024f,Gold);
        Blade(m,.03f,false,new[]{(.83f,0f,.035f),(.9f,0f,.075f),(1.0f,0f,.104f),(1.1f,0f,.085f),(1.28f,0f,.045f),(1.47f,0f,.0015f)},0,Ember);
        foreach(int q in Sides){ m.Sweep(new[]{P(0,.84f,q*.03f),P(0,.86f,q*.12f),P(0,.95f,q*.165f)},new[]{.024f,.018f,.001f},Steel,6,.5f,X,9); }
        for(int k=0;k<2;k++) m.Shell((u,v)=>P((k==0?.03f:-.03f)*(1+.6f*v)+.02f*Sin(v*7+k),.66f-u*.09f*(1-.35f*v)-.3f*v-.03f*Sin(v*6),-.03f-.3f*v+.025f*Sin(v*8+u*2+k)),7,18,.006f,k==0?Cloth:Deep,P(k==0?-1:1,.4f,0),false,"v1",.014f,.006f,Gold);
        for(int i=0;i<12;i++){ float a=i*Tau/12; V d=P(Sin(a),0,Cos(a)),o=Y*.64f+d*.035f; m.Sweep(new[]{o,o+d*.035f-Y*.03f,o+d*.028f-Y*.12f},new[]{.011f,.015f,.001f},Cloth,6,.7f,null,7,2,.15f); }
        return m;
    }
    public static Sculpt Kite()
    {
        var m=new Sculpt();
        V2 Outline(float a){ float s=Sin(a),c=Cos(a); return c>0?new(s*.3f,.07f+Pow(c,.62f)*.34f):new(s*.3f*Pow(Max(0,1+c*.985f),.42f)*Mix(1,1.25f,-c),.07f-Pow(-c,1.15f)*.6f); }
        V Face(float u,float v){ var o=Outline(u*Tau)*v; return P(o.X,o.Y,.24f-1.35f*o.X*o.X-.16f*o.Y*o.Y+.02f*Bell(o.X,.05f)*(1-v)); }
        var steel=new Mat(0x7f8896,1,.6f,0,3,0x636a7c);
        m.Shell(Face,72,14,.02f,Cloth,P(0,0,-.4f),true,"v1",.05f,.02f,steel,null,.02f);
        m.Shell((u,v)=>Face(u,Mix(.02f,.97f,v))-Z*.022f,40,6,.01f,Wood,P(0,0,.8f),true);
        for(int i=0;i<18;i++){ V p=Face((i+.5f)/18,.975f); m.Dome(p+Z*.012f,Z,.013f,Gold,.7f,8); }
        // Cross bands and a winged lion boss of the seventh gate.
        V On(float x,float y,float up=.004f)=>P(x,y,.24f-1.35f*x*x-.16f*y*y+.02f*Bell(x,.05f)+up);
        foreach(var line in new[]{Trace(24,t=>On(0,Mix(-.5f,.385f,t))),Trace(20,t=>On(Mix(-.275f,.275f,t),.1f))}) m.Ribbon(line,line.Select(_=>Z).ToArray(),.046f,.013f,Gold);
        V c0=On(0,.1f); m.Lathe(new[]{(-.02f,.11f),(.014f,.112f),(.026f,.098f),(.026f,.082f),(.014f,.076f)},Bronze,32,c0,Turn(X,PI/2)); m.Dome(c0+Z*.004f,Z,.076f,steel,.85f,24); m.Dome(c0+Z*.062f,Z,.026f,Blue,.9f,14);
        for(int i=0;i<8;i++){ float a=i*Tau/8+PI/8; V d=P(Sin(a),Cos(a),0); m.Sweep(new[]{c0+d*.105f+Z*.006f,c0+d*(i%2==0?.19f:.165f)-Z*.012f},new[]{.02f,.001f},Gold,4,.6f,Z,0,2,.05f,20); }
        foreach(int q in Sides) for(int i=0;i<3;i++) m.Dome(On(q*.02f,-.16f-.1f*i,.016f)-X*q*.02f,Z,.014f,Bronze,.8f,8);
        foreach(float y in new[]{-.08f,.1f}) m.Sweep(new[]{P(-.12f,y,.17f),P(0,y,.02f),P(.12f,y,.17f)},new[]{.018f,.018f},Leather,8,.5f,Y,11);
        return m;
    }
    public static Sculpt Sceptre()
    {
        var m=new Sculpt();
        m.Sweep(Trace(40,t=>P(.012f*Sin(t*17),Mix(-.78f,.56f,t),.012f*Cos(t*13))),Enumerable.Range(0,40).Select(i=>.03f+.0045f*Sin(i*1.7f)).ToArray(),Wood,12);
        for(int k=0;k<2;k++) m.Sweep(Trace(70,t=>{ float a=t*Tau*4+k*PI; return P(Sin(a)*.036f,Mix(-.74f,.56f,t),Cos(a)*.036f); }),new[]{.011f,.013f},k==0?Wood:Brass,7);
        Grip(m,-.1f,.1f,.042f,Strap,5); foreach(float y in new[]{-.11f,.11f,.44f}) Ring(m,y,.052f,.03f,Gold); m.Sweep(new[]{Y*-.78f,Y*-.9f},new[]{.036f,.001f},Iron,6,1,null,0,2,.05f,20);
        m.Lathe(new[]{(.5f,.04f),(.54f,.07f),(.58f,.082f),(.62f,.066f)},Bronze,12);
        for(int i=0;i<6;i++)
        {
            // Claws of root and horn close over the ember.
            float a=i*Tau/6; V d=P(Sin(a),0,Cos(a)),s=d.Cross(Y);
            m.Sweep(new[]{Y*.57f+d*.05f,Y*.67f+d*.15f+s*.02f,Y*.82f+d*.19f+s*.045f,Y*.96f+d*.13f+s*.03f,Y*(1.05f+.05f*(i%2))+d*.035f},new[]{.032f,.034f,.028f,.019f,.001f},i%2==0?Horn:Wood,9,.8f,null,16);
            m.Sweep(new[]{Y*.68f+d*.165f,Y*.7f+d*.23f,Y*.76f+d*.27f},new[]{.02f,.013f,.001f},Bone,7,1,null,7);
        }
        var gem=new V2[]{new(0,-.13f),new(.075f,-.05f),new(.082f,.05f),new(0,.15f),new(-.082f,.05f),new(-.075f,-.05f)};
        m.Lathe(new[]{(.69f,.012f),(.76f,.078f),(.82f,.092f),(.9f,.06f),(.97f,.004f)},Ember,6,default,null,10); m.Lathe(new[]{(.73f,.01f),(.8f,.094f),(.86f,.012f)},Core,6,default,Turn(Y,.5f),10);
        for(int i=0;i<4;i++){ float a=i*Tau/4+.4f; V o=Y*(.8f+.1f*Sin(i*2f))+P(Sin(a),0,Cos(a))*.25f; m.Lathe(new[]{(-.026f,.001f),(0,.013f),(.032f,.001f)},Ember,5,o,Turn(Z,.4f*i),10); }
        foreach(int q in Sides){ m.Sweep(new[]{P(q*.045f,.44f,0),P(q*.07f,.36f,.01f),P(q*.06f,.26f,.02f)},new[]{.004f,.004f},Brass,5,1,null,7); m.Dome(P(q*.06f,.25f,.02f),-Y,.016f,q>0?Ruby:Gold,1.2f,10); }
        return m;
    }

    /// <summary>Weapon meshes by class: right hand, then left hand (may be null).</summary>
    public static (Sculpt,Sculpt) Arms(int kind)
    {
        Seed(300+kind); Sculpt Of(Action<Sculpt> make){ var m=new Sculpt(); make(m); return m; }
        return kind switch{0=>(Knife(false),null),1=>(Of(HeroPaladin.Hammer),null),2=>(Spear(),null),3=>(Knife(true),null),4=>(Saber(),Saber()),5=>(Sword(),Kite()),6=>(Of(HeroBerserker.Axe),null),_=>(Sceptre(),null)};
    }

    public static Sculpt Cloak(int kind)
    {
        Seed(330+kind); var m=new Sculpt();
        float width=kind switch{1=>.3f,3=>.3f,6=>.25f,7=>.36f,_=>.3f},length=kind switch{1=>1.18f,2=>.98f,3=>.84f,6=>.74f,7=>1.3f,5=>1.16f,_=>1.06f}; bool swift=kind is 0 or 3 or 4,torn=kind is 0 or 3 or 6;
        V Fall(float u,float v)
        {
            float a=(u-.5f)*2,q=Max(v,0),w=width+.26f*Smooth(0,1,v),ph=a*(6.5f+kind%3)+kind,depth=.012f+.058f*Smooth(.05f,.9f,v),fold=depth*(Cos(ph+.7f*Sin(v*2.2f))+.35f*Cos(ph*2.1f+1+v));
            float hem=torn?.09f*Abs(Sin(a*7+kind))+.05f*Sin(a*17):.03f*Sin(a*5+1);
            return P(a*w+.035f*Sin(v*3.6f+kind)*v+.02f*v*Sin(ph),.045f-v*length*(1-.1f*a*a)-.11f*a*a*(1-.5f*v)+hem*Pow(q,6),-.05f-(swift?.42f:.3f)*Pow(q,1.25f)+.13f*a*a*(1-.45f*v)+fold-.03f*Sin(v*5.5f));
        }
        m.Shell(Fall,84,36,.009f,Figured,P(0,-.5f,3),false,torn?"u0 u1":"v1 u0 u1",.03f,.007f,torn?Deep:kind is 5 or 2?Gold:Bronze);
        if(!torn)
        {
            const float e=.002f; foreach(var(v,w,mat) in new[]{(.9f,.04f,Deep),(.868f,.01f,Gold)})
            { var n=Trace(80,q=>{ float u=Mix(.035f,.965f,q); V c=(Fall(u+e,v)-Fall(u-e,v)).Cross(Fall(u,v+e)-Fall(u,v-e)).Normalized(); return c.Z>0?-c:c; }); m.Ribbon(Trace(80,q=>Fall(Mix(.035f,.965f,q),v)),n,w,.006f,mat); }
        }
        return m;
    }

    static uint Shade(uint c,float k){ uint B(int i)=>(uint)Math.Clamp((c>>i&255)*k,0,255); return B(16)<<16|B(8)<<8|B(0); }
    /// <summary>Fur tail: a tapered core dressed in overlapping locks.</summary>
    static void Brush(Sculpt m,V[] key,float[] r,Mat fur,Mat tip,float shag)
    {
        const int n=26; float K(float t,Func<int,float> g)=>Curve(t*(key.Length-1),Enumerable.Range(0,key.Length).Select(i=>((float)i,g(i))).ToArray());
        var p=Trace(n,t=>P(K(t,i=>key[i].X),K(t,i=>key[i].Y),K(t,i=>key[i].Z))); var w=Enumerable.Range(0,n).Select(i=>Max(.002f,K(i/(n-1f),j=>r[j]))).ToArray();
        m.Sweep(p,w.Select(x=>x*.86f).ToArray(),fur,12); if(shag<=0) return;
        for(int i=1;i<n-1;i++) for(int j=0;j<9;j++)
        {
            V d=(p[i+1]-p[i-1]).Normalized(),x=d.Cross(Y).Normalized(),y=x.Cross(d); float a=(j+.5f*(i%2))/9*Tau; V o=x*Sin(a)+y*Cos(a),at=p[i]+o*w[i]*.78f; float l=shag*(.5f+w[i]*4)*Rand(.8f,1.2f);
            m.Sweep(new[]{at,at+d*l*.4f+o*w[i]*.32f,at+d*l*.8f+o*w[i]*.26f,at+d*l-o*w[i]*.1f},new[]{w[i]*.22f,w[i]*.3f,w[i]*.2f,.001f},i>n*.68f?tip:fur,6,.55f,o,6,2,.16f);
        }
    }
    /// <summary>Tail and wings of a look, hung from the cape bone.</summary>
    public static Sculpt Back(LookDef l,int seed)
    {
        Seed(400+seed); var m=new Sculpt(); uint h=l.Hair!=0?l.Hair:l.Skin; Mat fur=new(h,0,.1f,0,0,Shade(h,.6f),Shade(h,1.2f)),low=new(Shade(h,.6f),0,.1f);
        switch(l.Tail)
        {
            case LookTail.Cat: Brush(m,new[]{P(0,-.58f,-.03f),P(.05f,-.72f,-.28f),P(.1f,-.71f,-.54f),P(.15f,-.54f,-.72f),P(.16f,-.35f,-.76f),P(.11f,-.23f,-.68f)},new[]{.03f,.032f,.031f,.03f,.028f,.012f},fur,low,.075f); break;
            case LookTail.Fox: Brush(m,new[]{P(0,-.58f,-.02f),P(.16f,-.7f,-.32f),P(.36f,-.74f,-.62f),P(.54f,-.66f,-.84f),P(.64f,-.48f,-.92f),P(.62f,-.3f,-.84f)},new[]{.036f,.075f,.12f,.135f,.1f,.012f},fur,new(0xeee2cc,0,.1f),.16f); break;
            case LookTail.Wolf: Brush(m,new[]{P(0,-.58f,-.03f),P(.04f,-.72f,-.26f),P(.08f,-.87f,-.42f),P(.1f,-1.0f,-.52f),P(.09f,-1.14f,-.56f)},new[]{.04f,.075f,.095f,.085f,.012f},fur,low,.15f); break;
            case LookTail.Lizard:
            {
                V[] k={P(0,-.56f,-.02f),P(0,-.76f,-.3f),P(.04f,-.91f,-.6f),P(.12f,-.98f,-.9f),P(.24f,-1f,-1.14f),P(.36f,-.98f,-1.3f)}; float[] r={.12f,.1f,.076f,.052f,.03f,.004f};
                float K(float t,Func<int,float> g)=>Curve(t*5,Enumerable.Range(0,6).Select(i=>((float)i,g(i))).ToArray()); var p=Trace(40,t=>P(K(t,i=>k[i].X),K(t,i=>k[i].Y),K(t,i=>k[i].Z)));
                m.Sweep(p,Enumerable.Range(0,40).Select(i=>Max(.003f,K(i/39f,j=>r[j])*(1+.03f*(i%2)))).ToArray(),Skin,16); for(int i=1;i<36;i+=2){ float w=K(i/39f,j=>r[j]); V d=(p[i+1]-p[i-1]).Normalized(),o=(Y-d*d.Y).Normalized(); m.Sweep(new[]{p[i]+o*w*.85f,p[i]+o*(w*1.2f+.03f)+d*.02f,p[i]+o*(w+.055f)+d*.07f},new[]{w*.3f,w*.2f,.001f},Horn,6,.5f,X,6); }
                break;
            }
            case LookTail.Demon:
            {
                m.Sweep(new[]{P(0,-.58f,-.03f),P(.05f,-.77f,-.28f),P(.17f,-.83f,-.56f),P(.3f,-.68f,-.78f),P(.33f,-.5f,-.84f)},new[]{.03f,.024f,.02f,.016f,.013f},Skin,10,1,null,28);
                m.Prism(new V2[]{new(0,.15f),new(.055f,.02f),new(.075f,-.045f),new(.016f,-.018f),new(-.016f,-.018f),new(-.075f,-.045f),new(-.055f,.02f)},-.012f,.012f,Horn,.006f,.006f,Turn(X,-.25f)*Turn(Y,.5f),P(.335f,-.48f,-.845f)); break;
            }
            case LookTail.Rabbit: for(int i=0;i<46;i++){ float y=1-2*(i+.5f)/46,a=i*2.4f,q=Sqrt(1-y*y); V d=P(Sin(a)*q,y,Cos(a)*q),c=P(0,-.62f,-.1f); m.Sweep(new[]{c,c+d*.05f,c+d*.075f,c+d*.088f-Y*.01f},new[]{.02f,.026f,.017f,.001f},fur,6,.8f,null,6,2,.12f); } break;
            case LookTail.Bull:
                m.Sweep(new[]{P(0,-.58f,-.05f),P(.02f,-.74f,-.2f),P(.03f,-.9f,-.26f),P(.03f,-1.02f,-.26f)},new[]{.022f,.016f,.013f,.011f},Skin,9,1,null,18);
                for(int i=0;i<16;i++){ float a=i*2.4f,q=Sqrt(i/16f); V d=P(Sin(a)*q,0,Cos(a)*q),c=P(.03f,-1.0f,-.26f); m.Sweep(new[]{c,c+d*.03f-Y*.06f,c+d*.04f-Y*.13f,c+d*.01f-Y*Rand(.18f,.24f)},new[]{.01f,.017f,.014f,.001f},low,6,.8f,null,7,2,.14f); } break;
        }
        if(l.Wings==LookWings.None) return m;
        bool bat=l.Wings==LookWings.Bat; float span=l.Height<.8f?.65f:1; uint wc=l.Hair==0x101014?0x2a2832u:0xeee6d6u; Mat[] plume={new(wc,0,.15f,0,0,Shade(wc,.62f),Shade(wc,1.1f)),new(Shade(wc,.82f),0,.15f,0,0,Shade(wc,.5f),wc)};
        foreach(int q in Sides)
        {
            V R(float x,float y,float z)=>P(q*.09f,-.08f,-.05f)+P(q*x,y,z)*span; V root=R(0,0,0),elbow=R(.3f,.3f,-.2f),wrist=R(.6f,.25f,-.3f);
            if(bat)
            {
                m.Sweep(new[]{root,root.Lerp(elbow,.5f)+Y*.02f,elbow},new[]{.034f,.027f,.026f},Skin,10,1,null,9); m.Sweep(new[]{elbow,elbow.Lerp(wrist,.5f)+Y*.03f*span,wrist},new[]{.026f,.02f,.02f},Skin,10,1,null,9); m.Sweep(new[]{wrist,wrist+P(q*.02f,.06f,.02f)*span,wrist+P(q*.0f,.13f,.05f)*span},new[]{.018f,.012f,.001f},Bone,8,1,null,8);
                V[] tip={R(.86f,-.16f,-.4f),R(.68f,-.48f,-.36f),R(.42f,-.6f,-.27f),R(.14f,-.5f,-.13f)};
                V Finger(int i,float t)=>wrist.Lerp(tip[i],t)+P(q*.05f,.05f,-.03f)*(span*Sin(PI*t)*(1-.2f*i));
                for(int i=0;i<4;i++){ int k=i; m.Sweep(Trace(12,t=>Finger(k,t)),new[]{.0145f,.003f},Skin,7); }
                for(int i=0;i<4;i++)
                {
                    int k=i; V A(float t)=>Finger(k,t); V B(float t)=>k<3?Finger(k+1,t):elbow.Lerp(root,Min(1,t*1.3f)).Lerp(R(.02f,-.34f,-.04f),Smooth(.55f,1,t));
                    m.Shell((u,v)=>A(v).Lerp(B(v),u)+Y*.09f*span*Sin(PI*u)*v*v+Z*(-.02f*Sin(PI*u)*v),9,12,.005f,Cloth,P(q*.3f,0,1.5f));
                }
            }
            else
            {
                m.Sweep(new[]{root,elbow,wrist,R(.76f,.1f,-.34f)},new[]{.04f,.044f,.034f,.01f},plume[0],10,.7f,Z,22);
                for(int row=0;row<3;row++)
                {
                    int n=row==0?15:row==1?14:12;
                    for(int i=0;i<n;i++)
                    {
                        float t=(i+.5f*(row%2))/n,arm=Mix(.04f,.98f,t); V on=(arm<.5f?root.Lerp(elbow,arm*2):elbow.Lerp(wrist,arm*2-1))+Z*.012f*row; float len=(row==0?Mix(.42f,.72f,t):row==1?Mix(.26f,.42f,t):.17f)*span,ang=Mix(-.12f,1.02f,t*t);
                        V d=P(q*Sin(ang),-Cos(ang),-.16f-.1f*t).Normalized(),s=d.Cross(Z).Normalized(); float w=(row==0?.038f:.034f)*span;
                        m.Shell((u,v)=>{ float a=(u-.5f)*2,e=w*Pow(Max(0,1-Pow(Max(v,0),3.2f)),.6f)*(.55f+.45f*Smooth(0,.25f,v))+.0008f; return on+d*(len*v)+s*(a*e)+Z*(.008f*(1-a*a)+.018f*v*v); },5,9,.0045f,plume[(i+row)%2],on+Z*-1);
                        m.Sweep(new[]{on+Z*.011f,on+d*len*.92f+Z*.026f},new[]{.0035f,.001f},plume[1],4);
                    }
                }
            }
        }
        return m;
    }
}

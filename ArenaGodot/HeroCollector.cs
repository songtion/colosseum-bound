using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// The debt collector behind the cellar desk, sculpted in code: a hooded dead
// thing with ember eyes and gold teeth, crimson mantle hung with coins. Parts
// match the meshes Cellar already animates (body, sleeves, cuffs, hands).
public static class HeroCollector
{
    static readonly Mat Robe=new(0x33233a,0,.05f,0,1,0x1b1220,0x463250), Mantle=new(0x7d161f,0,.07f,0,1,0x470d17,0x942227),
        Hood=new(0x4a2a3a,0,.07f,0,1,0x2c1823,0x643a4a), Void=new(0x0c080d), Gold=new(0xd6973a,1,.8f,0,0,0,0xf0bd5c), Brass=new(0xa8702e,1,.6f),
        Iron=new(0x55525f,1,.5f,0,3), // Grain 4 sits in the hood's shadow: the shader keeps it almost black.
        Bone=new(0xbcb393,0,.3f,0,4), Tooth=new(0xdccb9c,0,.5f,0,4,0xb39a64), GoldTooth=new(0xf0b440,1,.9f,0,4),
        Fur=new(0x6b5a5c,0,.05f,0,0,0x352a30,0xa39186), DarkFur=new(0x43363e,0,.05f,0,0,0x221a21,0x6d5b60), Flesh=new(0x9a8a78,0,.3f), Knuckle=new(0xc4a98c,0,.3f),
        Nail=new(0x251c1d,0,.6f), Ruby=new(0xe01c1c,0,.9f,.55f), Emerald=new(0x24a866,0,.9f,.35f), Ember=new(0xff3a16,0,.3f,1), Core=new(0xffd070,0,.3f,1),
        Leather=new(0x54321f,0,.25f,0,2), Ivory=new(0xc9b48a,0,.08f,0,1,0x967e5c);

    public static Dictionary<string,Sculpt> Build(V[] shoulders,V[] elbows,V[] wrists,V origin)
    {
        Seed(31);
        var parts=new Dictionary<string,Sculpt>();
        Sculpt New(string name)=>parts[name]=new Sculpt();
        var body=New("Body");
        Gown(body); Cowl(body); Skull(body); Chains(body);
        for(int n=0;n<2;n++)
        {
            int s=n*2-1; V a=shoulders[n]-origin,b=elbows[n]-origin,c=wrists[n]-origin;
            Sleeve(New("Upper"+n),a,b); Cuff(New("Lower"+n),b,c); Claw(New("Hand"+n),c,s);
        }
        foreach(var p in parts.Values) p.Shift(origin);
        return parts;
    }

    static void Gown(Sculpt m)
    {
        V Skirt(float u,float v)
        {
            float a=u*Tau,y=Mix(.36f,1.75f,v),f=1+(.035f*Cos(a*13+v*2)+.02f*Cos(a*29+1))*(1-.5f*v);
            return P(Sin(a)*Curve(v,(0,.82f),(.5f,.62f),(.8f,.66f),(1,.5f))*f,y,Cos(a)*Curve(v,(0,.42f),(.5f,.42f),(.8f,.46f),(1,.36f))*f+.06f*v);
        }
        m.Shell(Skirt,120,26,.02f,Robe,P(0,1,0),true);
        // Gold-edged stole down the front, sash and buckle at the desk line.
        foreach(int s in new[]{-1,1})
        {
            var p=Trace(26,t=>Skirt((s*(.04f+.012f*t)+1)%1,Mix(.36f,.95f,t))+Z*.022f);
            m.Ribbon(p,Away(p,P(0,1,-.6f)),.15f,.016f,Ivory);
            foreach(int e in new[]{-1,1}) m.Ribbon(p.Select(q=>q+X*e*.07f+Z*.008f).ToArray(),Away(p,P(0,1,-.6f)),.018f,.012f,Gold);
            for(int i=5;i<25;i+=4) m.Dome(p[i]+Z*.014f,Z,.024f,Gold,.5f,12);
        }
    }

    static V Drape(float u,float v)
    {
        float a=u*Tau,s=Sin(a),c=Cos(a),front=Smooth(.35f,1,c),q=Max(v,0);
        float rx=Curve(v,(0,.38f),(.35f,.64f),(.65f,.89f),(.85f,.975f),(1,1.0f)),rz=Curve(v,(0,.36f),(.35f,.44f),(.65f,.52f),(.85f,.57f),(1,.6f));
        float fold=1+.038f*Pow(q,1.5f)*Cos(a*14+.8f*Sin(a*3))+.014f*q*Cos(a*31+2);
        float y=Curve(v,(0,1.96f),(.35f,1.91f),(.65f,1.77f),(.85f,1.6f),(1,1.42f))-.13f*front*q-.05f*q*Abs(c)*(1-front);
        return P(s*rx*fold,y+.014f*Pow(q,5)*Cos(a*14),c*rz*fold+.1f);
    }
    static readonly V Mid=P(0,1.45f,.05f);

    static void Tuft(Sculpt m,V at,V dir,V fall,float len,float r,Mat mat)
    {
        V side=dir.Cross(fall).Normalized()*Rand(-.25f,.25f)*len; float j=Rand(.9f,1.35f)*len;
        m.Sweep(new[]{at,at+dir*j*.35f+fall*j*.2f+side*.3f,at+dir*j*.42f+fall*j*.65f+side*.7f,at+dir*j*.3f+fall*j+side},
            new[]{r*.75f,r*.92f,r*.52f,.0015f},mat,6,.6f,dir,5,2,.18f);
    }
    /// <summary>A struck coin: raised rim and a stamped boss, facing `face`.</summary>
    static void Coin(Sculpt m,V at,V face,float r,Mat mat)
    {
        var f=new Basis(new Quaternion(Y,face.Normalized()));
        m.Lathe(new[]{(-.006f,r*.95f),(.006f,r),(.01f,r*.93f),(.01f,r*.8f),(.005f,r*.76f)},mat,18,at,f);
        m.Dome(at+face.Normalized()*.005f,face,r*.36f,mat,.5f,8);
    }

    static void Cowl(Sculpt m)
    {
        m.Shell(Drape,150,30,.022f,Mantle,Mid,true,"v1",.05f,.016f,Gold);
        var inner=Trace(151,t=>Drape(t,.9f)); m.Ribbon(inner,Away(inner,Mid),.016f,.011f,Gold);
        // Coins sewn along the hem and stamped studs above them.
        for(int i=0;i<44;i++)
        {
            float u=(i+.5f)/44; V p=Drape(u,1),o=Flat(p-P(0,0,.1f)).Normalized();
            m.Sweep(new[]{p,p-Y*.035f+o*.012f},new[]{.007f,.007f},Brass,5);
            Coin(m,p-Y*Rand(.068f,.078f)+o*.016f,(o+Y*Rand(-.15f,.15f)+Y.Cross(o)*Rand(-.3f,.3f)).Normalized(),.038f,i%5==2?Brass:Gold);
        }
        // Fur collar: three rows, pale outside, dark against the hood.
        for(int row=0;row<6;row++) for(int i=0;i<56;i++)
        {
            float a=(i+.5f*(row%2)+Rand(-.15f,.15f))/56*Tau; V d=P(Sin(a),0,Cos(a));
            V at=Drape((a/Tau+1)%1,Mix(.3f,.52f,Smooth(.1f,1,d.Z))-.055f*row)-d*.012f;
            Tuft(m,at,(d+Y*.25f).Normalized(),(-Y+d*.6f).Normalized(),.15f-.006f*row,.0265f,(row+i)%3==0?DarkFur:Fur);
        }

        V C=P(0,2.17f,.2f);
        V Outer(float u,float v)
        {
            float a=u*Tau,s=Sin(a),c=Cos(a),up=Max(0,c),q=Max(v,0);
            float w=Curve(v,(0,.35f),(.12f,.425f),(.4f,.49f),(.7f,.43f),(.9f,.24f),(1,.03f));
            float hi=Curve(v,(0,.27f),(.12f,.37f),(.4f,.53f),(.7f,.52f),(.9f,.33f),(1,.05f)),lo=Curve(v,(0,.5f),(.4f,.52f),(.8f,.4f),(1,.05f));
            float z=Curve(v,(0,.8f),(.12f,.72f),(.4f,.38f),(.7f,.0f),(.9f,-.22f),(1,-.3f));
            float crease=1+Smooth(.05f,.4f,v)*(.03f*Sin(a*7+v*9)+.018f*Sin(a*15-v*13))+.022f*Bell(v-.2f,.045f)*(.6f+.4f*Cos(a*3))+(.03f*Sin(a*5+1.3f)+.016f*Sin(a*11))*(1-.7f*q);
            float peak=.09f*Pow(up,5)*(1-q)+.07f*Pow(up,7)*Bell(v-.6f,.3f);
            return P(s*w*crease*(1-.4f*up*up*(1-.5f*q)),C.Y+(c>0?hi*c:lo*c)*crease+peak,z+(c>0?.13f*c:.05f*c*c)*(1-q)-.03f*(1-Abs(s))*(1-up)*(1-q));
        }
        m.Shell(Outer,88,38,.03f,Hood,C,true,"v0",.034f,.016f,Gold);
        m.Shell((u,v)=>{ V p=Outer(u,Mix(.05f,1,v)); return C+(p-C)*P(.915f,.92f,.96f); },40,14,.01f,Void,C,true);
        var seam=Loop(88,a=>Outer(a/Tau,.115f)); m.Ribbon(seam,Away(seam,C),.018f,.012f,Gold,true);
        for(int i=0;i<22;i++){ V p=Outer((i+.5f)/22,.062f); m.Dome(p,(p-C)*P(1,1,.4f),.0165f,Brass,.7f,8); }
        // Spiked circlet over the brow with the ruby at its centre.
        var ring=Trace(41,t=>Outer((Mix(-.235f,.235f,t)+1)%1,.215f)); var ru=Away(ring,C);
        m.Ribbon(ring,ru,.066f,.026f,Iron); foreach(float e in new[]{-.036f,.036f}) m.Ribbon(ring.Select(p=>p+Z*e).ToArray(),ru,.016f,.032f,Gold);
        for(int i=2;i<40;i+=4)
        {
            float k=1-Abs(i-20)/26f; V n=(ru[i]+Z*.25f).Normalized();
            if(i==18||i==22) continue;
            m.Sweep(new[]{ring[i]+ru[i]*.01f,ring[i]+n*(.08f+.12f*k)},new[]{.03f,.002f},i%8==2?Iron:Brass,4,1,Z,0,2,.05f,20);
        }
        V gem=ring[20]+P(0,.01f,.045f),gn=P(0,.45f,1).Normalized();
        m.Lathe(new[]{(-.03f,.062f),(.012f,.07f),(.026f,.06f),(.026f,.048f)},Gold,20,gem,new Basis(new Quaternion(Y,gn)));
        m.Dome(gem+gn*.012f,gn,.05f,Ruby,.75f,14);
        m.Sweep(new[]{ring[20]+Y*.01f,ring[20]+P(0,.14f,.01f),ring[20]+P(0,.27f,-.03f)},new[]{.045f,.03f,.002f},Gold,4,1,Z,0,2,.05f,20);
    }

    const float K=2.05f;                    // the skull is modelled at human size, then enlarged
    static readonly V HeadAt=P(0,2.13f,.44f);
    static V H(float x,float y,float z)=>HeadAt+P(x,y,z)*K;
    static void Skull(Sculpt m)
    {
        float Field(V w)
        {
            V p=(w-HeadAt)/K; float x=Abs(p.X); V q=P(x,p.Y,p.Z);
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
            // Furrows over the brow.
            for(int i=0;i<2;i++) d=Carve(d,Rod(q,P(.0f,.083f+.026f*i,.147f-.012f*i),P(.07f,.1f+.026f*i,.119f-.012f*i),.0025f,.0015f),.008f);
            return d*K;
        }
        m.Clay(Field,H(-.17f,-.225f,-.05f),H(.17f,.215f,.2f),.0085f,Bone,(w,n,c)=>
        {
            V p=(w-HeadAt)/K; float x=Abs(p.X);
            c=c.Lerp(Hex(0x7a5d48),.5f*Smooth(-.1f,-.7f,n.Y)).Lerp(Hex(0xe6d8ac),.35f*Smooth(.2f,.9f,n.Z));
            float socket=Bell(P(x-.054f,p.Y-.017f,p.Z-.115f).Length(),.04f);
            c=c.Lerp(Hex(0x3a0d10),Min(1,1.35f*socket)).Lerp(Hex(0xb0301a),.35f*Bell(P(x-.054f,p.Y-.018f,p.Z-.15f).Length()-.04f,.012f));
            c=c.Lerp(Hex(0x24151a),Min(1,1.6f*Bell(P((x-.007f)*1.1f,p.Y+.021f,p.Z-.14f).Length(),.021f)));
            c=c.Lerp(Hex(0x6a4c3e),.45f*Bell(P(x-.105f,p.Y+.075f,p.Z-.07f).Length(),.035f));
            return c.Lerp(Hex(0x3b2a35),.88f*Smooth(.06f,.15f,p.Y));             // hood shadow
        });
        foreach(int s in new[]{-1,1})
        {
            V e=H(s*.0565f,.0215f,.118f); m.Dome(e-Z*.03f,P(-s*.05f,-.05f,1),.027f,Ember,.8f,16); m.Dome(e-Z*.014f,P(-s*.05f,-.05f,1),.014f,Core,.8f,10);
            // Lids cut the embers to a slanted glare.
            m.Sweep(new[]{e+P(-s*.05f,.004f,.0f),e+P(0,.024f,.012f),e+P(s*.055f,.05f,-.004f)},new[]{.02f,.02f,.018f},Bone,8,1,null,8);
        }
        // Dark mouth behind a full grin; every few teeth are gold.
        m.Sweep(new[]{H(-.05f,-.122f,.07f),H(0,-.125f,.112f),H(.05f,-.122f,.07f)},new[]{.04f,.058f,.04f},Void,8,1,null,9);
        for(int i=0;i<11;i++) for(int low=0;low<2;low++)
        {
            float t=(i-5+(low==0?0:.5f))/5f; if(t>1) continue;
            float a=t*1.15f,rx=.064f,rz=.072f,y0=low==0?-.093f:-.158f,y1=low==0?-.1285f:-.1265f,big=1-.22f*Abs(t);
            V B(float y,float o)=>H(Sin(a)*(rx+o),y+.012f*t*t,.074f+Cos(a)*(rz+o));
            bool gilt=low==0?i is 3 or 6 or 9:i is 2 or 5;
            m.Sweep(new[]{B(y0,-.004f),B(Mix(y0,y1,.45f),.002f),B(y1,.0f)},new[]{.0125f*K*.8f*big,.0135f*K*.8f*big,.009f*K*.8f*big},gilt?GoldTooth:Tooth,8,.75f,P(Sin(a),0,Cos(a)),7,2.8f,.1f);
        }
        // Withered neck.
        m.Sweep(new[]{P(0,1.72f,.22f),P(0,1.95f,.36f)},new[]{.13f,.11f},Flesh,16);
    }

    static void Link(Sculpt m,V at,V along,V up,float len,float w,float r,Mat mat)
    {
        V side=along.Cross(up).Normalized();
        m.Sweep(Trace(13,t=>at+along*Cos(t*Tau)*len+side*Sin(t*Tau)*w),new[]{r,r},mat,6,1,up);
    }
    static void Chain(Sculpt m,V[] path,V[] up,float size,Mat mat)
    {
        float left=0; int k=0;
        for(int i=1;i<path.Length;i++)
        {
            float d=path[i].DistanceTo(path[i-1]); V along=(path[i]-path[i-1]).Normalized();
            while(left<=d)
            {
                V n=up[i],flat=k++%2==0?n:(n*.35f+along.Cross(n)).Normalized();
                Link(m,path[i-1]+along*left+n*size*.55f,along,flat,size,size*.62f,size*.24f,mat); left+=size*1.42f;
            }
            left-=d;
        }
    }
    static void Chains(Sculpt m)
    {
        V centre=Drape(0,.8f)+P(0,-.02f,.045f); V nose=P(0,.28f,1).Normalized();
        foreach(int s in new[]{-1,1})
        {
            // Skull-boss clasps on the shoulders carry two heavy chains each.
            V boss=Drape((s*.13f+1)%1,.55f),n=(boss-P(0,1.5f,0)).Normalized();
            var f=new Basis(new Quaternion(Y,n));
            m.Lathe(new[]{(-.02f,.1f),(.014f,.108f),(.03f,.094f),(.03f,.076f),(.018f,.07f)},Gold,28,boss,f);
            for(int i=0;i<8;i++){ float a=i*Tau/8; V d=f*P(Sin(a),0,Cos(a)); m.Sweep(new[]{boss+d*.09f+n*.012f,boss+d*.155f},new[]{.022f,.002f},Brass,4,.7f,n,0,2,.05f,20); }
            m.Dome(boss+n*.014f,n,.064f,Iron,.75f,16); m.Dome(boss+n*.055f,n,.026f,Ruby,.8f,10);
            for(int k=0;k<2;k++)
            {
                float sag=.12f+.14f*k;
                var p=Trace(60,t=>{ float u=s*Mix(.12f,.012f,t),v=Mix(.56f,.8f,t)+sag*Sin(PI*t); return Drape((u+1)%1,Min(v,1.0f)); });
                Chain(m,p,Away(p,Mid),k==0?.034f:.027f,k==0?Gold:Brass);
            }
        }
        // Medallion: a blood ruby in a rayed gold setting.
        var g=new Basis(new Quaternion(Y,nose));
        m.Lathe(new[]{(-.03f,.12f),(.012f,.132f),(.03f,.118f),(.03f,.1f),(.014f,.092f),(.014f,.074f),(.034f,.07f)},Gold,36,centre,g);
        for(int i=0;i<16;i++){ float a=i*Tau/16; V d=g*P(Sin(a),0,Cos(a)); if(i%2==0) m.Sweep(new[]{centre+d*.12f,centre+d*.185f},new[]{.024f,.002f},Gold,4,.7f,nose,0,2,.05f,20); else m.Dome(centre+d*.109f+nose*.024f,nose,.014f,Brass,.8f,8); }
        m.Dome(centre+nose*.022f,nose,.068f,Ruby,.8f,18);
        // A jailer's ring of keys on one side, a fat purse on the other.
        V hook=Drape(.925f,.97f)+P(0,.0f,.04f),ring=hook-Y*.085f;
        m.Sweep(Trace(21,t=>ring+P(Sin(t*Tau)*.075f,Cos(t*Tau)*.075f,0)),new[]{.0095f,.0095f},Iron,7,1,Z);
        for(int i=0;i<4;i++)
        {
            float a=(i-1.5f)*.33f; V d=P(Sin(a),-Cos(a),.05f),side=P(Cos(a),Sin(a),0),top=ring+d*.075f+Z*(.012f*(i%2)); float l=.15f+.02f*(i%3); var mat=i%2==0?Gold:Iron;
            m.Sweep(Trace(13,t=>top+d*.022f+(d*Cos(t*Tau)+side*Sin(t*Tau))*.028f),new[]{.0075f,.0075f},mat,6,1,Z);
            m.Sweep(new[]{top+d*.048f,top+d*l},new[]{.0085f,.0085f},mat,7);
            foreach(float t in new[]{.0f,.026f}) m.Block(P(.036f,.013f,.01f),mat,top+d*(l-.008f-t)+side*.02f,Turn(Z,a),.003f);
        }
        V bag=Drape(.082f,.97f)+P(0,-.15f,.05f);
        m.Clay(p=>{ V q=p-bag; float a=Atan2(q.X,q.Z),d=Ball(q,P(0,-.03f,0),P(.088f,.082f,.07f)); d=Join(d,Rod(q,P(0,.03f,0),P(0,.075f,0),.03f,.036f),.03f); return d+.004f*Sin(a*9)*Smooth(-.06f,.06f,q.Y); },
            bag-P(.12f,.14f,.1f),bag+P(.12f,.13f,.1f),.0075f,Leather);
        m.Ribbon(Loop(20,a=>bag+P(Sin(a)*.04f,.047f,Cos(a)*.04f)),Out(20),.02f,.01f,Gold,true);
        m.Sweep(new[]{bag+Y*.05f,bag+P(0,.17f,-.03f)},new[]{.009f,.009f},Brass,6);
        Coin(m,bag+P(.0f,-.03f,.072f),Z,.034f,Gold);
    }

    static (V u,V w,V d) Axes(V a,V b){ V d=(b-a).Normalized(),u=d.Cross(Y).Normalized(); return (u,u.Cross(d),d); }
    static void Sleeve(Sculpt m,V a,V b)
    {
        var(u0,w,d)=Axes(a,b); float len=a.DistanceTo(b);
        V Tube(float u,float v)
        {
            float t=u*Tau,r=Curve(v,(0,.2f),(.25f,.262f),(.7f,.25f),(1,.235f))-.03f*Pow(Abs(Sin(v*7.5f+t*.5f+.6f*Sin(t))),6)*Smooth(.05f,.4f,v)-.012f*Pow(Abs(Sin(t*4+v*4)),4);
            return a+d*(len*1.06f*v)+(u0*Sin(t)+w*Cos(t))*r;
        }
        m.Lathe(new[]{(-.1f,.05f),(-.06f,.17f),(.0f,.2f),(.1f,.2f)},Robe,20,a,new Basis(new Quaternion(Y,d)));
        m.Shell(Tube,56,26,.02f,Robe,a.Lerp(b,.5f),true);
        m.Dome(b,d,.225f,Robe,.4f,24);
    }
    static void Cuff(Sculpt m,V a,V b)
    {
        var(u0,w,d)=Axes(a,b); float len=a.DistanceTo(b);
        V Tube(float u,float v)
        {
            float t=u*Tau,r=Curve(v,(0,.225f),(.3f,.225f),(.7f,.18f),(1,.14f))-.026f*Pow(Abs(Sin(v*6+t*.5f+.5f*Sin(t))),6)*(1-v)-.01f*Pow(Abs(Sin(t*4+v*3)),4);
            return a+d*(len*.86f*v)+(u0*Sin(t)+w*Cos(t))*r;
        }
        m.Dome(a,-d,.22f,Robe,.55f,24);
        m.Shell(Tube,52,20,.02f,Robe,a.Lerp(b,.4f),true);
        // Flared cuff of crimson cloth bound in engraved gold.
        V Bell2(float u,float v){ float t=u*Tau,r=Mix(.2f,.24f,v)*(1+.018f*Sin(t*10)); return a+d*(len*Mix(.52f,.8f,v))+(u0*Sin(t)+w*Cos(t))*r; }
        m.Shell(Bell2,56,8,.018f,Mantle,a.Lerp(b,.65f),true,"v0 v1",.03f,.014f,Gold);
        var f=new Basis(new Quaternion(Y,d)); float L=len;
        m.Lathe(new[]{(L*.78f,.13f),(L*.78f,.17f),(L*.82f,.182f),(L*.87f,.164f),(L*.96f,.15f),(L*.99f,.157f),(L*1.02f,.15f),(L*1.02f,.11f)},Gold,36,a,f);
        m.Lathe(new[]{(L*1.0f,.115f),(L*1.022f,.105f)},Void,24,a,f);
        for(int i=0;i<10;i++){ float t=(i+.5f)*Tau/10; V o=u0*Sin(t)+w*Cos(t); m.Dome(a+d*(L*.915f)+o*.156f,o,i%2==0?.026f:.016f,i%2==0?Ruby:Brass,.7f,10); }
    }

    /// <summary>Thirteen fingers to a hand, by the owner's order.</summary>
    const int Fingers=13;
    static void Claw(Sculpt m,V wrist,int s)
    {
        // The knuckles fan round the palm like the legs of a spider; long and
        // short fingers alternate so all thirteen can be counted.
        V palm=wrist-X*s*.039f+Z*.13f-Y*.018f; var j=new V[Fingers][];
        for(int i=0;i<Fingers;i++)
        {
            // Tips land an even step apart, so no finger hides another from the chair.
            float t=(i-6)/6f,reach=1-.3f*t*t,rise=i%2==0?.006f:0,over=t*s<-.45f?.05f:0;    // inner tips rest on the ledger
            V k=palm+P(t*.158f,.03f+rise,.1f-.075f*t*t);
            V b=k+P(t*.09f,.01f+rise+over*.3f,.112f*reach),c=b+P(t*.062f,-.07f+over,.066f*reach);
            j[i]=new[]{k-P(t*.05f,.02f,.05f),k,b,c};
        }
        float Hand(V p)
        {
            float d=Join(Rod(p,wrist-Z*.05f,palm,.062f,.06f),Ball(p,palm+Z*.018f,P(.152f,.04f,.092f)),.03f);
            foreach(var q in j)
            {
                d=Join(d,Rod(p,q[0]+Y*.012f,q[1],.013f,.0155f),.01f);
                float f=Join(Rod(p,q[1],q[2],.0138f,.0126f),Rod(p,q[2],q[3],.0126f,.0098f),.005f);
                f=Join(f,Ball(p,q[1]+Y*.003f,V.One*.0168f),.005f); f=Join(f,Ball(p,q[2]+Y*.003f,V.One*.0168f),.006f);
                d=Join(d,f,.004f);
            }
            return d;
        }
        m.Clay(Hand,palm-P(.36f,.13f,.2f),palm+P(.36f,.1f,.34f),.0058f,Flesh,(p,n,c)=>
        {
            c=c.Lerp(Hex(0x5f4a48),.5f*Smooth(0,-.8f,n.Y));
            foreach(var q in j) c=c.Lerp(Hex(0xc9a68a),.5f*Bell(p.DistanceTo(q[1]+Y*.014f),.018f)).Lerp(Hex(0xb98c78),.45f*Bell(p.DistanceTo(q[2]+Y*.012f),.015f)).Lerp(Hex(0x4e3c40),.5f*Bell(p.DistanceTo(q[3]),.02f));
            return c;
        });
        for(int i=0;i<Fingers;i++)
        {
            var q=j[i]; V d=(q[3]-q[2]).Normalized(),o=Flat(q[2]-q[1]).Normalized();
            m.Sweep(new[]{q[3]-d*.006f+Y*.004f,q[3]+d*.018f+o*.008f,q[3]+o*.03f-Y*.036f},new[]{.0095f,.0085f,.001f},Nail,7,.75f,Y,7);
            if((i*5+(s>0?0:2))%4!=0) continue;
            // Pawned rings, never two alike.
            V at=q[1].Lerp(q[2],.45f),along=(q[2]-q[1]).Normalized(),up=(Y-along*along.Y).Normalized();
            m.Lathe(new[]{(-.009f,.0145f),(-.006f,.0185f),(.006f,.0185f),(.009f,.0145f)},Gold,16,at,new Basis(new Quaternion(Y,along)));
            m.Dome(at+up*.018f,up,.0135f,(i+s)%3==0?Emerald:Ruby,.95f,10);
        }
    }

    /// <summary>The cleaver, with the hand that swings it: twelve fingers and a thumb.</summary>
    public static Dictionary<string,Sculpt> Cleaver(V grip)
    {
        Seed(37); var m=new Sculpt();
        m.Sweep(new[]{P(0,-.29f,0),P(0,.29f,0)},new[]{.044f,.047f},Leather,14);
        foreach(var(y,r) in new[]{(-.3f,.074f),(.2f,.078f),(.262f,.07f)}) m.Lathe(new[]{(y-.03f,r*.8f),(y-.022f,r),(y+.022f,r),(y+.03f,r*.8f)},Brass,18);
        (float y,float w)[] cut={(.25f,.07f),(.315f,.33f),(.36f,.375f),(.5f,.41f),(.63f,.43f),(.655f,.405f),(.68f,.43f),(.85f,.438f),(.95f,.436f),(1.05f,.392f),(1.142f,.29f)};
        var v=new List<V>(); var f=new List<int[]>(); (float x,float t)[] half={(.03f,0),(.034f,.03f),(.031f,.6f),(.026f,.76f),(.011f,.92f),(.001f,1)};
        const int n=46; int ring=half.Length*2;
        for(int i=0;i<n;i++)
        {
            float y=Mix(.25f,1.142f,i/(n-1f)),w=Curve(y,cut.Select(c=>(c.y,c.w)).ToArray());
            foreach(var(x,t) in half) v.Add(P(Mix(-.075f,w,t),y,x)); foreach(var(x,t) in half.Reverse()) v.Add(P(Mix(-.075f,w,t),y,-x));
        }
        Grid(f,n,ring,false,true); Cap(v,f,0,ring); Cap(v,f,(n-1)*ring,ring);
        m.Emit(v,f,Iron,30,(p,_,c)=>
        {
            float w=Curve(p.Y,cut.Select(q=>(q.y,q.w)).ToArray()),t=(p.X+.075f)/(w+.075f);
            c=c.Lerp(Hex(0xbfc3c4),Smooth(.7f,.8f,t));
            return c.Lerp(Hex(0x6d1213),.8f*Smooth(.45f,.95f,t)*Smooth(.1f,.5f,Sin(p.Y*19+1)*.6f+Sin(p.Y*47)*.3f));
        },0);
        foreach(int s in new[]{-1,1})
        {
            m.Ribbon(Trace(20,t=>P(-.03f,Mix(.3f,1.08f,t),s*.033f)),Trace(20,_=>Z*s),.04f,.012f,Brass);
            for(int i=0;i<4;i++) m.Dome(P(-.03f,.38f+i*.21f,s*.044f),Z*s,.02f,Gold,.7f,10);
            m.Lathe(new[]{(-.004f,.06f),(.006f,.058f),(.006f,.046f)},Void,20,P(.19f,.99f,s*.03f),Turn(X,s*PI/2));
        }
        const int Curled=Fingers-1;
        float Hand(V p)
        {
            float a=Atan2(p.X,p.Z),d=Join(Slab(p,P(-.06f,-.02f,-.03f),P(.05f,.2f,.065f),.045f),Rod(p,P(-.07f,-.05f,-.06f),P(-.09f,-.12f,-.17f),.062f,.062f),.05f);
            for(int i=0;i<Curled;i++)
            {
                float y=.155f-i*.0335f,q=Math.Clamp(a,-2.5f,1.05f-.1f*(i%3)),r=.066f+.012f*Pow(Abs(Cos(q*1.5f+.4f)),4);
                d=Join(d,p.DistanceTo(P(Sin(q)*r,y+.005f*Sin(q*2+i),Cos(q)*r))-.0163f+.003f*Smooth(.2f,1,q),.003f);
            }
            return Join(d,Rod(p,P(-.05f,-.2f,-.05f),P(.03f,-.05f,.09f),.028f,.022f),.01f);
        }
        m.Clay(Hand,P(-.2f,-.3f,-.26f),P(.14f,.24f,.15f),.006f,Knuckle,(p,nn,c)=>c.Lerp(Hex(0x4e3c40),.45f*Pow(Abs(Sin((p.Y-.155f)*PI/.0335f)),8)).Lerp(Hex(0x5f4a48),.4f*Smooth(0,-.8f,nn.Y)));
        for(int i=0;i<Curled;i++)
        {
            float y=.155f-i*.0335f,e=1.0f-.1f*(i%3); V k=P(Sin(e)*.07f,y,Cos(e)*.07f),o=P(Sin(e),0,Cos(e)),to=P(Cos(e),0,-Sin(e));
            m.Sweep(new[]{k+o*.007f,k+to*.022f+o*.008f,k+to*.05f},new[]{.0115f,.0105f,.001f},Nail,7,.75f,o,6);
            if(i%5!=1) continue;
            V g=P(.024f,y,.068f); o=P(.33f,0,.94f); m.Lathe(new[]{(-.009f,.018f),(-.006f,.021f),(.006f,.021f),(.009f,.018f)},Gold,14,g,Turn(Y,.34f)*Turn(Z,PI/2)); m.Dome(g+o*.018f,o,.013f,Ruby,.9f,9);
        }
        m.Shift(grip);
        return new(){["Cleaver"]=m};
    }
}

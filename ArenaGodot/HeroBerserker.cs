using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// The orc berserker, sculpted in code: bare painted muscle, one tusked iron
// pauldron, wolf pelts and a double axe. Same rig and finish as the paladin.
public static class HeroBerserker
{
    static readonly Mat Hide=new(0x71893f,0,.34f,Slot:1,Key:0x71893f), Iron=new(0x5d5f6b,1,.5f,0,3,0x43434f), Bright=new(0x9aa0a8,1,.65f,0,3),
        Rust=new(0x8a5330,1,.4f,0,3), Brass=new(0xc98a34,1,.7f,0,0,0,0xe3ab4e), Leather=new(0x5b3423,0,.25f,0,2), Strap=new(0x7b4a2b,0,.3f,0,2),
        Trouser=new(0x54433a,0,.08f,0,1,0x3a2c2b), Cloth=new(0xa8231f,0,.08f,0,1,0x5a1019,0xbf3426,2,0xa8231f), Pelt=new(0x6d5a4d,0,.05f,0,0,0x3e3231,0xa08b76),
        Pale=new(0xa8967f,0,.05f,0,0,0x6b5a4f,0xcbbba3), Bone=new(0xe2d3ac,0,.4f,0,0,0xa98a5c,0xf3e9cd), Hair=new(0x33252c,0,.35f,0,0,0x1e1519,0x57404a),
        Rune=new(0xff6a22,0,.3f,1), Black=new(0x1b161e), Nail=new(0x3b3a2c,0,.5f);

    public static Dictionary<string,Sculpt> Build(bool whole=true)
    {
        Seed(21);
        var parts=new Dictionary<string,Sculpt>();
        Sculpt New(string name)=>parts[name]=new Sculpt();
        Chest(New("Chest")); Hips(New("Belt")); Loincloth(New("Tabard")); if(whole){ Cape(New("Cape")); Head(New("Head")); }
        foreach(int s in new[]{-1,1})
        {
            string L=s<0?"R":"L";
            Thigh(New(L+"Thigh"),s); Shin(New(L+"Shin")); Boot(New(L+"Boot"),s);
            Arm(New(L+"Arm"),s); Bracer(New(L+"Bracer"),s); Fist(New(L+"Fist"),s);
        }
        if(whole) Axe(parts["RFist"]);
        return parts;
    }

    /// <summary>Warm yellow on top of the muscles, cool dark green in the folds.</summary>
    static Color Tone(V n,Color c)
        =>c.Lerp(Hex(0xa3b35a),.4f*Smooth(.1f,1,n.Y*.6f+n.Z*.5f)).Lerp(Hex(0x3f5a35),.5f*Smooth(.1f,.9f,-n.Y));
    static Color Smear(V p,Color c,float k)
        =>c.Lerp(Hex(0xa51d1a),k*Smooth(-.35f,.25f,Sin(p.Y*210+Sin(p.X*70)*2)*.35f+Sin(p.X*160+p.Y*60)*.3f+.35f));

    static void Tuft(Sculpt m,V at,V dir,V fall,float len,float r,Mat mat)
    {
        V side=dir.Cross(fall).Normalized()*Rand(-.25f,.25f)*len; float j=Rand(.95f,1.4f)*len;
        m.Sweep(new[]{at,at+dir*j*.35f+fall*j*.2f+side*.3f,at+dir*j*.4f+fall*j*.65f+side*.7f,at+dir*j*.25f+fall*j+side},
            new[]{r*.75f,r*.92f,r*.52f,.0015f},mat,6,.6f,dir,5,2,.16f);
    }

    static void Chest(Sculpt m)
    {
        float Trunk(V p)
        {
            V q=P(Abs(p.X),p.Y,p.Z);
            float d=Slab(p,P(0,.1f,0),P(.205f,.2f,.14f),.12f);
            d=Join(d,Ball(p,P(0,.4f,-.015f),P(.325f,.2f,.19f)),.08f);
            d=Join(d,Ball(q,P(.25f,.33f,-.045f),P(.095f,.19f,.12f)),.05f);
            d=Join(d,Rod(q,P(.25f,.53f,-.03f),P(.05f,.7f,-.02f),.072f,.08f),.05f);
            d=Join(d,Rod(p,P(0,.55f,0),P(0,.76f,.05f),.125f,.112f),.04f);
            d=Join(d,Ball(q,P(.14f,.42f,-.145f),P(.11f,.12f,.065f)),.03f);
            d=Join(d,Ball(q,P(.13f,.435f,.108f),P(.155f,.098f,.082f)),.016f);
            for(int i=0;i<3;i++) d=Join(d,Ball(q,P(.056f,.085f+i*.083f,.13f+.008f*i),P(.056f,.047f,.044f)),.011f);
            for(int i=0;i<3;i++) d=Join(d,Rod(q,P(.15f+.012f*i,.13f+.07f*i,.105f),P(.215f+.012f*i,.17f+.07f*i,.02f),.034f,.036f),.014f);
            d=Carve(d,Rod(p,P(0,.52f,.215f),P(0,.34f,.225f),.006f,.01f),.022f);
            return Carve(d,Rod(p,P(0,-.1f,-.17f),P(0,.5f,-.215f),.01f,.012f),.03f);
        }
        m.Clay(Trunk,P(-.4f,-.13f,-.25f),P(.4f,.76f,.26f),.0085f,Hide,(p,n,c)=>
        {
            c=Tone(n,c);
            if(p.Z>.04f)
            {
                // Three clawed strokes of war paint across the right breast, an old scar on the left.
                for(int i=0;i<3;i++) c=Smear(p,c,.9f*Bell(p.Y-.5f+i*.052f-.28f*(p.X+.17f),.0135f)*Smooth(-.03f,-.07f,p.X)*Smooth(-.31f,-.25f,p.X));
                c=c.Lerp(Hex(0xbccb7e),.55f*Bell(p.Y-.5f+.3f*(p.X-.12f),.006f)*Smooth(.03f,.06f,p.X)*Smooth(.22f,.18f,p.X));
            }
            return c;
        });
        // Walk inward from outside until the skin is met.
        V Skin(V from,V dir)
        {
            float t=0;
            for(int i=0;i<60;i++){ float d=Trunk(from+dir*t); if(d<.002f) break; t+=d*.7f; }
            return from+dir*t;
        }
        void Belt(V2 a,V2 b,int face)
        {
            var path=Trace(22,t=>{ V2 c=a.Lerp(b,t); V o=P(c.X,c.Y,face*.45f); return Skin(o,(P(c.X*.35f,c.Y,0)-o).Normalized()); });
            var up=path.Select(p=>(p-P(p.X*.35f,p.Y,0)).Normalized()).ToArray();
            m.Ribbon(path,up,.066f,.016f,Strap);
            for(int i=2;i<21;i+=3) m.Dome(path[i]+up[i]*.013f,up[i],.0135f,Brass);
        }
        foreach(int s in new[]{-1,1})
        {
            Belt(new(s*.03f,.315f),new(s*.235f,.6f),1); Belt(new(s*.03f,.29f),new(s*.24f,.02f),1);
            Belt(new(s*.02f,.33f),new(s*.24f,.6f),-1); Belt(new(s*.02f,.3f),new(s*.24f,.02f),-1);
        }
        V ring=P(0,.3f,.222f); var tip=Turn(X,PI/2-.05f);
        m.Lathe(new[]{(-.02f,.056f),(-.015f,.074f),(.006f,.08f),(.02f,.072f),(.02f,.056f)},Iron,28,ring,tip);
        m.Lathe(new[]{(0,.056f),(.012f,.054f)},Black,20,ring,tip);
        m.Dome(ring+Z*.012f+Y*.008f,Z,.046f,Bone,.7f,14);
        foreach(int s in new[]{-1,1})
        {
            m.Dome(ring+P(s*.017f,.01f,.036f),P(s*.2f,0,1),.0115f,Rune,.6f,8);
            m.Sweep(new[]{ring+P(s*.02f,-.02f,.026f),ring+P(s*.045f,-.05f,.05f),ring+P(s*.05f,-.012f,.075f)},new[]{.013f,.013f,.001f},Bone,8,1,null,8);
        }
        // Necklace of fangs.
        var cord=Trace(26,t=>{ float a=Mix(-1.5f,1.5f,t); V d=P(Sin(a),0,Cos(a)); return Skin(P(d.X*.42f,.6f-.06f*Cos(a),d.Z*.42f),P(-d.X,-.03f,-d.Z)); });
        m.Sweep(cord,new[]{.0095f,.0095f},Leather,6);
        for(int i=3;i<23;i+=2)
        {
            V p=cord[i],o=Flat(p).Normalized(); float l=.05f+.03f*Bell(i-12.5f,6);
            m.Sweep(new[]{p+Y*.008f,p-Y*l*.5f+o*.02f,p-Y*l+o*.014f},new[]{.011f,.0105f,.001f},i%4==1?Bone:Pale,6,1,null,5);
        }
        // Left: three iron plates with tusks.
        var tilt=Turn(Z,-.36f); V c0=P(.40f,.5f,0);
        for(int k=2;k>=0;k--)
        {
            int i=k; float size=1-.06f*i;
            V Plate(float u,float v)
            {
                float a=u*Tau,e=v*1.68f,r=Sin(Min(e,PI/2))+.07f*Smooth(1.4f,1.68f,e);
                return tilt*(P(Sin(a)*r*.215f,.17f*Cos(e),Cos(a)*r*.24f)*size-Y*(.052f*i)+X*(.018f*i))+c0;
            }
            m.Shell(Plate,44,14,.015f,i==1?Rust:Iron,c0,true,"v1",.044f,.017f,i==0?Brass:Iron,null,i==0?.03f:.5f);
            for(int j=0;j<12;j++){ V p=Plate((j+.5f)/12,.86f); m.Dome(p,p-c0,.0155f,Brass); }
            if(i>0) continue;
            foreach(var(u,v,l) in new[]{(.25f,.12f,.24f),(.16f,.5f,.21f),(.34f,.5f,.21f),(.02f,.55f,.15f),(.48f,.55f,.15f)})
            {
                V p=Plate(u,v),d=(p-c0+Y*.03f).Normalized();
                m.Lathe(new[]{(-.012f,.05f),(.018f,.047f),(.03f,.036f)},Brass,12,p,new Basis(new Quaternion(Y,d)));
                m.Sweep(new[]{p,p+d*l*.5f+Y*.012f,p+d*l*.85f+Y*l*.22f,p+d*l*.95f+Y*l*.5f},new[]{.037f,.031f,.019f,.001f},Bone,10,1,null,10);
            }
        }
        // Right: a wolf-pelt mantle that runs on round the neck.
        for(int row=0;row<5;row++) for(int i=0;i<(row==0?6:15);i++)
        {
            float a=(i+.5f*(row%2))/(row==0?6:15)*Tau,e=.1f+row*.33f; V d=P(Sin(a)*Sin(e),Cos(e),Cos(a)*Sin(e));
            V at=P(-.335f,.525f,-.005f)+Turn(Z,.4f)*(d*P(.15f,.1f,.17f));
            Tuft(m,at,d,P(d.X-.35f,-1.1f,d.Z*.6f).Normalized(),.13f,.036f,row%2==0?Pale:Pelt);
        }
        for(int row=0;row<2;row++) for(int i=0;i<17;i++)
        {
            float a=PI+(i/16f-.5f)*3.3f; V d=P(Sin(a),0,Cos(a));
            Tuft(m,P(d.X*(.25f-.05f*row),.585f+.05f*row,d.Z*.2f-.01f),d,(-Y+d*.3f).Normalized(),.17f,.038f,row==0?Pelt:Pale);
        }
    }

    static void Hips(Sculpt m)
    {
        m.Lathe(new[]{(-.19f,.2f,.155f),(-.1f,.245f,.185f),(0,.245f,.18f),(.09f,.22f,.16f)},Trouser,28,2.3f);
        m.Lathe(new[]{(-.03f,.25f,.19f),(-.03f,.27f,.206f),(-.015f,.278f,.213f),(.045f,.28f,.215f),(.105f,.274f,.21f),(.118f,.264f,.2f),(.118f,.245f,.182f)},Leather,48,2.3f);
        foreach(float y in new[]{-.012f,.1f})
            m.Ribbon(Loop(48,a=>{ var d=Super(a,2.3f); return P(d.X*.279f,y,d.Y*.214f); }),Loop(48,a=>P(Sin(a),0,Cos(a))),.024f,.01f,Rust,true);
        for(int i=0;i<16;i++)
        {
            var d=Super((i+.5f)*Tau/16,2.3f); if(d.Y>.8f) continue;
            V p=P(d.X*.28f,.045f,d.Y*.215f),o=Flat(p).Normalized();
            m.Sweep(new[]{p-o*.01f,p+o*.045f},new[]{.026f,.002f},Iron,4,1,null,0,2,.05f,20);
        }
        // War-beast buckle: horned iron face with ember eyes.
        V c=P(0,.035f,.222f);
        m.Lathe(new[]{(-.02f,.112f),(.012f,.116f),(.026f,.102f),(.03f,.07f)},Iron,8,c,Turn(X,PI/2),20);
        m.Prism(new V2[]{new(-.05f,.05f),new(0,.036f),new(.05f,.05f),new(.058f,.005f),new(.026f,-.03f),new(.02f,-.07f),new(-.02f,-.07f),new(-.026f,-.03f),new(-.058f,.005f)},0,.03f,Brass,.006f,.014f,null,c+Z*.022f);
        foreach(int s in new[]{-1,1})
        {
            m.Dome(c+P(s*.027f,.012f,.053f),Z,.011f,Rune,.6f,8);
            m.Sweep(new[]{c+P(s*.045f,.04f,.035f),c+P(s*.1f,.06f,.05f),c+P(s*.125f,.115f,.045f)},new[]{.019f,.016f,.001f},Bone,8,1,null,9);
            m.Sweep(new[]{c+P(s*.017f,-.055f,.04f),c+P(s*.022f,-.09f,.055f)},new[]{.009f,.001f},Bone,6);
        }
        // Layered hide skirt.
        for(int layer=0;layer<2;layer++) for(int i=0;i<9;i++)
        {
            float mid=.75f+(i+.5f*layer)*(Tau-1.5f)/9,ln=.27f-.05f*layer+Rand(-.02f,.03f); int l=layer;
            V Flap(float u,float v)
            {
                float a=mid+(u-.5f)*.62f*(1-.25f*v),r=1.02f+.03f*l+.34f*v*ln/.27f;
                return P(Sin(a)*.262f*r,-.015f-ln*v-.03f*v*(1-Abs(2*u-1)),Cos(a)*.2f*r);
            }
            m.Shell(Flap,7,7,.011f,layer==0?Strap:Leather,P(0,-.1f,0),false,"v1",.018f,.007f,Rust);
            if(layer==1){ V p=Flap(.5f,.8f); m.Dome(p,Flat(p),.016f,Brass); }
        }
        // Trophy skull on the right hip.
        V hip=P(-.25f,-.07f,.17f),face=P(-.7f,.05f,.7f).Normalized();
        m.Dome(hip,face,.058f,Bone,.9f,14);
        foreach(float q in new[]{-.022f,.022f}) m.Dome(hip+face*.046f+P(.7f,0,.7f)*q,face,.014f,Black,.5f,8);
    }

    static void Loincloth(Sculpt m)
    {
        V Panel(float u,float v)
        {
            float a=(u-.5f)*2,q=Max(v,0),w=.135f+.03f*v;
            return P(a*w+.01f*Sin(v*6)*v,-.02f-v*.5f-(.05f*Sin(a*9+1)+.035f*Sin(a*21))*Pow(q,6),.232f+.08f*Pow(q,1.3f)-.04f*a*a+.016f*Pow(q,.7f)*Cos(a*6.5f+v));
        }
        m.Shell(Panel,40,26,.011f,Cloth,P(0,-.3f,-1),false,"v1 u0 u1",.016f,.006f,Rust);
        // Clan mark: three claw strokes in bone white.
        foreach(int k in new[]{-1,0,1})
        {
            var claw=Trace(12,t=>{ float x=k*.05f+.022f*Sin(t*2.6f),y=.13f+.19f*t-.03f*Abs(k); return Panel(x/.3f+.5f,y/.5f)+Z*.008f; });
            m.Ribbon(claw,claw.Select(_=>Z).ToArray(),.03f,.006f,Pale,false,t=>Max(.05f,Sin(PI*(.12f+.86f*t))));
        }
        for(int row=0;row<3;row++) for(int i=0;i<8;i++)
        {
            float x=(i-3.5f+.5f*(row%2))*.036f;
            Tuft(m,P(x,-.015f-.028f*(2-row),.238f+.004f*row),Z,(-Y+Z*.12f).Normalized(),.085f,.022f,row%2==0?Pelt:Pale);
        }
    }

    internal static void Cape(Sculpt m)
    {
        // A wolf pelt: hide panel under overlapping rows of fur.
        V Skin(float u,float v)
        {
            float a=(u-.5f)*2,w=.27f+.05f*Sin(v*2.9f)-.1f*v*v;
            return P(a*w,.03f-v*.86f+.05f*a*a*v,-.05f-.2f*v+.09f*a*a*(1-.4f*v)+.02f*Cos(a*5+v*2));
        }
        m.Shell(Skin,16,16,.012f,Leather,P(0,-.4f,3));
        for(int row=11;row>=0;row--) for(int i=0;i<9;i++)
        {
            float v=row/11.5f,u=(i+.25f+.5f*(row%2))/9,mid=1-Abs(u-.5f)*2;
            Tuft(m,Skin(u,v),(-Z+X*(u-.5f)*.9f).Normalized(),(-Y-Z*.12f+X*(u-.5f)*.5f).Normalized(),.15f+.03f*v,.036f,mid>.62f?Hair:(row+i)%3==0?Pale:Pelt);
        }
        for(int i=0;i<16;i++)
        {
            float t=i/15f,a=i*2.4f; V at=P(.05f*Sin(t*3),-.8f-.36f*t,-.25f-.09f*t);
            Tuft(m,at,P(Sin(a),0,Cos(a)),-Y,.13f,.038f*(1.1f-.5f*t),i>11?Pale:Pelt);
        }
    }

    static void Thigh(Sculpt m,int s)
    {
        m.Shell((u,v)=>
        {
            float a=u*Tau,r=Curve(v,(0,.13f),(.12f,.17f),(.45f,.178f),(.8f,.158f),(1,.118f));
            r+=.008f*Sin(a*5+v*9)*Smooth(0,.3f,v)+.007f*Sin(v*26+a*2)*Smooth(.35f,.8f,v);
            return P(Sin(a)*r,.03f-.45f*v,Cos(a)*r);
        },40,24,.02f,Trouser,P(0,-.2f,0),true);
        m.Ribbon(Loop(32,a=>P(Sin(a)*.187f,-.15f+.02f*Sin(a+s),Cos(a)*.187f)),Out(32),.052f,.013f,Strap,true);
        for(int i=0;i<8;i++){ float a=(i+.5f)*Tau/8; m.Dome(P(Sin(a)*.198f,-.15f+.02f*Sin(a+s),Cos(a)*.198f),P(Sin(a),0,Cos(a)),.015f,Brass); }
    }
    static void Shin(Sculpt m)
    {
        m.Lathe(new[]{(.05f,.07f),(.02f,.11f),(-.06f,.122f),(-.12f,.115f)},Trouser,22);
        m.Lathe(new[]{(-.08f,.112f),(-.16f,.128f),(-.26f,.12f),(-.34f,.108f),(-.42f,.112f)},Leather,26);
        for(int row=0;row<2;row++) for(int i=0;i<15;i++)
        {
            float a=(i+.5f*row)*Tau/15; V d=P(Sin(a),0,Cos(a));
            Tuft(m,d*.112f-Y*(.07f+.03f*row),d,(-Y+d*.25f).Normalized(),.11f,.033f,row==0?Pale:Pelt);
        }
        foreach(int w in new[]{-1,1})
        {
            var wrap=Trace(46,t=>{ float a=w*t*Tau*1.5f,y=Mix(.17f,.39f,t),r=Curve(y,(.16f,.131f),(.26f,.123f),(.34f,.112f),(.42f,.115f)); return P(Sin(a)*r,-y,Cos(a)*r); });
            m.Ribbon(wrap,wrap.Select(Flat).ToArray(),.03f,.01f,Strap);
        }
        // Spiked iron knee over a shin plate.
        m.Shell((u,v)=>
        {
            float t=(u-.5f)*2.9f,e=(v-.5f)*2.4f,r=.15f; return P(Sin(t)*r,-.005f+.112f*Sin(e),.01f+Cos(t)*r*(.55f+.45f*Cos(e)));
        },24,14,.015f,Iron,P(0,0,-.05f),false,"v0 v1 u0 u1",.026f,.012f,Rust);
        m.Lathe(new[]{(-.01f,.045f),(.018f,.042f),(.026f,.03f)},Brass,12,P(0,-.005f,.158f),Turn(X,PI/2));
        m.Sweep(new[]{P(0,-.005f,.165f),P(0,.004f,.225f),P(0,.035f,.275f)},new[]{.03f,.021f,.001f},Bone,9,1,null,8);
        m.Shell((u,v)=>
        {
            float a=(u-.5f)*1.9f,r=.139f+.012f*Bell(a,.12f); return P(Sin(a)*r*(1-.12f*v),-.165f-.2f*v-.035f*v*Cos(a*1.6f),Cos(a)*r*(1-.1f*v));
        },18,10,.014f,Iron,P(0,-.25f,0),false,"v0 v1 u0 u1",.022f,.01f,Rust);
    }
    static void Boot(Sculpt m,int s)
    {
        V Sole(float t,float k){ float q=Cos(t); return P(Sin(t)*(.096f+.026f*Smooth(-.6f,.5f,q))*k+s*.012f*Smooth(0,1,q),0,.065f+q*.205f*k); }
        void Loft(Mat mat,params Func<float,V>[] rings)
        {
            var v=new List<V>(); var f=new List<int[]>(); const int n=32;
            foreach(var r in rings) v.AddRange(Loop(n,r));
            Grid(f,rings.Length,n,false,true); Cap(v,f,0,n); Cap(v,f,(rings.Length-1)*n,n); m.Emit(v,f,mat,60);
        }
        Loft(Black,t=>Sole(t,1.03f)-Y*.11f,t=>Sole(t,1.05f)-Y*.08f,t=>Sole(t,1)-Y*.074f);
        Loft(Strap,t=>Sole(t,1)-Y*.085f,t=>Sole(t,1.01f)-Y*.055f,t=>Sole(t,.96f)*P(1,1,.97f)-Y*.02f,t=>Sole(t,.86f)*P(1.03f,1,.84f)+Y*.01f,
            t=>Sole(t,.72f)*P(1.12f,1,.64f)+Y*.045f,t=>Sole(t,.62f)*P(1.25f,1,.55f)+P(0,.085f,-.015f),t=>Sole(t,.6f)*P(1.27f,1,.52f)+P(0,.12f,-.022f));
        m.Shell((u,v)=>
        {
            float a=(u-.5f)*3f,z=Mix(.13f,.285f,v),c=Max(0,Cos(a)),w=Curve(z,(.1f,.122f),(.2f,.118f),(.265f,.078f),(.3f,.03f)),h=Curve(z,(.1f,.05f),(.2f,.0f),(.265f,-.035f),(.3f,-.07f));
            return P(Sin(a)*w+s*.01f,-.085f+(h+.09f)*Pow(c,.8f),z+.01f*c);
        },22,10,.012f,Iron,P(0,-.09f,.15f),false,"v0",.022f,.01f,Rust);
        foreach(int k in new[]{-1,0,1})
        {
            float x=s*.01f,b=Abs(k);
            m.Sweep(new[]{P(k*.05f+x,-.055f,.24f-.015f*b),P(k*.056f+x,-.05f,.3f-.02f*b),P(k*.058f+x,-.095f,.345f-.025f*b)},new[]{.023f,.021f,.001f},Bone,8,1,null,8);
        }
        for(int i=0;i<12;i++){ float a=i*Tau/12; V d=P(Sin(a),0,Cos(a)); Tuft(m,P(d.X*.09f,.105f,d.Z*.095f-.01f),d,(-Y+d*.45f).Normalized(),.09f,.03f,i%2==0?Pelt:Pale); }
    }

    static void Arm(Sculpt m,int s)
    {
        m.Clay(p=>
        {
            float d=Rod(p,V.Zero,P(0,-.4f,0),.088f,.074f);
            d=Join(d,Ball(p,P(s*.012f,-.045f,0),P(.128f,.158f,.135f)),.02f);
            d=Join(d,Ball(p,P(-s*.006f,-.225f,.05f),P(.08f,.115f,.076f)),.013f);
            d=Join(d,Ball(p,P(s*.012f,-.2f,-.052f),P(.082f,.14f,.07f)),.013f);
            return Carve(d,Rod(p,P(s*.13f,-.14f,.06f),P(s*.1f,-.3f,.012f),.004f,.008f),.02f);
        },P(-.17f,-.49f,-.17f),P(.17f,.14f,.17f),.0085f,Hide,(p,n,c)=>
        {
            c=Tone(n,c);
            foreach(float y in new[]{-.255f,-.29f}) c=Smear(p,c,.85f*Smooth(.013f,.008f,Abs(p.Y-y)));
            return c;
        });
        if(s>0) m.Ribbon(Loop(28,a=>P(Sin(a)*.108f,-.33f,Cos(a)*.108f)),Out(28),.03f,.01f,Strap,true);
    }
    static void Bracer(Sculpt m,int s)
    {
        m.Clay(p=>
        {
            float d=Join(Rod(p,V.Zero,P(0,-.38f,0),.08f,.064f),Ball(p,P(0,.01f,-.02f),P(.078f,.08f,.085f)),.03f);
            d=Join(d,Ball(p,P(s*.032f,-.1f,.022f),P(.08f,.125f,.082f)),.014f);
            return Join(d,Ball(p,P(-s*.03f,-.115f,-.018f),P(.075f,.13f,.08f)),.014f);
        },P(-.14f,-.46f,-.14f),P(.14f,.11f,.14f),.0085f,Hide,(p,n,c)=>Tone(n,c));
        V Guard(float u,float v){ float a=u*Tau,r=Curve(v,(0,.135f),(.25f,.121f),(.8f,.096f),(1,.1f)); return P(Sin(a)*r,-.145f-.205f*v+.018f*(1-v)*Cos(3*a),Cos(a)*r); }
        m.Shell(Guard,40,12,.014f,Leather,P(0,-.24f,0),true,"v0 v1",.034f,.014f,Rust);
        foreach(float v in new[]{.34f,.68f}) m.Ribbon(Loop(32,a=>Guard(a/Tau,v)),Out(32),.026f,.011f,Iron,true);
        for(int k=0;k<2;k++) for(int i=0;i<8;i++)
        {
            V p=Guard((i+.5f*k)/8,k==0?.34f:.68f),o=Flat(p).Normalized();
            m.Sweep(new[]{p,p+o*.062f},new[]{.019f,.001f},Bright,4,1,null,0,2,.05f,20);
        }
    }
    static void Fist(Sculpt m,int s)
    {
        // One solid hand: four fingers curled round the haft, thumb across them.
        float Hand(V p)
        {
            float a=Atan2(p.X*-s,p.Z),len=Sqrt(p.X*p.X+p.Z*p.Z),d=1;
            for(int i=0;i<4;i++)
            {
                float y=(i-1.5f)*.05f,r=.074f+.004f*(1-Abs(i-1.5f))+.015f*Pow(Abs(Cos(a*1.5f+.4f)),5);
                d=Join(d,P((len-r)*1.1f,p.Y-y,0).Length()-.0275f,.013f);
            }
            d=Join(d,Slab(p,P(s*.035f,0,-.05f),P(.076f,.108f,.062f),.045f),.02f);
            d=Join(d,Rod(p,P(s*.075f,-.05f,-.02f),P(s*.1f,-.055f,.05f),.04f,.035f),.015f);
            return Join(d,Rod(p,P(s*.1f,-.055f,.05f),P(s*.03f,.0f,.122f),.033f,.027f),.01f);
        }
        m.Clay(Hand,P(-.17f,-.15f,-.16f),P(.17f,.15f,.18f),.0062f,Hide,(p,n,c)=>
            Tone(n,c).Lerp(Hex(0x4f6a35),.45f*Pow(Abs(Sin(p.Y*PI/.05f)),6)));
        m.Dome(P(s*.024f,.004f,.142f),P(-s*.2f,.1f,1),.017f,Nail,.5f,10);
        m.Ribbon(Loop(24,a=>P(Sin(a)*.112f,.012f*Sin(a*2),Cos(a)*.112f)),Out(24),.03f,.007f,Strap,true);
    }

    internal static void Axe(Sculpt m)
    {
        m.Sweep(new[]{P(0,-.56f,0),P(0,.78f,0)},new[]{.037f,.041f},Leather,14);
        var wrap=Trace(260,t=>P(Sin(t*Tau*14)*.038f,Mix(-.45f,.24f,t),Cos(t*Tau*14)*.038f));
        m.Ribbon(wrap,wrap.Select(Flat).ToArray(),.044f,.009f,Strap);
        foreach(var(y,r) in new[]{(-.475f,.058f),(.265f,.06f),(.35f,.056f)}) m.Lathe(new[]{(y-.024f,r*.86f),(y-.018f,r),(y+.018f,r),(y+.024f,r*.86f)},Rust,12,default,null,24);
        m.Lathe(new[]{(-.5f,.04f),(-.525f,.066f),(-.57f,.07f),(-.6f,.045f)},Iron,8,default,null,20);
        m.Sweep(new[]{P(0,-.59f,0),P(0,-.64f,.01f),P(0,-.72f,.05f)},new[]{.036f,.028f,.001f},Bone,9,1,null,8);
        V h=Y*.6f;
        m.Lathe(new[]{(.42f,.052f),(.445f,.08f),(.5f,.086f),(.7f,.086f),(.755f,.08f),(.78f,.052f)},Iron,8,default,null,20);
        foreach(float y in new[]{.465f,.735f}) m.Ribbon(Loop(16,a=>P(Sin(a)*.084f,y,Cos(a)*.084f)),Out(16),.04f,.012f,Brass,true);
        m.Sweep(new[]{P(0,.77f,0),P(0,.86f,0),P(0,1.0f,0)},new[]{.05f,.036f,.001f},Bright,4,1,null,0,2,.05f,20);
        (float y,float root,float edge)[] cut={(-.36f,.33f,.345f),(-.3f,.285f,.415f),(-.22f,.215f,.465f),(-.14f,.12f,.495f),(-.08f,.05f,.51f),(0,.04f,.516f),
            (.08f,.05f,.512f),(.15f,.13f,.5f),(.24f,.235f,.468f),(.33f,.31f,.42f),(.41f,.372f,.385f)};
        var roots=cut.Select(c=>(c.y,c.root)).ToArray(); var edges=cut.Select(c=>(c.y,c.edge)).ToArray();
        (float x,float t)[] half={(.020f,0f),(.034f,.05f),(.034f,.3f),(.031f,.56f),(.027f,.64f),(.012f,.86f),(.0015f,1f)};
        foreach(int s in new[]{-1,1})
        {
            const int n=44; int ring=half.Length*2; var v=new List<V>(); var f=new List<int[]>();
            for(int i=0;i<n;i++)
            {
                // Chips along the cutting edge.
                float y=Mix(-.36f,.41f,i/(n-1f)),a=Curve(y,roots),w=Curve(y,edges)-(i is 9 or 27 or 36?.016f:i is 10 or 21?.008f:0)-a;
                foreach(var(x,t) in half) v.Add(h+P(x,y,s*(a+w*t)));
                foreach(var(x,t) in half.Reverse()) v.Add(h+P(-x,y,s*(a+w*t)));
            }
            Grid(f,n,ring,false,true); Cap(v,f,0,ring); Cap(v,f,(n-1)*ring,ring);
            m.Emit(v,f,Iron,30,(p,_,c)=>
            {
                float y=p.Y-h.Y,a=Curve(y,roots),b=Curve(y,edges),t=(Abs(p.Z)-a)/(b-a);
                c=c.Lerp(Hex(0xb9bec4),Smooth(.6f,.68f,t));
                return c.Lerp(Hex(0x7c1a17),.75f*Smooth(.62f,.9f,t)*Smooth(.1f,.5f,Sin(y*31+1.3f)*.6f+Sin(y*77)*.3f));
            },0);
            foreach(int x in new[]{-1,1})
            {
                // Brass inlay follows the crescent; ember runes sit inside it.
                var line=Trace(30,t=>{ float y=Mix(-.27f,.33f,t); return h+P(x*.032f,y,s*Mix(Curve(y,roots),Curve(y,edges),.52f)); });
                m.Ribbon(line,line.Select(_=>X*x).ToArray(),.02f,.009f,Brass);
                foreach(var(y,z,l) in new[]{(-.055f,.2f,.075f),(.0f,.24f,.1f),(.055f,.2f,.075f)})
                {
                    V c=h+P(x*.034f,y,s*z),e=P(0,y*.35f,s*l*.5f);
                    m.Sweep(new[]{c-e,c+e},new[]{.0135f,.004f},Rune,4,.7f,X);
                }
                m.Dome(h+P(x*.034f,0,s*.118f),X*x,.03f,Brass,.7f,12);
            }
        }
        // Trophies tied under the head.
        for(int i=0;i<3;i++)
        {
            float a=.6f+i*2.1f; V d=P(Sin(a),0,Cos(a)),o=Y*.35f+d*.056f;
            m.Sweep(new[]{o,o+d*.03f-Y*.08f,o+d*.026f-Y*.16f},new[]{.008f,.008f,.007f},Leather,5,1,null,6);
            m.Sweep(new[]{o+d*.026f-Y*.15f,o+d*.036f-Y*.2f,o+d*.02f-Y*.26f},new[]{.018f,.017f,.001f},i==1?Bone:Pale,7,1,null,7);
        }
        for(int i=0;i<10;i++){ float a=i*Tau/10; V d=P(Sin(a),0,Cos(a)); Tuft(m,Y*.4f+d*.045f,d,(-Y+d*.3f).Normalized(),.12f,.024f,i%3==0?Cloth:Pelt); }
    }

    internal static void Head(Sculpt m)
    {
        float Skull(V p)
        {
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.035f,-.02f),P(.143f,.155f,.158f));
            d=Join(d,Slab(p,P(0,-.1f,.04f),P(.13f,.066f,.105f),.055f),.045f);
            d=Join(d,Ball(p,P(0,-.135f,.12f),P(.078f,.045f,.046f)),.025f);
            d=Join(d,Ball(q,P(.1f,-.018f,.09f),P(.045f,.038f,.045f)),.03f);
            d=Join(d,Ball(p,P(0,-.07f,.12f),P(.074f,.046f,.046f)),.025f);
            d=Join(d,Rod(q,P(.112f,.06f,.105f),P(.0f,.034f,.158f),.028f,.03f),.016f);
            d=Carve(d,Ball(q,P(.057f,.004f,.168f),P(.036f,.02f,.03f)),.014f);
            d=Join(d,Rod(p,P(0,.03f,.155f),P(0,-.026f,.18f),.02f,.03f),.014f);
            d=Join(d,Ball(q,P(.03f,-.036f,.168f),P(.027f,.02f,.024f)),.008f);
            d=Carve(d,Ball(q,P(.019f,-.046f,.189f),P(.0095f,.0085f,.012f)),.006f);
            d=Join(d,Rod(q,P(0,-.076f,.166f),P(.066f,-.094f,.138f),.014f,.011f),.01f);
            d=Join(d,Rod(q,P(0,-.106f,.166f),P(.06f,-.112f,.144f),.0175f,.012f),.01f);
            d=Carve(d,Rod(q,P(0,-.09f,.186f),P(.08f,-.104f,.146f),.0042f,.0036f),.006f);
            // Deep folds from the nose to the jaw, and a furrow between the brows.
            d=Carve(d,Rod(q,P(.052f,-.03f,.172f),P(.092f,-.09f,.142f),.003f,.003f),.012f);
            d=Carve(d,Rod(q,P(.011f,.045f,.194f),P(.017f,.08f,.17f),.003f,.003f),.01f);
            float lid=p.DistanceTo(P(p.X<0?-.056f:.056f,.006f,.126f))-.034f,ex=x-.056f,ey=p.Y-.006f;
            d=Join(d,Max(lid,-(ey-.0045f-.42f*ex)),.005f);
            return Join(d,Max(lid,ey+.0125f-.12f*ex),.006f);
        }
        m.Clay(Skull,P(-.19f,-.21f,-.2f),P(.19f,.21f,.235f),.0042f,Hide,(p,n,c)=>
        {
            float x=Abs(p.X); c=Tone(n,c);
            c=c.Lerp(Hex(0x9a7a4a),.5f*Bell(P(x,p.Y+.036f,p.Z-.18f).Length(),.035f));
            if(p.Z>.1f) c=c.Lerp(Hex(0x6a4038),.75f*Bell(p.Y+.09f+.18f*x,.018f)*Smooth(.1f,.07f,x));
            // War paint: a red band over the eyes and two bars down each cheek.
            if(p.Z>.02f)
            {
                c=Smear(p,c,.92f*Smooth(.036f,.028f,Abs(p.Y-.018f-.12f*x))*Smooth(.03f,.045f,x));
                foreach(float a in new[]{.08f,.106f}) c=Smear(p,c,.85f*Smooth(.0095f,.006f,Abs(x-a+.1f*(p.Y+.05f)))*Smooth(-.115f,-.1f,p.Y)*Smooth(-.02f,-.03f,p.Y));
                c=c.Lerp(Hex(0xc6cf92),.8f*Bell(p.X-.018f-.5f*(p.Y+.1f),.0045f)*Smooth(.1f,.12f,p.Z)*Smooth(-.06f,-.07f,p.Y));
            }
            return c;
        });
        foreach(int s in new[]{-1,1})
        {
            V e=P(s*.056f,.006f,.126f),look=P(-s*.05f,-.03f,1).Normalized();
            Eyeball(m,e,look,(look+P(.16f,.22f,0)).Normalized(),.030f,0xd8b04a,0xffe06a,0xff8a1e,0x7a2208,.45f);
            for(int i=0;i<7;i++)
            {
                float t=i/6f; V b=P(s*Mix(.02f,.112f,t),.046f+.03f*t,Mix(.188f,.132f,t));
                m.Sweep(new[]{b-Y*.008f,b+P(s*.012f,.01f,.01f),b+P(s*.032f,.026f,-.002f)},new[]{.012f,.012f,.001f},Hair,6,1,null,6,2,.12f);
            }
            // Tusks, with a brass cap on the left one.
            m.Sweep(new[]{P(s*.046f,-.112f,.15f),P(s*.056f,-.1f,.188f),P(s*.066f,-.055f,.2f),P(s*.064f,-.008f,.186f)},new[]{.019f,.0195f,.014f,.0012f},Bone,10,1,null,12);
            m.Sweep(new[]{P(s*.022f,-.103f,.17f),P(s*.023f,-.082f,.184f)},new[]{.007f,.001f},Bone,6);
            if(s>0) m.Lathe(new[]{(-.014f,.021f),(-.009f,.024f),(.009f,.023f),(.014f,.019f)},Brass,12,P(.0585f,-.09f,.194f),Turn(X,.35f));
            // Long ears with brass rings.
            V Ear(float u,float v)
            {
                float w=.052f*Pow(Max(0,1-v),.75f)*(1+.8f*v),a=(u-.5f)*2;
                return P(s*(.125f+.19f*v),.012f+.1f*v+.03f*v*v+a*w,-.075f*v-.024f*(1-a*a)*(1-v));
            }
            m.Shell(Ear,9,12,.012f,Hide,P(s*.2f,.05f,.3f));
            foreach(float t in new[]{.3f,.46f})
            {
                V p=Ear(0,t); m.Sweep(Trace(13,q=>p+P(0,-.012f+.019f*Cos(q*Tau),.019f*Sin(q*Tau))),new[]{.0055f,.0055f},Brass,6);
            }
        }
        // Topknot: hair scraped back over shaved sides, bound in brass, falling as a mane.
        V knot=P(0,.215f,-.075f);
        for(int i=0;i<17;i++)
        {
            float t=i/16f*2-1; V from=P(t*.085f,.135f+.05f*(1-t*t),.115f-.09f*Abs(t));
            m.Sweep(new[]{from,P(t*.075f,.198f-.02f*Abs(t),.02f),knot+P(t*.02f,-.012f,.02f)},new[]{.012f,.021f,.014f},Hair,7,.7f,Y,9,2,.14f);
        }
        for(int i=0;i<11;i++)
        {
            float a=i/10f*PI-PI/2; V from=P(Sin(a)*.12f,.11f,-.07f-Cos(a)*.1f);
            m.Sweep(new[]{from,from.Lerp(knot,.5f)+P(Sin(a)*.03f,.02f,-Cos(a)*.03f),knot},new[]{.012f,.024f,.014f},Hair,7,.7f,Y,8,2,.14f);
        }
        var lean=Turn(X,-.45f); int band=0;
        foreach(var(y,r) in new[]{(.0f,.042f),(.034f,.038f),(.066f,.042f)})
            m.Lathe(new[]{(y-.014f,r*.88f),(y-.009f,r),(y+.009f,r),(y+.014f,r*.88f)},band++==1?Leather:Brass,16,knot,lean);
        for(int i=0;i<24;i++)
        {
            float a=i*2.4f,r=Sqrt(i/24f),l=Rand(.36f,.52f); V d=P(Sin(a)*r,0,Cos(a)*r),top=knot+lean*P(d.X*.03f,.07f,d.Z*.03f);
            m.Sweep(new[]{top,top+P(d.X*.09f,.085f+.03f*d.Z,-.06f+.03f*d.Z),top+P(d.X*.15f,-.02f+.05f*d.Z,-.17f+.05f*d.Z),top+P(d.X*.17f,-l*.6f,-.21f+.03f*d.Z),top+P(d.X*.12f,-l,-.18f)},
                new[]{.014f,.025f,.026f,.019f,.0015f},Hair,7,.75f,null,13,2,.18f);
        }
        // Chin braid with a bone ring.
        for(int i=0;i<5;i++)
        {
            float y=-.165f-i*.03f,z=.148f+.004f*i;
            foreach(int q in new[]{-1,1}) m.Sweep(new[]{P(q*.021f,y+.02f,z),P(q*.004f,y-.002f,z+.019f),P(-q*.016f,y-.024f,z)},new[]{.008f,.019f,.006f},Hair,7,1,null,6,2,.16f);
        }
        m.Lathe(new[]{(-.017f,.022f),(-.011f,.027f),(.011f,.027f),(.017f,.022f)},Bone,14,P(0,-.318f,.166f));
        for(int i=0;i<5;i++) m.Sweep(new[]{P((i-2)*.006f,-.325f,.166f),P((i-2)*.013f,-.365f,.172f),P((i-2)*.008f,-.41f,.166f)},new[]{.01f,.013f,.001f},Hair,6,1,null,7,2,.16f);
    }
}

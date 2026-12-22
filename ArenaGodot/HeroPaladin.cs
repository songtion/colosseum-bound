using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// The human paladin, sculpted in code: broad pauldrons, gold-edged plate, a
// forked beard under a crested open helm, and a rune hammer.
public static class HeroPaladin
{
    static readonly Mat Steel=new(0x7f8896,1,.6f,0,3,0x636a7c), Dark=new(0x4d4d5e,1,.4f,0,3),
        Gold=new(0xdb9c36,1,.8f,0,0,0,0xf0bd58), Bronze=new(0xb9772a,1,.6f), Mail=new(0x403f4e,.6f,.3f,0,2),
        Leather=new(0x633b25,0,.25f,0,2), Strap=new(0x84512e,0,.3f,0,2),
        Cloth=new(0xa01a2c,0,.08f,0,1,0x661029,0xb92734,2,0xa01a2c), Ivory=new(0xdccca7,0,.08f,0,1,0xa99378),
        Fur=new(0xd0c4b3,0,.05f,0,0,0x857570,0xece4d5), Skin=new(0xdc9a70,0,.3f),
        Hair=new(0x91501f+5,0,.25f,0,0,0x70361a,0xb87232), Rune=new(0xffc850,0,.3f,1), Black=new(0x1b161e),
        Gem=new(0xffb63e,0,.9f,.8f), Plume=new(0xb01e2e,0,.12f,0,0,0x540d22,0xdc4238);
    internal static V Flat(V p)=>P(p.X,0,p.Z);
    internal static V[] Trace(int n,Func<float,V> f)=>Enumerable.Range(0,n).Select(i=>f(i/(n-1f))).ToArray();
    internal static V[] Loop(int n,Func<float,V> f)=>Enumerable.Range(0,n).Select(i=>f(i*Tau/n)).ToArray();
    internal static V[] Away(V[] p,V c)=>p.Select(q=>(q-c).Normalized()).ToArray();

    public static Dictionary<string,Sculpt> Build(bool whole=true)
    {
        Seed(8);
        var parts=new Dictionary<string,Sculpt>();
        Sculpt New(string name)=>parts[name]=new Sculpt();
        Chest(New("Chest")); Hips(New("Belt")); Tabard(New("Tabard")); if(whole){ Cape(New("Cape")); Head(New("Head")); }
        foreach(int s in new[]{-1,1})
        {
            string L=s<0?"R":"L";
            Thigh(New(L+"Thigh"),s); Shin(New(L+"Shin"),s); Boot(New(L+"Boot"),s);
            Arm(New(L+"Arm")); Bracer(New(L+"Bracer")); Fist(New(L+"Fist"),s);
        }
        if(whole) Hammer(parts["RFist"]);
        return parts;
    }

    static void Chest(Sculpt m)
    {
        m.Lathe(new[]{(-.06f,.205f,.15f),(.1f,.215f,.155f),(.3f,.25f,.17f),(.5f,.24f,.15f),(.6f,.13f,.11f)},Mail,28,2.3f);
        V mid=P(0,.36f,0);
        V Cuirass(float u,float v)
        {
            float a=u*Tau,c=Cos(a),y=Mix(.135f,.585f,v); var d=Super(a,2.35f);
            float rx=Curve(v,(0,.238f),(.2f,.262f),(.55f,.318f),(.8f,.292f),(1,.2f));
            float rz=c>0?Curve(v,(0,.178f),(.25f,.212f),(.55f,.246f),(.8f,.205f),(1,.15f)):Curve(v,(0,.168f),(.5f,.2f),(1,.15f));
            float x=d.X*rx,front=Smooth(0,.6f,c);
            float z=d.Y*rz+front*(.034f*Bell(Abs(x)-.115f,.085f)*Bell(v-.62f,.2f)+.016f*Bell(x,.022f)*Smooth(0,.3f,v)
                -.012f*Bell(v-.36f,.035f)*Smooth(.02f,.06f,Abs(x))+.012f*Bell(v-.15f,.1f));
            return P(x,y+.012f*c*(1-v),z);
        }
        m.Shell(Cuirass,76,30,.012f,Steel,mid,true,"v0 v1",.036f,.014f,Gold);
        foreach(int s in new[]{-1,1})
        {
            var line=Trace(20,t=>Cuirass(s*Mix(.012f,.205f,t),.36f+.1f*t*t));
            m.Ribbon(line,Away(line,mid),.026f,.012f,Gold,false,q=>1-.45f*q);
        }
        // Sun medallion.
        V c0=P(0,.425f,.276f);
        m.Lathe(new[]{(-.02f,.074f),(.012f,.078f),(.022f,.068f),(.022f,.058f),(.014f,.054f)},Gold,32,c0,Turn(X,PI/2-.08f));
        m.Dome(c0+Z*.014f,Z,.036f,Gem,.7f,16);
        for(int i=0;i<12;i++)
        {
            float a=i*Tau/12; V d=P(Sin(a),Cos(a),0); bool big=i%2==0;
            m.Sweep(new[]{c0+d*.062f+Z*.008f,c0+d*(big?.128f:.1f)-Z*(big?.02f:.012f)},new[]{.0155f,.001f},Gold,4,.7f,null,0,2,.05f,20);
        }
        for(int i=0;i<3;i++)
        {
            float y=.125f-i*.052f; int k=i;
            m.Shell((u,v)=>{ var d=Super(u*Tau,2.3f); return P(d.X*(.236f+.008f*k+.017f*(1-v)),y-.068f*(1-v)+.02f,d.Y*(.18f+.008f*k+.015f*(1-v))); },
                56,5,.01f,Steel,P(0,y,0),true,"v0",.016f,.008f,Bronze);
        }
        m.Shell((u,v)=>
        {
            float a=u*Tau,s=Sin(a),c=Cos(a),fl=1+.16f*v*v;
            return P(s*(.152f-.012f*v)*fl,.555f+(.098f-.036f*Smooth(.2f,1,c))*v,.008f+c*(.142f-.012f*v)*fl);
        },48,8,.012f,Steel,P(0,.6f,0),true,"v1",.024f,.013f,Gold);
        m.Sweep(new[]{P(0,.52f,0),P(0,.74f,.025f)},new[]{.105f,.09f},Skin,18);

        foreach(int s in new[]{-1,1})
        {
            var tilt=Turn(Z,-s*.34f)*Turn(X,.06f); V o=P(s*.372f,.497f,0);
            // Dome: u runs around, v from the crown to the rim.
            V Cop(float u,float v)
            {
                float a=u*Tau,e=v*1.72f,r=Sin(Min(e,PI/2))+.1f*Smooth(1.35f,1.72f,e),sx=Sin(a);
                return tilt*P(sx*r*.212f,.178f*Cos(e)+.02f+.055f*Smooth(.35f,1,-s*sx*r)+.012f*Bell(e-1,.07f),Cos(a)*r*.238f)+o;
            }
            m.Shell(Cop,56,20,.014f,Steel,o,true,"v1",.05f,.02f,Gold,null,.03f);
            var t=Enumerable.Range(0,26).Select(i=>Mix(-.86f,.9f,i/25f)).ToArray();
            var crest=t.Select(q=>Cop(q*s>0?.25f:.75f,Abs(q))).ToArray();
            m.Ribbon(crest,Away(crest,o),.062f,.026f,Gold,false,q=>.55f+.45f*Sin(PI*q));
            foreach(float w in new[]{-.42f,-.1f,.22f,.54f})
            {
                int i=Enumerable.Range(0,26).MinBy(j=>Abs(t[j]-w)); V n=(crest[i]-o).Normalized();
                m.Dome(crest[i]+n*.022f,n,.021f,w==.22f?Gem:Bronze,.8f);
            }
            // Engraved inner ring, riveted at the quarters.
            var ring=Loop(56,a=>Cop(a/Tau,.62f)); m.Ribbon(ring,Away(ring,o),.02f,.01f,Bronze,true);
            for(int i=0;i<10;i++){ V p=Cop((i+.5f)/10,.75f); m.Dome(p,p-o,.015f,Gold); }
            for(int i=0;i<2;i++)
            {
                int k=i;
                m.Shell((u,v)=>
                {
                    float a=(u-.5f)*4.1f+s*PI/2,r=1-.1f*k+.06f*v;
                    return tilt*P(Sin(a)*.2f*r,-.028f-.058f*k-.078f*v,Cos(a)*.222f*r)+o;
                },30,6,.012f,Steel,o-Y*.08f,false,"v1",.026f,.012f,i==1?Gold:Bronze);
            }
            var strap=Trace(10,q=>Cuirass(s*Mix(.085f,.06f,q),Mix(.99f,.7f,q)));
            var su=Away(strap,mid);
            for(int i=0;i<10;i++) strap[i]+=su[i]*.006f;
            m.Ribbon(strap,su,.046f,.012f,Strap);
            m.Block(P(.062f,.05f,.016f),Gold,strap[7]+su[7]*.014f,null,.005f);
        }
        // Fur mantle round the neck.
        int row=0;
        foreach(var(r,y,ln) in new[]{(.235f,.575f,.15f),(.2f,.615f,.135f),(.17f,.645f,.11f)})
        {
            int n=30-5*row;
            for(int i=0;i<n;i++)
            {
                float a=(i+.5f*(row%2))/n*4.5f-2.25f+PI,j=Rand(.8f,1.2f); V d=P(Sin(a),0,Cos(a));
                V b=P(d.X*r*1.12f,y+Rand(-.01f,.01f),d.Z*r*.92f-.015f),side=Y.Cross(d)*Rand(-.03f,.03f);
                m.Sweep(new[]{b,b+d*.05f*j+Y*.012f+side*.4f,b+d*.085f*j-Y*ln*.5f*j+side,b+d*.07f*j-Y*ln*j+side*1.6f},
                    new[]{.034f,.036f,.024f,.002f},Fur,6,.6f,d,6,2,.12f);
            }
            row++;
        }
    }

    static void Hips(Sculpt m)
    {
        m.Lathe(new[]{(-.17f,.2f,.15f),(-.1f,.235f,.175f),(0,.24f,.175f),(.09f,.22f,.16f)},Mail,28,2.3f);
        m.Lathe(new[]{(-.012f,.25f,.19f),(-.012f,.262f,.202f),(-.004f,.266f,.206f),(.04f,.267f,.207f),(.084f,.262f,.202f),(.092f,.256f,.196f),(.092f,.246f,.186f)},Leather,48,2.3f);
        foreach(float y in new[]{0,.08f})
            m.Ribbon(Loop(48,a=>{ var d=Super(a,2.3f); return P(d.X*.268f,y,d.Y*.208f); }),Loop(48,a=>P(Sin(a),0,Cos(a))),.02f,.008f,Bronze,true);
        for(int i=0;i<14;i++)
        {
            var d=Super((i+.5f)*Tau/14,2.3f);
            if(d.Y<.85f) m.Dome(P(d.X*.266f,.04f,d.Y*.206f),P(d.X,0,d.Y),.02f,Gold);
        }
        var f=Turn(X,PI/2); V c=P(0,.035f,.212f);
        m.Lathe(new[]{(-.015f,.096f),(.018f,.1f),(.032f,.088f),(.032f,.074f),(.02f,.068f)},Gold,36,c,f);
        m.Lathe(new[]{(0,.07f),(.022f,.068f),(.03f,.05f)},Dark,24,c,f);
        m.Block(P(.082f,.036f,.022f),Gold,c+P(0,.018f,.036f),null,.005f);
        m.Block(P(.02f,.07f,.018f),Gold,c+P(0,-.014f,.034f),null,.004f);
        foreach(int s in new[]{-1,1}) foreach(var(mid,w,ln) in new[]{(.98f,.72f,.27f),(1.72f,.7f,.245f),(2.45f,.66f,.22f)})
            for(int i=1;i>=0;i--)
            {
                int k=i;
                V Tasset(float u,float v)
                {
                    float a=s*(mid+(u-.5f)*w*(1-.12f*v)),arch=1-(2*u-1)*(2*u-1);
                    float y=-k*ln*.46f-ln*.6f*v-.035f*v*arch,r=1-.3f*y+.05f*arch;
                    return P(Sin(a)*.268f*r,y,Cos(a)*.206f*r);
                }
                m.Shell(Tasset,14,10,.012f,Steel,P(0,-.1f,0),false,i==1?"v1 u0 u1":"v1",.026f,.011f,i==1?Gold:Bronze);
                if(i==1){ V p=Tasset(.5f,.6f); m.Dome(p+Flat(p).Normalized()*.003f,Flat(p),.016f,Gold); }
            }
        var turn=Turn(Y,-.7f);
        m.Block(P(.1f,.11f,.066f),Strap,P(-.2f,-.07f,.2f),turn,.016f);
        m.Block(P(.108f,.055f,.076f),Leather,P(-.2f,-.035f,.203f),turn,.013f);
        m.Dome(P(-.228f,-.05f,.236f),P(-.64f,0,.76f),.015f,Gold);
    }

    static void Tabard(Sculpt m)
    {
        V Panel(float u,float v)
        {
            float a=(u-.5f)*2,w=.128f+.055f*v,q=Max(v,0);
            float fold=.017f*Pow(q,.7f)*Cos(a*7.3f+.6f*v)+.012f*v*Cos(a*3.1f+1.2f);
            return P(a*w+.012f*Sin(v*5)*v,-.02f-v*(.6f-.035f*Abs(a))-.055f*Pow(q,8)*(1-Abs(a))+.012f*v*Cos(a*7),
                .222f+.085f*Pow(q,1.4f)-.045f*a*a+fold);
        }
        m.Shell(Panel,46,34,.01f,Cloth,P(0,-.3f,-1),false,"u0 u1 v1",.034f,.009f,Ivory);
        V On(V2 p,float h){ float v=Math.Clamp((-.02f-p.Y)/.6f,0,1); return Panel(p.X/(.128f+.055f*v)*.5f+.5f,v)+Z*h; }
        void Patch(V2[] raw,Mat mat,float h)
        {
            // Subdivide long edges so the appliqué follows the folds.
            var o=new List<V2>();
            for(int i=0;i<raw.Length;i++){ V2 a=raw[i],b=raw[(i+1)%raw.Length]; int n=Math.Max(1,(int)(a.DistanceTo(b)/.02f)); for(int j=0;j<n;j++) o.Add(a.Lerp(b,j/(float)n)); }
            V2 c=V2.Zero; foreach(var q in o) c+=q; c/=o.Count; int k=o.Count;
            var v=new List<V>(); var f=new List<int[]>();
            foreach(var(s,l) in new[]{(1f,-.3f),(1f,.55f),(.93f,1f),(.5f,1.05f)}) foreach(var q in o) v.Add(On(c+(q-c)*s,h*l));
            for(int r=0;r<3;r++) for(int i=0;i<k;i++) f.Add(new[]{r*k+i,r*k+(i+1)%k,(r+1)*k+(i+1)%k,(r+1)*k+i});
            v.Add(On(c,h*1.05f)); v.Add(On(c,-h*.3f));
            for(int i=0;i<k;i++){ f.Add(new[]{3*k+i,3*k+(i+1)%k,4*k}); f.Add(new[]{i,(i+1)%k,4*k+1}); }
            m.Emit(v,f,mat,40);
        }
        for(int i=0;i<8;i++)
        {
            float a=i*Tau/8+Tau/16; V2 d=new(Sin(a),Cos(a)),q=new(d.Y,-d.X),c=new(0,-.3f);
            Patch(new[]{c+d*.066f+q*.016f,c+d*.112f,c+d*.066f-q*.016f,c+d*.058f},Gold,.01f);
        }
        Patch(new V2[]{new(-.056f,-.262f),new(.056f,-.262f),new(.056f,-.302f),new(-.056f,-.302f)},Ivory,.017f);
        Patch(new V2[]{new(-.014f,-.298f),new(.014f,-.298f),new(.013f,-.39f),new(-.013f,-.39f)},Ivory,.015f);
        foreach(int s in new[]{-1,1}) for(int i=0;i<2;i++)
        {
            int k=i;
            m.Shell((u,v)=>
            {
                float a=s*(.5f+.4f*k+(u-.5f)*.55f),r=(1+.28f*v)*(1+.05f*v*Cos(u*11+k));
                return P(Sin(a)*.25f*r,-.03f-v*(.42f-.06f*k)-.03f*v*Sin(u*9+k*2),Cos(a)*.2f*r);
            },18,18,.008f,Cloth,P(0,-.2f,0),false,"v1",.02f,.007f,Bronze);
        }
    }

    internal static void Cape(Sculpt m)
    {
        V Cloak(float u,float v)
        {
            float a=(u-.5f)*2,q=Max(v,0),w=.3f+.28f*Smooth(0,1,v),ph=a*8.2f;
            float depth=.014f+.062f*Smooth(.05f,.9f,v),fold=depth*(Cos(ph+.7f*Sin(v*2.2f))+.35f*Cos(ph*2.1f+1+v));
            float hem=.05f*Sin(a*5+1)+.03f*Sin(a*13);
            return P(a*w+.035f*Sin(v*3.6f)*v+.02f*v*Sin(ph),.045f-v*1.2f*(1-.1f*a*a)-.045f*a*a+hem*Pow(q,5),
                -.055f-.3f*Pow(q,1.25f)+.13f*a*a*(1-.45f*v)+fold-.03f*Sin(v*5.5f));
        }
        V back=P(0,-.5f,3);
        m.Shell(Cloak,96,40,.009f,Cloth,back,false,"v1 u0 u1",.042f,.008f,Bronze);
        foreach(var(v,w,mat) in new[]{(.885f,.055f,Ivory),(.852f,.012f,Gold),(.918f,.012f,Gold)})
        {
            const float e=.002f;
            var p=Trace(90,q=>Cloak(Mix(.035f,.965f,q),v));
            var n=Trace(90,q=>{ float u=Mix(.035f,.965f,q); V c=(Cloak(u+e,v)-Cloak(u-e,v)).Cross(Cloak(u,v+e)-Cloak(u,v-e)).Normalized(); return c.Z>0?-c:c; });
            m.Ribbon(p,n,w,.006f,mat);
        }
    }

    static V[] Circle(int n,float r,float y)=>Loop(n,a=>P(Sin(a)*r,y,Cos(a)*r));
    internal static V[] Out(int n)=>Loop(n,a=>P(Sin(a),0,Cos(a)));

    static void Thigh(Sculpt m,int s)
    {
        m.Lathe(new[]{(.03f,.12f),(-.04f,.158f),(-.18f,.16f),(-.3f,.132f),(-.41f,.112f)},Mail,24);
        m.Shell((u,v)=>
        {
            float a=(u-.5f)*4.3f+s*.35f,r=Curve(v,(0,.182f),(.4f,.186f),(1,.152f))+.012f*Bell(Sin(a/2),.05f);
            return P(Sin(a)*r,-.07f-.27f*v+.03f*Cos(a)*(1-v),Cos(a)*r);
        },36,12,.012f,Steel,P(0,-.2f,0),false,"v0 v1 u0 u1",.026f,.01f,Bronze);
        m.Ribbon(Circle(28,.158f,-.13f),Out(28),.034f,.01f,Strap,true);
        m.Ribbon(Circle(28,.14f,-.27f),Out(28),.034f,.01f,Strap,true);
    }
    static void Shin(Sculpt m,int s)
    {
        m.Lathe(new[]{(.03f,.09f),(-.05f,.112f),(-.2f,.115f),(-.4f,.09f)},Mail,20);
        V Greave(float u,float v)
        {
            float a=u*Tau,c=Cos(a),r=Curve(v,(0,.124f),(.3f,.143f),(.62f,.124f),(.82f,.126f),(1,.158f));
            float back=.024f*Bell(v-.3f,.25f)*Smooth(0,1,-c),ridge=.016f*Bell(Sin(a/2),.06f);
            return P(Sin(a)*(r+back),-.075f-.315f*v,c*(r+back+ridge));
        }
        m.Shell(Greave,44,18,.012f,Steel,P(0,-.23f,0),true,"v0 v1",.034f,.013f,Gold);
        foreach(float v in new[]{.52f,.6f}) m.Ribbon(Loop(32,a=>Greave(a/Tau,v)),Out(32),.017f,.008f,Bronze,true);
        V Knee(float u,float v)
        {
            float t=(u-.5f)*3.5f,e=(v-.5f)*2.5f,r=.142f+.03f*Bell(t,.28f)*Cos(e);
            return P(Sin(t)*r,-.012f+.118f*Sin(e),.012f+Cos(t)*r*(.55f+.45f*Cos(e)));
        }
        m.Shell(Knee,30,16,.013f,Steel,P(0,0,-.05f),false,"v0 v1 u0 u1",.024f,.011f,Gold);
        m.Dome(Knee(.5f,.5f)-Z*.004f,Z,.036f,Gold,.75f,14);
        var fan=Enumerable.Range(0,14).Select(i=>{ float a=i*Tau/14; bool b=i%2==0; return new V2(Sin(a)*(b?.085f:.07f),Cos(a)*(b?.095f:.078f)); }).ToArray();
        m.Prism(fan,-.009f,.009f,Gold,.004f,.014f,Turn(Y,s*PI/2),P(s*.146f,-.01f,.01f));
    }
    static void Boot(Sculpt m,int s)
    {
        // Rounded sole outline; k grows it.
        V Sole(float t,float k){ float q=Cos(t); return P(Sin(t)*(.092f+.02f*Smooth(-.6f,.5f,q))*k+s*.012f*Smooth(0,1,q),0,.065f+q*.2f*k); }
        void Loft(Mat mat,params Func<float,V>[] rings)
        {
            var v=new List<V>(); var f=new List<int[]>(); int n=32;
            foreach(var r in rings) v.AddRange(Loop(n,r));
            for(int i=0;i<rings.Length-1;i++) for(int j=0;j<n;j++) f.Add(new[]{i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j});
            f.Add(Enumerable.Range(0,n).ToArray()); f.Add(Enumerable.Range((rings.Length-1)*n,n).ToArray());
            m.Emit(v,f,mat);
        }
        Loft(Black,t=>Sole(t,1.03f)-Y*.11f,t=>Sole(t,1.05f)-Y*.082f,t=>Sole(t,1)-Y*.076f);
        Loft(Leather,t=>Sole(t,1)-Y*.085f,t=>Sole(t,1)-Y*.05f,t=>Sole(t,.94f)*P(1,1,.95f)-Y*.028f,t=>Sole(t,.86f)*P(1.02f,1,.82f)-Y*.0f,
            t=>Sole(t,.72f)*P(1.1f,1,.62f)+Y*.035f,t=>Sole(t,.63f)*P(1.2f,1,.53f)+P(0,.07f,-.012f),t=>Sole(t,.6f)*P(1.25f,1,.5f)+P(0,.1f,-.02f));
        for(int i=0;i<5;i++)
        {
            int k=i;
            m.Shell((u,v)=>
            {
                float a=(u-.5f)*3.05f,z=.223f-.062f*k+.075f*v,c=Max(0,Cos(a));
                float w=Curve(z,(0,.096f),(.1f,.115f),(.2f,.112f),(.27f,.075f),(.31f,.03f)),h=Curve(z,(-.02f,.098f),(.06f,.058f),(.15f,.018f),(.24f,-.022f),(.31f,-.066f));
                return P(Sin(a)*(w+.012f-.005f*v)+s*.01f,-.085f+(h+.093f)*Pow(c,.8f),z+.012f*c);
            },22,5,.01f,i==0?Gold:Steel,P(0,-.09f,.1f),false,"v1",.017f,.008f,i==0?Gold:Bronze);
        }
        m.Ribbon(Loop(32,t=>Sole(t,1.02f)-Y*.072f),Loop(32,t=>Flat(Sole(t,1))-Z*.065f),.022f,.012f,Bronze,true);
    }
    static void Arm(Sculpt m)
    {
        m.Lathe(new[]{(.05f,.06f),(.03f,.1f),(-.03f,.124f),(-.18f,.112f),(-.3f,.092f),(-.42f,.084f)},Mail,22);
        m.Shell((u,v)=>{ float r=Curve(v,(0,.136f),(.4f,.132f),(1,.112f)); return P(Sin(u*Tau)*r,-.16f-.15f*v,Cos(u*Tau)*r); },
            32,8,.011f,Steel,P(0,-.23f,0),true,"v0 v1",.024f,.01f,Bronze);
    }
    static void Bracer(Sculpt m)
    {
        m.Lathe(new[]{(.04f,.06f),(.01f,.088f),(-.1f,.1f),(-.3f,.078f),(-.4f,.07f)},Mail,20);
        m.Shell((u,v)=>{ float t=u*Tau,e=v*1.45f; return P(Sin(t)*Sin(e)*.118f,.01f+Cos(t)*Sin(e)*.118f,-.02f-.128f*Cos(e)); },
            28,10,.012f,Steel,V.Zero,true,"v1",.028f,.011f,Gold,null,.03f);
        m.Sweep(new[]{P(0,.01f,-.13f),P(0,.012f,-.205f)},new[]{.036f,.002f},Gold,8);
        V Gaunt(float u,float v)
        {
            float t=u*Tau,r=Curve(v,(0,.172f),(.18f,.147f),(.55f,.122f),(.85f,.104f),(1,.112f));
            return P(Sin(t)*r,-.085f-.27f*v+.035f*(1-v)*(1-v)*Cos(2*t),Cos(t)*r);
        }
        m.Shell(Gaunt,44,16,.013f,Steel,P(0,-.22f,0),true,"v0 v1",.042f,.016f,Gold);
        m.Ribbon(Loop(32,a=>Gaunt(a/Tau,.5f)),Out(32),.03f,.01f,Bronze,true);
        for(int i=0;i<8;i++){ V p=Gaunt((i+.5f)/8,.22f); m.Dome(p,Flat(p),.018f,Gold); }
        for(int i=0;i<4;i++)
        {
            int k=i; var p=Trace(8,t=>Gaunt(k/4f,Mix(.56f,.93f,t)));
            m.Ribbon(p,p.Select(Flat).ToArray(),.024f,.009f,Gold,false,q=>1-.6f*q);
        }
    }
    static void Fist(Sculpt m,int s)
    {
        // Mailed fingers wrapped round the haft, thumb locked over them.
        for(int i=0;i<4;i++)
        {
            float y=(i-1.5f)*.05f,rad=.076f-.003f*Abs(i-1.5f); V Lift=Y*y;
            float At(int k)=>-s*(Mix(-.2f,4.9f,k/14f)+.4f);
            m.Sweep(Enumerable.Range(0,15).Select(k=>P(Sin(At(k))*rad,y,Cos(At(k))*rad*1.02f)).ToArray(),new[]{.034f,.027f},Leather,8,1,Y,0,2.6f);
            foreach(int k in new[]{1,4,7,10})
            {
                V c=P(Sin(At(k)),0,Cos(At(k)));
                m.Block(P(.052f,.046f,.02f),Steel,c*(rad+.029f)+Lift,new Basis(Y.Cross(c),Y,c),.006f);
                if(k==1) m.Dome(c*(rad+.038f)+Lift,c,.015f,Gold);
            }
        }
        m.Sweep(new[]{P(s*.055f,-.06f,-.04f),P(s*.1f,-.075f,.025f),P(s*.06f,-.03f,.108f),P(s*-.02f,.03f,.117f)},new[]{.038f,.038f,.034f,.024f},Leather,10,1,null,10);
        m.Block(P(.05f,.05f,.02f),Steel,P(s*.042f,-.012f,.142f),Turn(Z,s*.7f),.007f);
        m.Lathe(new[]{(-.105f,.05f),(-.07f,.084f),(.07f,.084f),(.105f,.05f)},Leather,16);
    }

    internal static void Hammer(Sculpt m)
    {
        m.Sweep(new[]{P(0,-.62f,0),P(0,.5f,0)},new[]{.036f,.038f},Leather,14);
        var wrap=Trace(260,t=>P(Sin(t*Tau*13)*.037f,Mix(-.46f,.2f,t),Cos(t*Tau*13)*.037f));
        m.Ribbon(wrap,wrap.Select(Flat).ToArray(),.046f,.008f,Strap);
        foreach(var(y,r) in new[]{(-.485f,.056f),(.225f,.058f),(.33f,.054f)})
            m.Lathe(new[]{(y-.026f,r*.86f),(y-.02f,r),(y+.02f,r),(y+.026f,r*.86f)},Gold,20);
        m.Lathe(new[]{(-.52f,.04f),(-.545f,.068f),(-.59f,.076f),(-.635f,.06f),(-.65f,.03f)},Gold,8,default,null,20);
        m.Sweep(new[]{P(0,-.64f,0),P(0,-.74f,0)},new[]{.03f,.001f},Steel,8);
        V h=Y*.615f;
        void Part(float z0,float z1,float w0,float h0,float w1,Mat mat,float ch,float bevel=.01f)
            =>m.Prism(Rect(w0*2,h0*2,ch),z0,z1,mat,bevel,0,null,h,1,w1/w0);
        Part(-.215f,.215f,.15f,.172f,.15f,Dark,.055f);
        foreach(int s in new[]{-1,1})
        {
            Part(s*.15f,s*.315f,.158f,.18f,.2f,Bronze,.045f);
            Part(s*.305f,s*.352f,.213f,.238f,.213f,Gold,.062f);
            Part(s*.35f,s*.392f,.186f,.21f,.168f,Steel,.055f,.013f);
            // Sun of the order cast into the striking face.
            V sun=h+Z*s*.392f;
            m.Lathe(new[]{(-.01f,.072f),(.008f,.07f),(.014f,.06f),(.006f,.05f)},Gold,28,sun,Turn(X,s*PI/2));
            m.Dome(sun,Z*s,.034f,Gold,.5f,16);
            for(int i=0;i<12;i++){ float q=i*Tau/12; V d=P(Sin(q),Cos(q),0); m.Sweep(new[]{sun+d*.08f,sun+d*(i%2==0?.142f:.115f)},new[]{.015f,.002f},Gold,4,.8f,Z,0,2,.05f,20); }
            Part(s*.128f,s*.162f,.172f,.194f,.172f,Gold,.058f);
            foreach(int x in new[]{-1,1})
            {
                foreach(int y in new[]{-1,1}) m.Dome(h+P(x*.15f,y*.165f,s*.352f),Z*s,.02f,Bronze);
                m.Sweep(new[]{h+P(x*.165f,0,s*.17f),h+P(x*.208f,0,s*.3f)},new[]{.02f,.026f},Gold,4,1,null,0,2,.05f,20);
            }
            // Side roundel with a glowing rune.
            var f=Turn(Z,-s*PI/2); V c=h+X*s*.15f;
            m.Lathe(new[]{(-.02f,.108f),(.018f,.112f),(.03f,.1f),(.03f,.088f),(.016f,.082f)},Gold,32,c,f);
            m.Lathe(new[]{(0,.084f),(.016f,.082f)},Black,24,c,f);
            for(int i=0;i<8;i++)
            {
                float q=i*Tau/8; V d=P(0,Cos(q),Sin(q));
                m.Sweep(new[]{c+X*s*.02f+d*.014f,c+X*s*.022f+d*(i%2==0?.072f:.05f)},new[]{.0115f,.003f},Rune,4);
            }
            m.Dome(c+X*s*.018f,X*s,.026f,Rune,.8f,12);
        }
        m.Lathe(new[]{(.41f,.05f),(.425f,.088f),(.455f,.092f),(.47f,.07f)},Gold,8,default,null,20);
        m.Lathe(new[]{(.775f,.1f),(.8f,.104f),(.825f,.075f),(.84f,.05f)},Gold,8,default,null,20);
        m.Sweep(new[]{P(0,.83f,0),P(0,.95f,0)},new[]{.045f,.001f},Steel,4,1,null,0,2,.05f,20);
    }

    internal static void Eyeball(Sculpt m,V e,V look,V glint,float r,uint white,uint high,uint low,uint ring,float glow=0)
    {
        var f=new Basis(new Quaternion(Z,look)); var v=new List<V>(); var q=new List<int[]>();
        const int R=34,N=36;
        for(int i=0;i<R;i++) for(int j=0;j<N;j++)
        { float a=Mix(.03f,1.75f,i/(R-1f)),b=j*Tau/N; v.Add(e+f*P(Sin(a)*Sin(b),Sin(a)*Cos(b),Cos(a))*r); }
        for(int i=0;i<R-1;i++) for(int j=0;j<N;j++) q.Add(new[]{i*N+j,i*N+(j+1)%N,(i+1)*N+(j+1)%N,(i+1)*N+j});
        q.Add(Enumerable.Range(0,N).ToArray()); q.Add(Enumerable.Range((R-1)*N,N).ToArray());
        m.Emit(v,q,new Mat(white,0,.9f,glow),180,(p,_,c)=>
        {
            V d=(p-e).Normalized(); float a=d.AngleTo(look);
            if(d.AngleTo(glint)<.12f) return Colors.White;
            if(a<.18f) return Hex(0x0b0a10);
            if(a<.4f) return Hex(high).Lerp(Hex(low),Smooth(-.2f,.35f,d.Y));
            return a<.48f?Hex(ring):c;
        },0);
    }
    internal static void Head(Sculpt m)
    {
        float Skull(V p)
        {
            // The face mirrors, so work on one half.
            float x=Abs(p.X); V q=P(x,p.Y,p.Z);
            float d=Ball(p,P(0,.03f,-.015f),P(.142f,.17f,.158f));
            d=Join(d,Slab(p,P(0,-.095f,.035f),P(.1f,.07f,.088f),.055f),.05f);
            d=Join(d,Ball(p,P(0,-.142f,.105f),P(.05f,.036f,.036f)),.03f);
            d=Join(d,Ball(q,P(.083f,-.018f,.098f),P(.042f,.036f,.036f)),.035f);
            d=Join(d,Rod(q,P(.1f,.052f,.115f),P(.022f,.038f,.148f),.021f,.025f),.02f);
            d=Join(d,Ball(q,P(.05f,-.075f,.125f),P(.03f,.035f,.03f)),.03f);
            d=Carve(d,Ball(q,P(.053f,.008f,.163f),P(.034f,.023f,.03f)),.018f);
            d=Join(d,Rod(p,P(0,.035f,.146f),P(0,-.028f,.19f),.0175f,.0235f),.016f);
            d=Join(d,Ball(p,P(0,-.036f,.188f),P(.026f,.0215f,.024f)),.012f);
            d=Join(d,Ball(q,P(.024f,-.04f,.17f),P(.0165f,.015f,.02f)),.009f);
            d=Join(d,Rod(p,P(-.03f,-.098f,.145f),P(.03f,-.098f,.145f),.012f,.012f),.014f);
            d=Join(d,Rod(p,P(-.026f,-.12f,.143f),P(.026f,-.12f,.143f),.015f,.015f),.014f);
            d=Carve(d,Rod(p,P(-.036f,-.108f,.162f),P(.036f,-.108f,.162f),.0035f,.0035f),.006f);
            // Heavy lids give the eyes a stern, readable shape.
            float lid=p.DistanceTo(P(Sign(p.X)*.053f,.008f,.124f))-.0345f,ex=x-.053f,ey=p.Y-.008f;
            d=Join(d,Max(lid,-(ey-.0035f-.3f*ex)),.005f);
            return Join(d,Max(lid,ey+.0125f-.08f*ex),.006f);
        }
        Color Face(V p,V n,Color c)
        {
            float x=Abs(p.X); float Blob(float a,float b,float d,float r)=>Bell(P(x-a,p.Y-b,p.Z-d).Length(),r);
            c=c.Lerp(Hex(0xc05a42),Min(.85f,Blob(0,-.036f,.195f,.034f)*.8f+Blob(.085f,-.025f,.12f,.045f)*.75f));
            c=c.Lerp(Hex(0x7c4438),Min(1,Blob(.053f,.012f,.15f,.034f)*.75f));
            c=c.Lerp(Hex(0xeab286),Min(.7f,Blob(0,.03f,.17f,.02f)+Blob(.085f,.012f,.135f,.022f)*.8f));
            if(p.Z>.13f) c=c.Lerp(Hex(0x9a4438),.8f*Bell(p.Y+.108f,.016f)*Bell(p.X,.036f));
            float scar=Bell(p.X+.066f+.35f*p.Y,.005f)*Smooth(-.075f,-.05f,p.Y)*(1-Smooth(.07f,.1f,p.Y))*(p.Z>.08f?1:0);
            return c.Lerp(Hex(0xf0bda2),scar*.85f);
        }
        m.Clay(Skull,P(-.18f,-.21f,-.02f),P(.18f,.12f,.235f),.0036f,Skin,Face,p=>p.Z>.02f);
        foreach(int s in new[]{-1,1})
        {
            V e=P(s*.053f,.008f,.124f),look=P(-s*.05f,-.03f,1).Normalized(),glint=(look+P(.16f,.22f,0)).Normalized();
            Eyeball(m,e,look,glint,.0305f,0xc9bcab,0x9fe0ff,0x3d8fd0,0x1d3c66);
            for(int i=0;i<9;i++)
            {
                float t=i/8f; V b=P(s*Mix(.018f,.108f,t),.044f+.016f*Sin(t*2.6f),Mix(.172f,.128f,t));
                m.Sweep(new[]{b-Y*.012f,b+P(s*.012f,.006f,.012f),b+P(s*(.03f+.012f*t),.02f-.01f*t,.004f)},new[]{.013f,.0135f,.001f},Hair,6,1,null,6,2,.12f);
            }
        }
        // Beard: thick carved locks over a soft mass, two bound braids, moustache on top.
        void Lock(V a,V b,V c,V d,float r,int k=10)
            =>m.Sweep(new[]{a,b,c,d},new[]{r*.75f,r,r*.8f,.002f},Hair,7,.72f,P(0,.25f,1),k,2,.14f);
        m.Clay(p=>Carve(Join(Join(Slab(p,P(0,-.13f,.06f),P(.108f,.055f,.085f),.05f),Ball(p,P(0,-.2f,.115f),P(.1f,.1f,.062f)),.04f),
            Ball(p,P(0,-.29f,.13f),P(.062f,.1f,.045f)),.04f),Slab(p,P(0,-.05f,.16f),P(.066f,.05f,.09f),.02f),.015f),
            P(-.15f,-.42f,-.05f),P(.15f,-.02f,.22f),.009f,new Mat(0x63301a,0,.2f));
        int row=0;
        foreach(var(n,y0,ln,r,zz) in new[]{(13,-.15f,.2f,.026f,0f),(11,-.125f,.2f,.027f,.012f),(9,-.105f,.17f,.026f,.022f)})
        {
            for(int i=0;i<n;i++)
            {
                float t=(i+.5f)/n*2-1+Rand(-.04f,.04f),a=t*1.45f;
                V b=P(Sin(a)*.118f,y0+.075f*Pow(Abs(t),1.5f)-(row==2&&Abs(t)<.32f?.03f:0),.04f+Cos(a)*.115f+zz*.5f);
                float drop=ln*(1.25f-.75f*Abs(t))+Rand(-.015f,.015f);
                V tip=P(b.X*.42f+(t<0?-.012f:.012f),b.Y-drop,.115f+.05f*(1-Abs(t))+zz);
                Lock(b+P(0,.025f,-.012f),b+P(Sin(a)*.022f,-drop*.28f,.012f+.012f*Cos(a)),b.Lerp(tip,.68f)+P(Sin(a)*.024f,0,.022f),tip,r);
            }
            row++;
        }
        foreach(int s in new[]{-1,1})
        {
            for(int i=0;i<6;i++)
            {
                float y=-.2f-i*.031f,x=s*(.052f+.004f*Sin(i)),z=.172f+.006f*i;
                foreach(int q in new[]{-1,1}) m.Sweep(new[]{P(x+q*.02f,y+.02f,z),P(x+q*.004f,y-.002f,z+.02f),P(x-q*.015f,y-.024f,z+.002f)},new[]{.008f,.0185f,.006f},Hair,7,1,null,6,2,.16f);
            }
            m.Lathe(new[]{(-.018f,.026f),(-.012f,.03f),(.012f,.03f),(.018f,.026f)},Gold,14,P(s*.054f,-.388f,.206f));
            Lock(P(s*.054f,-.395f,.204f),P(s*.05f,-.42f,.21f),P(s*.056f,-.445f,.212f),P(s*.046f,-.48f,.202f),.024f);
            for(int i=0;i<5;i++)
            {
                V o=P(s*(.006f+.004f*i),-.062f-.0065f*i,.186f-.003f*i);
                Lock(o,o+P(s*.034f,-.004f-.006f*i,.012f),o+P(s*(.078f-.006f*i),-.05f-.012f*i,-.006f),o+P(s*(.112f-.013f*i),-.085f-.02f*i,-.03f),.0175f,11);
            }
        }
        // Open helm. The lower border rises over the brow and falls into cheek guards.
        V C=P(0,.025f,-.012f);
        float Rim(float a)
        {
            float f=Abs(a-Tau*Round(a/Tau));
            return 1.4f+.62f*Smooth(.66f,.92f,f)-.1f*Bell(f,.5f)+.06f*Bell(f,.09f);
        }
        V Helm(float u,float v)
        {
            float a=u*Tau,e=Rim(a)*v,s=Sin(e),c=Cos(e),brow=.01f*Bell(e-1.22f,.08f);
            if(c<0) s=Mix(s,.96f,.85f);
            return P(Sin(a)*s*(.184f+brow),(c>0?.198f:.235f)*c,Cos(a)*s*((Cos(a)>0?.204f:.194f)+brow)+.004f*Smooth(1.5f,2.1f,e))+C;
        }
        var us=new List<float>();
        for(int i=0;i<13;i++) us.Add(i*.1f/13);
        for(int i=0;i<13;i++) us.Add(.1f+i*.052f/13);
        for(int i=0;i<=21;i++) us.Add(.152f+i*.348f/21);
        for(int i=us.Count-2;i>0;i--) us.Add(1-us[i]);
        m.Shell(Helm,0,26,.012f,Steel,C,true,"v1",.026f,.013f,Gold,us.ToArray(),.02f);
        var band=Loop(72,a=>Helm(a/Tau,1.17f/Rim(a))); m.Ribbon(band,Away(band,C),.03f,.012f,Gold,true);
        for(int i=0;i<12;i++){ float a=(i+.5f)*Tau/12; V p=Helm(a/Tau,1.17f/Rim(a)),n=(p-C).Normalized(); m.Dome(p+n*.01f,n,.0125f,Bronze); }
        V jewel=Helm(0,.86f);
        m.Prism(new V2[]{new(-.03f,0),new(0,-.045f),new(.03f,0),new(.018f,.045f),new(0,.062f),new(-.018f,.045f)},-.008f,.008f,Gold,.004f,.01f,Turn(X,-.2f),jewel+P(0,.006f,.012f));
        m.Dome(jewel+P(0,.01f,.028f),P(0,.15f,1),.0165f,Gem,.9f,12);
        foreach(int s in new[]{-1,1})
        {
            V q=Helm(s>0?.25f:.75f,.8f);
            m.Lathe(new[]{(-.01f,.046f),(.016f,.048f),(.026f,.036f)},Gold,20,q,Turn(Z,-s*PI/2));
            m.Dome(q+X*s*.024f,X*s,.02f,Bronze);
            for(int i=0;i<5;i++)
            {
                V root=q+P(s*.016f,.012f*i-.012f,-.012f),d=P(s*.16f,.42f+.2f*i,-1+.1f*i).Normalized(); float ln=.125f+.026f*i;
                m.Sweep(new[]{root,root+d*ln*.45f+X*s*.018f,root+d*ln*.85f+P(s*.012f,.02f,0),root+d*ln+P(0,.045f,.008f)},new[]{.017f,.025f,.018f,.002f},Gold,6,.35f,X*s,9);
            }
        }
        // Crest: a gold keel carrying a deep crimson horsehair brush.
        var keel=Trace(30,k=>{ float t=Mix(-1.02f,1.55f,k); return P(0,C.Y+.204f*Cos(t),C.Z-Sin(t)*(t<0?.208f:.198f)); });
        m.Ribbon(keel,Away(keel,C),.044f,.034f,Gold,false,q=>.65f+.35f*Sin(PI*q));
        for(int i=0;i<58;i++)
        {
            float k=i/57f,e=Mix(-.92f,1.62f,k),ln=(.135f+.045f*Sin(k*3))*Rand(.9f,1.1f),side=(i%3-1)*.017f;
            V d=P(0,Cos(e),-Sin(e)),root=C+d*.218f,back=P(0,-.18f,-.75f)*ln;
            m.Sweep(new[]{root+X*side*.5f,root+d*ln*.55f+X*side*1.3f+back*.1f,root+d*ln*.95f+X*side*1.9f+back*.4f,root+d*ln*1.08f+X*side*1.6f+back*.85f},
                new[]{.018f,.025f,.0185f,.0015f},Plume,6,.75f,X,8,2,.16f);
        }
        for(int i=0;i<9;i++)
        {
            V o=C+P((i%3-1)*.018f,-.012f*i,-.212f); float ln=.2f+.02f*i;
            m.Sweep(new[]{o,o+P(0,-.03f,-.05f),o+P(0,-ln*.55f,-.085f),o+P((i%3-1)*.02f,-ln,-.07f)},new[]{.018f,.026f,.02f,.002f},Plume,6,1,null,9,2,.16f);
        }
    }
    static float Sign(float x)=>x<0?-1:1;
}

using Godot;
using System;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;

// Ears, horns, hair and beards for HeroHeads.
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
                for(int i=0;i<4;i++){ V o=c+side*(.014f*(i-1.5f))-Z*.004f; m.Sweep(new[]{o,o+up*.04f+Z*.02f,o+up*.08f+Z*.014f},new[]{.009f,.0075f,.0008f},new Mat(Lift(Lift(hair.Hex)),0,.1f),5,.6f,null,6,2,.12f); }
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
                V c=P(q*.112f,.165f,-.01f); m.Dome(c-Z*.012f,P(q*.25f,.3f,1),.046f,hair,.7f,16); m.Dome(c+P(q*.004f,.004f,.014f),P(q*.25f,.2f,1),.027f,new Mat(Shade(hair.Hex,.5f)),.4f,12);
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

    // ---- hair -------------------------------------------------------------
    static readonly V Pate=P(0,.036f,-.016f);
    /// <summary>Point over the scalp: azimuth from the face, angle down from the crown.</summary>
    V Scalp(float a,float e,float up=0){ float k=s.Fem?.95f:1; V d=P(Sin(a)*Sin(e),Cos(e),Cos(a)*Sin(e)); return Pate+d*(P(.146f*k,.17f,.16f)+V.One*up); }
    void Lock(V a,V b,V c,V d,float r,int k=9)=>m.Sweep(new[]{a,b,c,d},new[]{r*.22f,r,r*.8f,.0012f},hair,7,.55f,(b-Pate).Normalized(),k,2,.13f);
    void Undercap()
        =>m.Clay(p=>Max(Ball(p,Pate,P(s.Fem?.143f:.15f,.175f,.165f)),.035f+.5f*p.Z-p.Y),P(-.17f,-.1f,-.2f),P(.17f,.23f,.17f),.009f,new Mat(Shade(hair.Hex,.62f),0,.15f));
    /// <summary>Hair combed from every edge of the scalp to one knot.</summary>
    void Gathered(V knot,float r=.02f)
    {
        Undercap();
        V kd=((knot-Pate)/P(.146f,.17f,.16f)).Normalized();
        for(int layer=0;layer<2;layer++) for(int i=0;i<40;i++)
        {
            // Follow the skull along a great circle, so every strand stays on top of the scalp.
            float a=(i+.5f*layer)/40f*Tau,c=Cos(a),e=(1.13f-.06f*Max(0,c)+.75f*Smooth(-.3f,.6f,-c))*(1-.05f*layer)+Rand(-.03f,.03f); V d=P(Sin(a)*Sin(e),Cos(e),Cos(a)*Sin(e));
            var path=Trace(5,t=>{ V q=d.Lerp(kd,t*.96f).Normalized(); return t>.99f?knot:Pate+q*(P(.146f*(s.Fem?.95f:1),.17f,.16f)+V.One*(.006f+.014f*Sin(PI*Min(1,t+.12f))+.004f*layer)); });
            m.Sweep(path,new[]{r*.12f,r*.72f,r*.86f,r*.8f,r*.5f},hair,7,.5f,(path[2]-Pate).Normalized(),14,2,.09f);
        }
        if(s.Fem) foreach(int q in Sides) Lock(P(q*.06f,.15f,.12f),P(q*.125f,.09f,.115f),P(q*.142f,-.02f,.09f),P(q*.12f,-.13f,.095f),.0125f,11);
    }
    /// <summary>Locks fall from a parting and follow the skull to the hairline.</summary>
    void Combed(float down,float r=.021f,bool part=true)
    {
        Undercap();
        // Long strands run unbroken from the parting to the hairline; a second layer breaks the outline.
        for(int row=0;row<2;row++)
        {
            int n=row==0?46:30; for(int i=0;i<n;i++)
            {
                float a=(i+.5f*row+Rand(-.25f,.25f))/n*Tau,c=Cos(a),end=c>.35f?(s.Fem?Mix(1.18f,1.04f,c):Mix(1.12f,.86f,c)):Mix(1.55f,2,Smooth(-.35f,.5f,-c)); end+=down*Smooth(-.2f,.4f,-c)+Rand(-.06f,.09f)-.05f*row;
                float e0=.05f+.13f*row,sw=(part?.55f*Sin(a):.35f)+Rand(-.06f,.06f),flick=Rand(-.10f,.10f),lift=.013f+.007f*row+Rand(0,.003f);
                var path=Trace(6,t=>Scalp(a+sw*(1-t)*(1-t)+flick*t*t,Mix(e0,end,t),lift*Sin(PI*Min(.93f,.16f+.84f*t))+(t>.99f?.004f:0)));
                m.Sweep(path,new[]{r*.34f,r*.62f,r*.78f,r*.74f,r*.5f,.0012f},hair,7,.5f,(path[2]-Pate).Normalized(),14,2,.09f);
            }
        }
        if(!s.Fem && s.Gear is not ("Band" or "Bandit" or "Circlet" or "Crown")) for(int i=0;i<17;i++)
        {
            // A forelock swept to one side.
            float t=i/16f; Lock(P(.03f-.05f*t,.196f,.03f),P(Mix(-.03f,.09f,t),.178f-.012f*t,.125f-.02f*t),P(Mix(-.062f,.118f,t),.135f-.018f*t,.152f-.04f*t*t),P(Mix(-.088f,.142f,t),.088f+.02f*Sin(t*5)-.03f*t,.142f-.055f*t*t),.0115f,12);
        }
    }
    void HairDo()
    {
        if(s.Hair==LookHair.None || s.HairColor==0 || hidden || s.Gear is "Corinth") return;
        if(capped){ Escaping(); return; }
        switch(s.Hair)
        {
            case LookHair.Short: Combed(.08f,.022f); if(s.Fem) Fringe(); break;
            case LookHair.Long:
                Combed(.25f); if(s.Fem) Fringe();
                for(int row=0;row<3;row++) for(int i=0;i<22;i++)
                {
                    float a=Mix(1.25f+.12f*row,Tau-1.25f-.12f*row,(i+Rand(-.3f,.3f))/21f),c=Cos(a),sn=Sin(a),l=Rand(.3f,.4f)-.05f*row; V o=Scalp(a,1.25f+.12f*row,.012f);
                    Lock(o,o+P(sn*.028f,-l*.3f,c*.02f-.012f),o+P(sn*.03f,-l*.7f,c*.035f-.035f),o+P(sn*.018f,-l,c*.03f-.055f),.0175f,13);
                }
                foreach(int q in Sides) for(int j=0;j<6;j++){ float i=j*.5f; Lock(P(q*(.075f+.016f*i),.145f-.01f*i,.088f-.03f*i),P(q*(.138f+.005f*i),.05f,.09f-.03f*i),P(q*(.148f+.006f*i),-.08f,.075f-.02f*i),P(q*(.13f+.014f*i),-.25f-.02f*i,.075f-.015f*i),.0125f,13); }
                break;
            case LookHair.Tail:
            {
                V knot=P(0,.115f,-.2f); Gathered(knot); m.Lathe(new[]{(-.016f,.03f),(-.01f,.036f),(.01f,.036f),(.016f,.03f)},Brass,14,knot,Turn(X,-1.25f));
                for(int i=0;i<20;i++){ float a=i*2.4f,r=Sqrt(i/20f)*.045f,l=Rand(.32f,.44f); V d=P(Sin(a)*r,Cos(a)*r,0); m.Sweep(new[]{knot+d*.4f,knot+d+P(0,.02f,-.06f),knot+d*1.5f+P(0,-l*.4f,-.105f),knot+d+P(0,-l,-.075f)},new[]{.012f,.021f,.018f,.0014f},hair,7,.7f,null,11,2,.14f); }
                if(s.Fem) Fringe(); break;
            }
            case LookHair.Braid: Gathered(P(0,.04f,-.185f)); Plait(P(0,.03f,-.2f)); if(s.Fem){ Fringe(); SidePlaits(); } break;
            case LookHair.Mohawk:
                for(int i=0;i<15;i++) for(int q=-1;q<=1;q++)
                {
                    float e=Mix(-.95f,1.75f,i/14f),l=(.13f+.03f*Sin(i*.4f))*Rand(.85f,1.1f); V d=P(0,Cos(e),-Sin(e)),o=Pate+d*P(1,.166f,.157f)+X*q*.012f;
                    m.Sweep(new[]{o-d*.012f,o+d*l*.5f+X*q*.012f,o+d*l*.9f+X*q*.014f-Z*l*.3f,o+d*l-Z*l*.62f},new[]{.0165f,.021f,.013f,.0014f},hair,6,.75f,X,7,2,.16f);
                }
                break;
            case LookHair.Bun:
            {
                V knot=P(0,.215f,-.085f); Gathered(knot,.018f);
                for(int i=0;i<12;i++){ float a=i*Tau/12; V d=P(Sin(a),0,Cos(a)); m.Sweep(new[]{knot-Y*.012f,knot+d*.04f+Y*.02f,knot+d*.022f+Y*.056f,knot+Y*.05f},new[]{.012f,.019f,.014f,.006f},hair,7,.7f,null,9,2,.12f); }
                m.Sweep(new[]{knot+P(-.1f,.036f,0),knot+P(.1f,.012f,.01f)},new[]{.0045f,.0045f},Brass,7); m.Dome(knot+P(-.103f,.037f,0),-X,.012f,Gold,1,10); break;
            }
            case LookHair.Wild:
            {
                Combed(.2f,.02f,false); bool ears=s.Ears is LookEars.Cat or LookEars.Fox or LookEars.Wolf or LookEars.Bear or LookEars.Rabbit;
                for(int i=0;i<44;i++)
                {
                    float a=i*2.4f,e=.3f+1.35f*Sqrt(i/44f); if(Cos(a)>.45f && e>1) continue;
                    V o=Scalp(a,e),d=(o-Pate).Normalized(); float l=Rand(.09f,.16f)*(ears && o.Y>.12f?.55f:1);
                    V side=Y.Cross(d).Normalized()*Rand(-.5f,.5f)*l,fall=d*.55f+P(0,-.35f*Smooth(.9f,.2f,d.Y),-.5f);
                    m.Sweep(new[]{o-d*.01f,o+d*l*.3f+fall*l*.12f,o+d*l*.45f+fall*l*.5f+side*.5f,o+d*l*.5f+fall*l*1.05f+side},new[]{.018f,.026f,.019f,.0014f},hair,7,.6f,d,8,2,.13f);
                }
                if(s.Fem) Fringe(); else for(int i=0;i<6;i++){ float t=i/5f*2-1; Lock(P(t*.06f,.185f,.075f),P(t*.09f,.165f,.135f),P(t*.105f,.125f,.158f),P(t*.115f+.012f,.085f+.03f*Abs(t),.155f),.016f); }
                break;
            }
        }
    }
    /// <summary>Only what falls from under a brim.</summary>
    void Escaping()
    {
        if(s.Hair is LookHair.Braid) Plait(P(0,-.06f,-.17f));
        else if(s.Gear=="Hood") foreach(int q in Sides) for(int i=0;i<4;i++) Lock(P(q*(.04f+.02f*i),.14f-.012f*i,.12f-.008f*i),P(q*(.1f+.012f*i),.08f,.135f-.012f*i),P(q*(.128f+.006f*i),-.06f,.115f),P(q*(.12f+.01f*i),-.2f-.04f*i,.12f),.016f,11);
        else for(int i=0;i<15;i++){ float a=Mix(1.7f,Tau-1.7f,i/14f); V o=Scalp(a,1.75f,.005f); Lock(o,o+P(Sin(a)*.02f,-.05f,Cos(a)*.02f),o+P(Sin(a)*.02f,-.09f,Cos(a)*.03f),o+P(0,-.14f,Cos(a)*.03f),.02f); }
        if(s.Fem && s.Hair==LookHair.Braid) SidePlaits();
    }
    void Fringe()
    {
        // Swept from an off-centre parting; the outer strands frame the cheeks.
        for(int i=0;i<19;i++)
        {
            float t=i/18f*2-1,part=.022f,side=t<part*8?-1:1,k=Abs(t-part*8)/(side<0?1+part*8:1-part*8); float x1=.118f*t; V o=P(part+t*.030f,.198f-.012f*t*t,.045f);
            float b=.090f-.030f*k-.085f*Pow(k,4)+Rand(-.006f,.006f); Lock(o,P(Mix(part,x1,.62f),.166f-.018f*t*t,.128f-.026f*t*t),P(x1*.97f+side*.004f,.122f-.028f*t*t,.153f-.044f*t*t),P(x1+side*(.010f+.010f*k),b,.151f-.050f*t*t),.0128f,12);
        }
    }
    void Plait(V at)
    {
        for(int i=0;i<9;i++)
        {
            float y=at.Y-i*.046f,z=at.Z-.035f*Sin(i*.42f)-.012f,r=1-.05f*i; foreach(int q in Sides) m.Sweep(new[]{P(q*.036f*r,y+.032f,z),P(q*.008f,y-.003f,z-.034f*r),P(-q*.026f*r,y-.036f,z)},new[]{.013f*r,.031f*r,.01f*r},hair,8,.85f,null,7,2,.14f);
        }
        V end=P(0,at.Y-.43f,at.Z-.02f); m.Lathe(new[]{(-.016f,.02f),(-.01f,.025f),(.01f,.025f),(.016f,.02f)},Gold,14,end);
        for(int i=0;i<6;i++){ float a=i*Tau/6; m.Sweep(new[]{end,end+P(Sin(a)*.016f,-.04f,Cos(a)*.016f),end+P(Sin(a)*.006f,-.09f,0)},new[]{.012f,.014f,.001f},hair,6,1,null,6,2,.14f); }
    }
    void SidePlaits()
    {
        foreach(int q in Sides)
        {
            for(int i=0;i<7;i++){ float y=-.03f-i*.034f; foreach(int k in Sides) m.Sweep(new[]{P(q*.136f+k*.018f,y+.022f,.072f),P(q*.138f+k*.004f,y-.002f,.09f),P(q*.136f-k*.014f,y-.026f,.074f)},new[]{.008f,.0175f,.006f},hair,7,1,null,6,2,.14f); }
            m.Lathe(new[]{(-.013f,.014f),(-.008f,.018f),(.008f,.018f),(.013f,.014f)},Gold,12,P(q*.136f,-.275f,.076f)); V e=P(q*.136f,-.28f,.076f);
            for(int i=0;i<4;i++) m.Sweep(new[]{e,e+P(.01f*(i-1.5f),-.03f,.004f),e+P(.004f*(i-1.5f),-.07f,0)},new[]{.008f,.01f,.001f},hair,6,1,null,6);
        }
    }
    void Beard()
    {
        float zz=s.Face!=LookFace.Human?.03f:0;
        for(int row=0;row<3;row++)
        {
            int n=13-2*row;
            for(int i=0;i<n;i++)
            {
                float t=(i+.5f)/n*2-1+Rand(-.04f,.04f),a=t*1.42f,l=(row==0?.17f:.14f)*(1.2f-.7f*Abs(t))*Rand(.9f,1.1f);
                V o=P(Sin(a)*(.108f+zz*.6f),-.118f+.014f*row+.07f*Pow(Abs(t),1.6f)-(row==2&&Abs(t)<.34f?.02f:0),.045f+Cos(a)*(.092f+zz)+.007f*row),e=P(o.X*.5f,o.Y-l,.11f+zz+.045f*(1-Abs(t)));
                Lock(o+P(0,.018f,-.01f),o+P(Sin(a)*.016f,-l*.28f,.013f),o.Lerp(e,.68f)+P(Sin(a)*.016f,0,.016f),e,.0205f);
            }
        }
        foreach(int q in Sides) for(int i=0;i<4;i++)
        { V o=P(q*(.005f+.004f*i),-.062f-.006f*i,.182f+zz*1.6f-.003f*i); Lock(o,o+P(q*.03f,-.005f-.006f*i,.008f),o+P(q*(.066f-.005f*i),-.036f-.01f*i,-.012f),o+P(q*(.09f-.01f*i),-.066f-.016f*i,-.036f),.0135f); }
    }
}

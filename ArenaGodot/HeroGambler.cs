using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using static HeroPaladin;
using V = Godot.Vector3;

// The bookie behind the bars next door: a deep patched hood, a scarf and a heavy mantle
// over his elbows. The face under it is one of the baked faces. Origin at the middle of the head.
public static class HeroGambler
{
    static readonly Mat Hood=new(0x3a2238,0,.06f,0,1,0x1f111e,0x54354c),Mantle=new(0x2b1a2e,0,.05f,0,1,0x170d1a,0x402a43),Void=new(0x0c080d),Scarf=new(0x7d2a22,0,.06f,0,1,0x4a1614,0xa04534),
        Patch=new(0x6b4b34,0,.06f,0,1,0x44301f,0x86634a),Gold=new(0xc08a3a,1,.7f,0,0,0,0xe0b060),Brass=new(0x8f6630,1,.55f),Leather=new(0x4c2e1e,0,.2f,0,2),Ruby=new(0xb02020,0,.8f,.25f);

    public static Dictionary<string,Sculpt> Build()
    {
        Seed(47); var m=new Sculpt();
        V C=P(0,.03f,0),Mid=P(0,-.4f,0);
        V Drape(float u,float v)
        {
            float a=u*Tau,s=Sin(a),c=Cos(a),q=Max(v,0),fold=1+.045f*Pow(q,1.3f)*Cos(a*11+.9f*Sin(a*3))+.016f*q*Cos(a*27+2);
            float rx=Curve(v,(0,.125f),(.25f,.215f),(.5f,.345f),(.7f,.395f),(1,.425f)),rz=Curve(v,(0,.125f),(.25f,.165f),(.5f,.195f),(.7f,.205f),(1,.225f));
            float y=Curve(v,(0,-.185f),(.25f,-.205f),(.5f,-.260f),(.7f,-.345f),(1,-.62f));
            return P(s*rx*fold,y-.035f*Smooth(.3f,1,c)*q*(1-q)*4,c*rz*fold);
        }
        V Outer(float u,float v)
        {
            float a=u*Tau,s=Sin(a),c=Cos(a),up=Max(0,c),q=Max(v,0);
            float w=Curve(v,(0,.158f),(.12f,.196f),(.4f,.226f),(.7f,.196f),(.9f,.112f),(1,.012f)),hi=Curve(v,(0,.098f),(.12f,.190f),(.4f,.272f),(.7f,.254f),(.9f,.158f),(1,.022f)),lo=Curve(v,(0,.205f),(.4f,.232f),(.8f,.18f),(1,.022f));
            float z=Curve(v,(0,.215f),(.12f,.185f),(.4f,.045f),(.7f,-.10f),(.9f,-.185f),(1,-.215f));
            float crease=1+Smooth(.05f,.4f,v)*(.032f*Sin(a*6+v*8)+.018f*Sin(a*13-v*11))+.024f*Bell(v-.2f,.05f)*(.6f+.4f*Cos(a*3))+(.030f*Sin(a*4+.9f)+.015f*Sin(a*9))*(1-.7f*q);
            z+=.045f*Pow(up,3)*(1-q)*(1-q);
            float peak=.045f*Pow(up,5)*(1-q)+.030f*Pow(up,7)*Bell(v-.6f,.3f);
            return P(s*w*crease*(1-.30f*up*up*(1-.5f*q)),C.Y+(c>0?hi*c:lo*c)*crease+peak,z+(c>0?.055f*c:.02f*c*c)*(1-q));
        }
        m.Shell(Drape,96,24,.014f,Mantle,Mid,true,"v1",.03f,.010f,Brass);
        m.Shell(Outer,72,30,.015f,Hood,C,true,"v0",.020f,.009f,Patch);
        m.Shell((u,v)=>{ V p=Outer(u,Mix(.05f,1,v)); return C+(p-C)*P(.93f,.93f,.97f); },36,12,.006f,Void,C,true);
        // Heavy stitches along the brim and a sewn-on patch.
        for(int i=0;i<30;i++){ float u=(i+.5f)/30; V p=Outer(u,.085f),d=(Outer(u+.006f,.085f)-p).Normalized(),n=(p-C).Normalized(); m.Sweep(new[]{p-d*.007f+n*.002f,p+n*.0075f,p+d*.007f+n*.002f},new[]{.0028f,.0028f},Brass,5); }
        V On(float x,float y)=>Outer(.135f+x*.045f,.44f+y*.10f);
        for(int k=0;k<2;k++)
        {
            var edge=Trace(33,t=>{ float a=t*Tau; var o=Super(a,5); return On(o.X*(k==0?1:.74f),o.Y*(k==0?1:.74f)); }); var up=Away(edge,C);
            if(k==0) m.Shell((u,v)=>{ var o=Super(u*Tau,5); V p=On(o.X*(1-v),o.Y*(1-v)); return p+(p-C).Normalized()*.006f; },33,6,.006f,Patch,C,true);
            else for(int i=1;i<32;i+=2) m.Sweep(new[]{edge[i-1]+up[i]*.012f,edge[i+1]+up[i]*.012f},new[]{.0024f,.0024f},Leather,5);
        }
        // Scarf wound twice round the neck, one end down the chest.
        for(int k=0;k<2;k++) m.Sweep(Trace(41,t=>{ float a=t*Tau; return P(Sin(a)*(.150f+.014f*k),-.196f-.036f*k+.012f*Sin(a*2+k*2)-.022f*Cos(a),Cos(a)*(.150f+.012f*k)+.012f); }),new[]{.034f,.034f},Scarf,12,.8f,Y,0,2,.05f,60);
        m.Sweep(new[]{P(.055f,-.185f,.165f),P(.075f,-.25f,.205f),P(.082f,-.33f,.226f),P(.076f,-.42f,.236f)},new[]{.026f,.034f,.038f,.043f},Scarf,12,.34f,Z,14,3);
        for(int i=0;i<7;i++){ V p=P(.076f+(i-3)*.0125f,-.424f,.236f); m.Sweep(new[]{p,p-Y*.016f+Z*.002f,p-Y*Rand(.030f,.042f)},new[]{.0052f,.0046f,.001f},Scarf,5); }
        // A chain of won coins.
        var rope=Trace(25,t=>{ float x=Mix(-.15f,.15f,t); return P(x,-.235f-.115f*Sin(t*PI),.175f+.062f*Sin(t*PI)); });
        for(int i=0;i<24;i++){ V at=(rope[i]+rope[i+1])*.5f,al=(rope[i+1]-rope[i]).Normalized(),side=al.Cross(Z).Normalized(); if(i%2==0) side=(side*.35f+Z).Normalized(); m.Sweep(Trace(11,t=>at+al*Cos(t*Tau)*.0098f+side*Sin(t*Tau)*.0060f),new[]{.0022f,.0022f},Gold,5,1,al.Cross(side)); }
        foreach(var(i,r) in new[]{(5,.016f),(9,.019f),(12,.030f),(15,.019f),(19,.016f)})
        {
            V at=rope[i]-Y*(r+.006f)+Z*.012f,n=P(0,.12f,1).Normalized(); var f=new Godot.Basis(new Godot.Quaternion(Y,n));
            m.Lathe(new[]{(-.0032f,r*.95f),(.0032f,r),(.0052f,r*.93f),(.0052f,r*.80f),(.0026f,r*.76f)},Gold,24,at,f); m.Dome(at+n*.003f,n,r*(i==12?.46f:.34f),i==12?Ruby:Gold,.5f,12);
        }
        return new(){["Body"]=m};
    }
}

using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using V = Godot.Vector3;

// The hand of the person playing: a right hand built like everybody else's (HeroHands.cs), but in
// pieces, because the lender takes fingers. Every pose is a palm with the first length of each finger
// plus five finger ends that can go missing: four grips for thin to thick things, the hand just after
// letting go, and the hand laid flat on a desk.
public static partial class HeroHands
{
    /// <summary>Radius of what each grip closes round, in hand units.</summary>
    public static readonly float[] Grips={.022f,.044f,.070f,.098f};

    /// <summary>A fist round something `r` thick: the same finger lengths laid along a wider circle.</summary>
    static Bones Round(int s,float r)
    {
        float open=Max(0,r-.022f),ring=Max(.069f,r+.030f),over=Max(.088f,r+.034f); float[] length={.0895f,.066f,.052f},small={.93f,1,.96f,.80f}; var fixd=Closed(s);
        // Angles run from the back of the hand over the knuckles to the palm side.
        static float Step(float from,float to,float chord)=>Acos(Math.Clamp((from*from+to*to-chord*chord)/(2*from*to),-1,1));
        var fingers=new V[4][];
        for(int i=0;i<4;i++)
        {
            var a=fixd.Fingers[i]; float fan=(1.5f-i)*.10f*open; var root=a[0]+P(s*open,0,0); var knuckle=a[1]+P(s*open,fan,0); var row=new List<V>{root,knuckle};
            float far=new Vector2(knuckle.X,knuckle.Z).Length(),angle=Atan2(knuckle.Z,s*knuckle.X),y=knuckle.Y;
            for(int k=0;k<3;k++)
            {
                float next=ring*(k==2?.86f:1); angle+=Step(far,next,length[k]*small[i]); far=next; y+=(a[k+2].Y-a[k+1].Y)*.8f; row.Add(P(s*Cos(angle)*far,y,Sin(angle)*far));
            }
            fingers[i]=row.ToArray();
        }
        // The thumb comes round the other way, over the fingers when there is little to hold.
        var t=fixd.Thumb; if(open<=0) return new(fingers,t);
        var thumb=new List<V>{t[0]+P(s*open,0,0)}; float at=Atan2(-s*thumb[0].X,-thumb[0].Z),reach=new Vector2(thumb[0].X,thumb[0].Z).Length(); float[] bone={.066f,.064f,.056f},high={.070f,.074f,.064f};
        for(int k=0;k<3;k++){ at+=Step(reach,over,bone[k]); reach=over; thumb.Add(P(-s*Sin(at)*over,high[k],-Cos(at)*over)); }
        return new(fingers,thumb.ToArray());
    }

    static readonly Dictionary<string,Bones> poses=new();
    static Bones Pose(string name)
    {
        if(!poses.TryGetValue(name,out var b)) poses[name]=b=name switch{"Let"=>Loose(-1,.50f,1.45f),"Flat"=>Loose(-1,.07f,1.35f) with{Thumb=new[]{P(.002f,.036f,-.080f),P(.006f,.086f,-.038f),P(.012f,.128f,.004f),P(.012f,.160f,.046f)}},_=>Round(-1,Grips[name[^1]-'0'])};
        return b;
    }
    static V[] End(Bones b,int finger)=>finger<4?b.Fingers[finger][2..]:b.Thumb[2..];
    /// <summary>Where a finger comes off (0 index to 3 little finger, 4 thumb), which way its end points, and how thick it is.</summary>
    public static (V At,V Way,float Girth) Cut(string pose,int finger){ var e=End(Pose(pose),finger); return (e[0],(e[^1]-e[0]).Normalized(),(finger<4?Thick[finger]*.95f:.0255f)*Slim); }
    const float Slim=.93f;

    /// <summary>Skin of a real hand: tendons over the back, folds at the joints, red knuckles and tips.</summary>
    static Color Weathered(V p,V n,Color c,Bones b)
    {
        // The back of a right hand looks toward -X; between the tendons the skin sinks and darkens.
        float back=Smooth(.25f,.75f,-n.X)*Smooth(-.115f,-.085f,p.Z),near=1; int which=0; for(int i=0;i<4;i++){ V a=b.Fingers[i][0],k=b.Fingers[i][1]; float t=Math.Clamp((p-a).Dot(k-a)/(k-a).LengthSquared(),0,1); V o=p-a.Lerp(k,t); float d=new Vector2(0,o.Y).Length()+Max(0,p.Z-k.Z)*2; if(d<near){ near=d; which=i; } }
        if(back>0){ c=c.Lerp(new Color(c.R*1.20f,c.G*1.14f,c.B*1.08f),back*.55f*(1-Smooth(.002f,.0075f,near))); c=c.Lerp(new Color(c.R*.70f,c.G*.60f,c.B*.60f),back*.60f*Smooth(.010f,.019f,near)*Smooth(-.080f,-.030f,p.Z)*Smooth(.062f,.030f,p.Z)); }
        foreach(var f in b.Fingers.Append(b.Thumb)) for(int k=1;k<f.Length-1;k++)
        {
            V d=(f[k+1]-f[k-1]).Normalized(),o=p-f[k]; float along=o.Dot(d),off=(o-d*along).Length(); if(off>.034f) continue;
            float fold=Max(1-Smooth(.0008f,.0024f,Abs(along)),.7f*(1-Smooth(.0006f,.0020f,Abs(Abs(along)-.0058f)))); if(k==1) fold*=.25f;
            c=c.Lerp(new Color(c.R*.60f,c.G*.45f,c.B*.42f),.50f*fold); c=c.Lerp(new Color(c.R*1.10f,c.G*.86f,c.B*.80f),.35f*(1-Smooth(.006f,.020f,Abs(along))));
        }
        foreach(var f in b.Fingers.Append(b.Thumb)) c=c.Lerp(new Color(c.R*1.08f,c.G*.84f,c.B*.80f),.45f*(1-Smooth(.014f,.034f,p.DistanceTo(f[^1]))));
        return c;
    }

    public static Dictionary<string,Sculpt> Player()
    {
        var skin=new Sculpt.Mat(0xab7252,0,.16f); var nail=new Sculpt.Mat(0x9a7560,0,.12f); var parts=new Dictionary<string,Sculpt>();
        foreach(string name in new[]{"Grip0","Grip1","Grip2","Grip3","Let","Flat"})
        {
            var b=Pose(name); bool closed=name[0]=='G',cut=name=="Flat"; var under=Shade(b,1,Slim,nail,(n,c)=>c.Lerp(Hex(0x8a5a40),.28f*Smooth(.1f,-.7f,n.Y))); Func<V,V,Color,Color> shade=(p,n,c)=>Weathered(p,n,under(p,n,c),b);
            var all=b.Fingers.SelectMany(f=>f).Concat(b.Thumb).Append(P(0,0,-.18f)).ToList(); V lo=all.Aggregate((p,q)=>p.Min(q))-V.One*.05f,hi=all.Aggregate((p,q)=>p.Max(q))+V.One*.05f; lo.Z=-.18f;
            // On the desk the fingers come off along a clean cut.
            float Past(V p){ float d=-1; for(int i=0;i<5;i++){ var e=End(b,i); V w=(e[^1]-e[0]).Normalized(),o=p-e[0]; float along=o.Dot(w); if((o-w*along).Length()<.030f) d=Max(d,along); } return d; }
            var palm=parts[name]=new Sculpt(); float Whole(V p){ float d=Flesh(p,-1,b,Slim,closed,true); for(int i=0;i<4;i++) d=Min(d,Rod(p,b.Fingers[i][1].Lerp(b.Fingers[i][2],.5f),b.Fingers[i][2],Thick[i]*1.02f*Slim,Thick[i]*Slim)); return Min(d,Rod(p,b.Thumb[1].Lerp(b.Thumb[2],.5f),b.Thumb[2],.0275f*Slim,.0265f*Slim)); }
            palm.Clay(p=>cut?Max(Whole(p),Past(p)):Flesh(p,-1,b,Slim,closed,true),lo,hi,.0050f,skin,shade);
            for(int i=0;i<5;i++)
            {
                var j=End(b,i); float r=(i<4?Thick[i]:.0265f)*Slim; V w0=(j[^1]-j[0]).Normalized();
                Func<V,float> end=i<4?p=>Join(Rod(p,j[0],j[1],r,r*.91f),Rod(p,j[1],j[2],r*.91f,r*.78f),.005f):p=>Rod(p,j[0],j[1],r,r*.81f);
                if(!cut){ Tip(name+"_"+i,end,j); continue; }
                // On the desk each finger is whole, over its stump, until it is taken.
                Tip("Cut_"+i,p=>Max(end(p),-(p-j[0]).Dot(w0)),j); V k=i<4?b.Fingers[i][1].Lerp(j[0],.18f):b.Thumb[1].Lerp(j[0],.35f);
                Tip(name+"_"+i,p=>Join(Rod(p,k,j[0],r*1.055f,r*1.03f),i<4?Join(Rod(p,j[0],j[1],r*1.03f,r*.92f),Rod(p,j[1],j[2],r*.92f,r*.78f),.005f):Rod(p,j[0],j[1],r*1.03f,r*.81f),.005f),j.Prepend(k).ToArray());
                void Tip(string part,Func<V,float> field,V[] span)
                {
                    var tip=parts[part]=new Sculpt(); V a=span.Aggregate((p,q)=>p.Min(q))-V.One*.032f,c=span.Aggregate((p,q)=>p.Max(q))+V.One*.032f; tip.Clay(field,a,c,.0042f,skin,shade);
                    V d=(j[^1]-j[^2]).Normalized(),back=i==4?(closed?P(j[^1].X,.02f,j[^1].Z).Normalized():cut?P(-1,.25f,0):P(.45f,.9f,0)):closed?(j[^1]-j[^2]).Cross(Y)*(-1):P(-1,0,.25f); if(i<4 && closed){ V away=P(j[^1].X,0,j[^1].Z).Normalized(); if(back.Dot(away)<0) back=-back; }
                    V n=(back-d*back.Dot(d)).Normalized(); float w=r*(i==4?.81f:.80f); tip.Dome(j[^1]-d*w*.30f+n*r*(i==4?.70f:.69f),n+d*.10f,w*.72f,nail,.36f,14);
                }
            }
        }
        return parts;
    }
    /// <summary>The lender's grip: five long fingers and a thumb round a haft, knobbed joints, claws and pawned rings.</summary>
    public static void Clutch(Sculpt m,int s,Sculpt.Mat flesh,Sculpt.Mat claw,Sculpt.Mat band,Sculpt.Mat stone)
    {
        var b=Round(s,.026f); var j=new V[5][]; var t=b.Thumb;
        for(int i=0;i<5;i++){ float at=i*.75f; int k=Math.Min(2,(int)at); j[i]=Enumerable.Range(0,5).Select(q=>{ V p=b.Fingers[k][q].Lerp(b.Fingers[k+1][q],at-k); return P(p.X,p.Y*1.14f+.004f,p.Z); }).ToArray(); }
        float Digit(V p,V[] q)
        {
            float d=Join(Rod(p,q[1],q[2],.0165f,.0145f),Join(Rod(p,q[2],q[3],.0145f,.0125f),Rod(p,q[3],q[4],.0125f,.0098f),.004f),.004f);
            return Join(Join(d,Ball(p,q[1],V.One*.0215f),.006f),Min(Ball(p,q[2],V.One*.0190f),Ball(p,q[3],V.One*.0158f)),.006f);
        }
        float Hand(V p)
        {
            float d=1; foreach(var q in j) d=Join(d,Rod(p,q[0],q[1],.0225f,.0175f),.013f);
            d=Join(d,Ball(p,P(s*.004f,-.044f,-.068f),P(.032f,.040f,.046f)),.02f); d=Join(d,Ball(p,P(-s*.014f,.040f,-.064f),P(.031f,.038f,.044f)),.02f); d=Join(d,Rod(p,P(s*.012f,0,-.08f),P(s*.004f,0,-.24f),.037f,.034f),.03f);
            float all=d; foreach(var q in j) all=Min(all,Join(d,Digit(p,q),.007f));
            float thumb=Join(Join(Rod(p,t[0],t[1],.027f,.021f),Rod(p,t[1],t[2],.0190f,.0165f),.006f),Join(Rod(p,t[2],t[3],.0160f,.0115f),Min(Ball(p,t[1],V.One*.0240f),Ball(p,t[2],V.One*.0205f)),.006f),.005f);
            return Min(all,Join(d,thumb,.013f));
        }
        m.Clay(Hand,P(-.15f,-.13f,-.25f),P(.15f,.14f,.14f),.0052f,flesh,(p,n,c)=>
        {
            c=c.Lerp(Hex(0x5f4a48),.5f*Smooth(0,-.8f,n.Y)); float first=1,next=1; foreach(var q in j){ float d=Digit(p,q); if(d<first){ next=first; first=d; } else next=Min(next,d); }
            if(first<.012f) c=c.Lerp(Hex(0x33242a),.75f*(1-Smooth(.0005f,.008f,next-first)));
            foreach(var q in j.Append(t)) for(int k=1;k<q.Length-1;k++){ V o=P(q[k].X,0,q[k].Z).Normalized(); c=c.Lerp(Hex(0xc9a68a),.5f*(1-Smooth(.008f,.024f,p.DistanceTo(q[k]+o*.012f)))); }
            foreach(var q in j.Append(t)) c=c.Lerp(Hex(0x4e3c40),.5f*(1-Smooth(.006f,.024f,p.DistanceTo(q[^1])))); return c;
        });
        foreach(var q in j.Append(t)){ V d=(q[^1]-q[^2]).Normalized(),o=P(q[^1].X,0,q[^1].Z).Normalized(); m.Sweep(new[]{q[^1]-d*.006f+o*.003f,q[^1]+d*.018f+o*.007f,q[^1]+d*.046f+o*.001f},new[]{.0105f,.0090f,.001f},claw,7,.75f,o,6); }
        foreach(int i in new[]{1,3}){ V at=j[i][1].Lerp(j[i][2],.5f),d=(j[i][2]-j[i][1]).Normalized(),o=P(at.X,0,at.Z); o=(o-d*o.Dot(d)).Normalized(); m.Lathe(new[]{(-.0095f,.0165f),(-.0065f,.0208f),(.0065f,.0208f),(.0095f,.0165f)},band,18,at,new Basis(new Quaternion(Y,d))); m.Dome(at+o*.020f,o,.0125f,stone,.9f,12); }
    }
    /// <summary>Lays an open hand on a table: palm down, fingers along +Z, heel and finger tips touching Y=0.</summary>
    public static Transform3D Settle(Mesh hand,int s,float size)
    {
        V palm=P(-s,0,0); float tip=-1,heel=-1,low=-1; var points=(V[])hand.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex]; foreach(var v in points){ float d=v.Dot(palm); if(v.Z>.07f) tip=Max(tip,d); else if(v.Z>-.09f && v.Z<0) heel=Max(heel,d); }
        var flat=new Basis(Vector3.Right,-Atan2(tip-heel,.17f))*new Basis(P(0,s,0),P(-s,0,0),P(0,0,1)); foreach(var v in points) if(v.Z>-.10f) low=Max(low,-(flat*v).Y); return new(flat.Scaled(V.One*size),P(0,low*size,0));
    }
    /// <summary>The hands of the gambler next door, resting on the counter.</summary>
    /// <summary>The emperor's black gauntlets: two fists for whatever he holds, and a right hand with the forefinger out.</summary>
    public const float RegalSize=1.28f;
    public static Dictionary<string,Sculpt> Regal()
    {
        var glove=new Sculpt.Mat(0x1b181f,0,.2f,0,2); var steel=new Sculpt.Mat(0x3a3542,1,.55f,0,0,0,0x5a5464); var dark=new Sculpt.Mat(0x25212c,1,.5f); var gold=new Sculpt.Mat(0xc88f3a,1,.75f,0,0,0,0xf0bd5c); var ruby=new Sculpt.Mat(0xd01f1a,0,.9f,.5f);
        var parts=new Dictionary<string,Sculpt>();
        foreach(int s in new[]{-1,1}){ var m=parts[s<0?"R":"L"]=new Sculpt(); Skin(m,s,Closed(s),true,RegalSize,.96f,glove,null,null); Plates(m,s,Closed(s),RegalSize,steel,dark,gold); Ring(m,s,false,2,gold,ruby,RegalSize*1.12f); }
        // One finger raised, the rest shut, the thumb across them; that finger is gilded.
        var fist=Closed(-1); V k=fist.Fingers[0][1]; var row=(V[][])fist.Fingers.Clone(); row[0]=new[]{fist.Fingers[0][0],k,k+P(.004f,.003f,.074f),k+P(.006f,.005f,.130f),k+P(.006f,.006f,.178f)};
        var one=fist with{Fingers=row}; var p=parts["One"]=new Sculpt(); Skin(p,-1,one,true,RegalSize,.96f,glove,null,null); Plates(p,-1,one,RegalSize,steel,dark,gold);
        for(int i=1;i<4;i++)
        {
            V a=row[0][i]*RegalSize,c=row[0][i+1]*RegalSize,d=(c-a).Normalized(); float r=(Thick[0]+.0055f-.0022f*i)*RegalSize,len=a.DistanceTo(c);
            p.Lathe(new[]{(-len*.04f,r*.96f),(len*.02f,r*1.10f),(len*.16f,r*1.08f),(len*.20f,r*.99f),(len*.90f,r*.90f),(len*(i==3?1.22f:.97f),r*(i==3?.46f:.86f))},gold,20,a,new Basis(new Quaternion(Y,d)));
        }
        // A flared cuff closes the gap between glove and forearm.
        foreach(var m in parts.Values) m.Lathe(new[]{(-.030f,.050f),(-.024f,.056f),(.010f,.054f),(.052f,.066f),(.060f,.071f),(.064f,.067f),(.058f,.060f)}.Select(q=>(q.Item1*RegalSize,q.Item2*RegalSize)).ToArray(),steel,28,P(0,0,-.135f)*RegalSize,new Basis(new Quaternion(Y,Z)));
        p.Dome((row[0][2]+(row[0][3]-row[0][2])*.5f)*RegalSize+P(.032f,0,0)*RegalSize,P(1,0,0),.013f*RegalSize,ruby,.8f,12);
        return parts;
    }

    public static Dictionary<string,Sculpt> Rested()
    {
        var skin=new Sculpt.Mat(0x9c6a4c,0,.18f); var nail=new Sculpt.Mat(0x8c7462,0,.4f); var gold=new Sculpt.Mat(0xc8963c,.9f,.6f); var parts=new Dictionary<string,Sculpt>();
        foreach(int s in new[]{-1,1}){ var m=parts[s<0?"R":"L"]=new Sculpt(); Open(m,s,skin,nail,1,.94f,null,.55f,.85f); if(s<0)Ring(m,s,true,2,gold,new Sculpt.Mat(0x7a1f1c,0,.7f),1,.55f,.85f); }
        return parts;
    }
}

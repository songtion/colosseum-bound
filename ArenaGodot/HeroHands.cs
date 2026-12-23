using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using static Sculpt;
using V = Godot.Vector3;

// Hands. Right (s=-1) and left (s=1) are true mirror images: the back of the
// hand faces outward (s along X), the thumb sits at the blade end (+Y), the
// knuckles point ahead (+Z) and the wrist is behind (-Z). A fist closes round
// a haft that runs along Y; an open hand is for the side that holds nothing.
public static partial class HeroHands
{
    /// <summary>Joints of one hand: root, knuckle, middle joint, last joint and tip of each finger, index first; four for the thumb.</summary>
    sealed record Bones(V[][] Fingers,V[] Thumb);
    // Written as (outward, up, ahead).
    static V[] Row(int s,params (float o,float y,float z)[] p)=>p.Select(q=>P(q.o*s,q.y,q.z)).ToArray();

    static Bones Closed(int s)=>new(new[]
    {
        Row(s,(.020f,.034f,-.088f),(.060f,.064f,.036f),(-.018f,.067f,.079f),(-.062f,.062f,.030f),(-.046f,.056f,-.022f)),
        Row(s,(.026f,.012f,-.090f),(.065f,.022f,.046f),(-.017f,.022f,.086f),(-.065f,.020f,.032f),(-.048f,.016f,-.022f)),
        Row(s,(.025f,-.012f,-.088f),(.062f,-.021f,.041f),(-.017f,-.022f,.081f),(-.063f,-.022f,.028f),(-.046f,-.022f,-.022f)),
        Row(s,(.018f,-.034f,-.082f),(.053f,-.062f,.028f),(-.015f,-.063f,.067f),(-.056f,-.062f,.021f),(-.042f,-.058f,-.020f)),
    },Row(s,(-.004f,.036f,-.084f),(-.046f,.075f,-.046f),(-.090f,.062f,.006f),(-.080f,.030f,.060f)));

    /// <summary>A loose hand: `curl` bends every joint, `spread` fans the fingers.</summary>
    static Bones Loose(int s,float curl,float spread)
    {
        float[] y={.062f,.022f,-.020f,-.058f},z={.034f,.043f,.036f,.020f},len={.92f,1,.95f,.78f};
        var fingers=new V[4][];
        for(int i=0;i<4;i++)
        {
            var root=P(s*.012f,(1.5f-i)*.023f,-.090f); var knuckle=P(s*(.020f+.004f*(i is 1 or 2?1:0)),y[i],z[i]);
            float bend=curl*(.24f+.10f*i),fan=(1.5f-i)*.115f*spread; var at=knuckle; var list=new List<V>{root,knuckle};
            foreach(var(l,more) in new[]{(.060f,.42f),(.043f,.34f),(.034f,.20f)})
            {
                at+=P(-s*Sin(bend),Sin(fan)*Cos(bend),Cos(fan)*Cos(bend))*l*len[i]; list.Add(at); bend+=curl*(more+.05f*i);
            }
            fingers[i]=list.ToArray();
        }
        // The thumb swings away from the palm and comes back in at the tip.
        return new(fingers,Row(s,(-.002f,.036f,-.080f),(-.030f,.086f,-.036f),(-.050f,.112f+.012f*spread,.012f),(-.062f,.112f+.016f*spread,.056f)));
    }

    static readonly float[] Thick={.0235f,.0245f,.0235f,.0205f};
    static float Finger(V p,V[] j,float r)
        =>Join(Rod(p,j[1],j[2],r*1.06f,r*.98f),Join(Rod(p,j[2],j[3],r*.98f,r*.90f),Rod(p,j[3],j[4],r*.90f,r*.78f),.005f),.005f);
    static float Flesh(V p,int s,Bones b,float slim,bool closed,bool stump=false)
    {
        float hand=1;
        for(int i=0;i<4;i++) hand=Join(hand,Rod(p,b.Fingers[i][0],b.Fingers[i][1],.030f,.0255f*slim),.022f);
        // Heel of the hand, the pad under the thumb, and the wrist.
        hand=Join(hand,Ball(p,closed?P(s*.004f,-.042f,-.066f):P(-s*.004f,-.036f,-.042f),P(.036f,.042f,.050f)),.022f);
        hand=Join(hand,Ball(p,closed?P(-s*.018f,.040f,-.062f):P(-s*.008f,.042f,-.044f),P(.036f,.042f,.048f)),.022f);
        hand=Join(hand,Rod(p,P(s*.012f,0,-.080f),P(s*.004f,0,-.165f),.045f*slim,.043f*slim),.030f);
        float d=hand;
        for(int i=0;i<4;i++) d=Min(d,Join(hand,stump?Rod(p,b.Fingers[i][1],b.Fingers[i][2],Thick[i]*1.06f*slim,Thick[i]*.93f*slim):Finger(p,b.Fingers[i],Thick[i]*slim),.009f));
        var t=b.Thumb; float thumb=Join(Rod(p,t[0],t[1],.034f,.030f*slim),stump?Rod(p,t[1],t[2],.030f*slim,.0250f*slim):Join(Rod(p,t[1],t[2],.030f*slim,.0265f*slim),Rod(p,t[2],t[3],.0265f*slim,.0215f*slim),.006f),.010f);
        return Min(d,Join(hand,thumb,.016f));
    }

    /// <summary>`size` scales the whole hand; `paint` colours it from its normal; `nail` is left out for gloves.</summary>
    static void Skin(Sculpt m,int s,Bones b,bool closed,float size,float slim,Sculpt.Mat mat,Sculpt.Mat nail,Func<V,Color,Color> paint)
    {
        float r=closed?.13f:.155f;
        m.Clay(p=>size*Flesh(p/size,s,b,slim,closed),P(-r,closed?-.115f:-.12f,-.18f)*size,P(r,closed?.125f:.175f,closed?.13f:.215f)*size,.0058f*size,mat,Shade(b,size,slim,nail,paint));
        if(nail==null) return;
        void Nail(V[] j,float w,V back){ V a=j[^1],d=(a-j[^2]).Normalized(); V n=(back-d*back.Dot(d)).Normalized(); m.Dome((a-d*w*.02f+n*w*.72f)*size,n+d*.22f,w*.74f*size,nail,.50f,12); }
        Nail(b.Thumb,.0215f*slim,closed?P(-s*.75f,.35f,.55f):P(-s*.45f,.9f,0));
        if(!closed) for(int i=0;i<4;i++) Nail(b.Fingers[i],Thick[i]*slim*.8f,P(s,0,.25f));
    }
    static Func<V,V,Color,Color> Shade(Bones b,float size,float slim,Sculpt.Mat nail,Func<V,Color,Color> paint)=>(at,n,c)=>
        {
            V p=at/size; if(paint!=null) c=paint(n,c);
            // Dark where two fingers touch, a little worn over the knuckles.
            float first=1,next=1; for(int i=0;i<4;i++){ float d=Finger(p,b.Fingers[i],Thick[i]*slim); if(d<first){ next=first; first=d; } else next=Min(next,d); }
            if(first<.012f) c=c.Lerp(new Color(c.R*.42f,c.G*.32f,c.B*.34f),.75f*(1-Smooth(.0005f,.0085f,next-first)));
            foreach(var f in b.Fingers) foreach(int k in new[]{1,2}) c=c.Lerp(nail!=null?new Color(c.R*1.26f,c.G*1.06f,c.B*1.02f):c.Lightened(.22f),.42f*(1-Smooth(.012f,.034f,p.DistanceTo(f[k]+(f[k]-b.Fingers[1][0]*.2f).Normalized()*.012f))));
            return c;
        };

    /// <summary>Bare finger bones with knobbed joints.</summary>
    static void Bony(Sculpt m,int s,Bones b,float size,Sculpt.Mat mat)
    {
        V[] Big(V[] j)=>j.Select(p=>p*size).ToArray();
        for(int i=0;i<4;i++)
        {
            var j=Big(b.Fingers[i]);
            for(int k=0;k<4;k++)
            {
                V a=j[k],c=j[k+1],d=(c-a).Normalized(); float r=(k==0?.0125f:.0135f-.0018f*k)*size;
                m.Sweep(new[]{a,a+(c-a)*.2f,a+(c-a)*.5f,a+(c-a)*.8f,c},new[]{r*1.35f,r*.9f,r*.72f,r*.9f,k==3?r*.5f:r*1.35f},mat,7,1,null,8);
                if(k>0) m.Dome(a-d*.002f,(a-(j[k-1]+c)*.5f).Normalized(),r*1.5f,mat,.8f,8);
            }
        }
        var t=Big(b.Thumb);
        for(int k=0;k<3;k++){ V a=t[k],c=t[k+1]; float r=(.0155f-.002f*k)*size; m.Sweep(new[]{a,a+(c-a)*.25f,a+(c-a)*.5f,a+(c-a)*.8f,c},new[]{r*1.4f,r*.92f,r*.76f,r*.92f,k==2?r*.5f:r*1.4f},mat,7,1,null,8); }
        // Wrist bones.
        foreach(var(o,y,z,r) in new[]{(.012f,.026f,-.094f,.021f),(.018f,.0f,-.098f,.022f),(.012f,-.026f,-.092f,.02f),(.006f,.016f,-.120f,.022f),(.006f,-.016f,-.120f,.022f)})
            m.Dome(P(s*o,y,z)*size-X*s*r*.5f*size,X*s,r*size,mat,1.25f,9);
    }

    /// <summary>Rounded steel over a glove: a plate on the back of the hand and lames down each finger.</summary>
    static void Plates(Sculpt m,int s,Bones b,float size,Sculpt.Mat steel,Sculpt.Mat dark,Sculpt.Mat edge)
    {
        for(int i=0;i<4;i++) for(int k=1;k<4;k++)
        {
            V a=b.Fingers[i][k]*size,c=b.Fingers[i][k+1]*size,d=(c-a).Normalized(),mid=(a+c)*.5f; if(k==3 && i>0) continue;
            // Outward is away from the haft for a fist, away from the palm otherwise.
            V up=Y-d*Y.Dot(d); up=up.Normalized(); V o=up.Cross(d)*(up.Cross(d).Dot(mid)<0?-1:1); float r=(Thick[i]+.0045f)*size,len=a.DistanceTo(c);
            m.Shell((u,v)=>{ float t=(u-.5f)*2.5f; V q=a+d*(len*Mix(-.14f,.92f,v)); return q+(o*Cos(t)*(1+.10f*Sin(PI*v))+up*Sin(t)*.96f)*r*(1.10f-.12f*v); },11,6,.006f*size,k==2?dark:steel,mid-o*.05f,false,"v0",.007f*size,.004f*size,edge);
        }
        foreach(int i in new[]{0,1,2,3}){ V k=b.Fingers[i][1]*size,o=(k-P(0,k.Y,-.03f*size)).Normalized(); m.Dome(k+o*(Thick[i]+.006f)*size,o,.0165f*size,edge,.8f,12); }
        V Back(float u,float v)
        {
            float y=(u-.5f)*2,w=Mix(.052f,.088f,v),z=Mix(-.118f,.030f,v)-.018f*y*y*v; float o=Mix(.056f,.100f,v)+.010f*Sin(PI*v)-.034f*y*y;
            return P(s*o,y*w,z)*size;
        }
        m.Shell(Back,15,9,.009f*size,steel,V.Zero,false,"v1 u0 u1 v0",.013f*size,.007f*size,edge);
        var t2=b.Thumb;
        for(int k=1;k<3;k++)
        {
            V a=t2[k]*size,c=t2[k+1]*size,d=(c-a).Normalized(),n=P(-s*.8f,.5f,.2f); V o=(n-d*n.Dot(d)).Normalized(),up=d.Cross(o); float r=(k==1?.0335f:.0285f)*size,len=a.DistanceTo(c);
            m.Shell((u,v)=>{ float t=(u-.5f)*2.4f; V q=a+d*(len*Mix(-.1f,.86f,v)); return q+(o*Cos(t)+up*Sin(t))*r*(1.06f-.12f*v); },10,6,.006f*size,k==1?steel:dark,(a+c)*.5f-o*.05f,false,"v0",.008f*size,.004f*size,edge);
        }
    }

    /// <summary>A ring with a stone on the first joint of one finger.</summary>
    public static void Ring(Sculpt m,int s,bool open,int finger,Sculpt.Mat band,Sculpt.Mat stone,float size=1,float curl=1,float spread=1)
    {
        var j=(open?Loose(s,curl,spread):Closed(s)).Fingers[finger]; V a=j[1]*size,c=j[2]*size,d=(c-a).Normalized(),at=a.Lerp(c,.58f),up=(Y-d*d.Y).Normalized(),o=up.Cross(d); if(o.Dot(open?X*s:at)<0) o=-o;
        float r=(Thick[finger]+.0025f)*size; m.Ribbon(Enumerable.Range(0,20).Select(i=>{ float t=i*Tau/20; return at+(o*Cos(t)+up*Sin(t))*r; }).ToArray(),Enumerable.Range(0,20).Select(i=>{ float t=i*Tau/20; return o*Cos(t)+up*Sin(t); }).ToArray(),.011f*size,.006f*size,band,true);
        m.Dome(at+o*r,o,.011f*size,stone,.8f,10);
    }

    public static void Fist(Sculpt m,int s,Sculpt.Mat mat,Sculpt.Mat nail=null,float size=1,float slim=1,Func<V,Color,Color> paint=null)=>Skin(m,s,Closed(s),true,size,slim,mat,nail,paint);
    public static void Open(Sculpt m,int s,Sculpt.Mat mat,Sculpt.Mat nail=null,float size=1,float slim=1,Func<V,Color,Color> paint=null,float curl=1,float spread=1)=>Skin(m,s,Loose(s,curl,spread),false,size,slim,mat,nail,paint);
    public static void BoneFist(Sculpt m,int s,Sculpt.Mat mat,float size=1)=>Bony(m,s,Closed(s),size,mat);
    public static void BoneOpen(Sculpt m,int s,Sculpt.Mat mat,float size=1,float curl=1,float spread=1)=>Bony(m,s,Loose(s,curl,spread),size,mat);
    public static void Gauntlet(Sculpt m,int s,Sculpt.Mat steel,Sculpt.Mat dark,Sculpt.Mat edge,float size=1)=>Plates(m,s,Closed(s),size,steel,dark,edge);
}

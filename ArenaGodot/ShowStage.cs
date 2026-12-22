using Godot;
using System;
using System.Linq;
using V=Godot.Vector2;
using NV=System.Numerics.Vector2;

// Staging for the big moments: the opening, a kill, a passive going off, the announcer's
// plate and the close-up. All of it is drawing; no rule, timing or speed changes here.
public partial class Game
{
    static float OutBack(float t){ t=Math.Clamp(t,0,1)-1; return 1+2.2f*t*t*t+1.2f*t*t; }
    static float OutCubic(float t){ t=1-Math.Clamp(t,0,1); return 1-t*t*t; }
    void Words(string s,V at,int size,Color c,float zoom)
    {
        // Rounded sizes keep the glyphs crisp while the words settle into place.
        int z=Math.Max(8,(int)(size*zoom)); Text(s,at.X,at.Y,z,c,0,1500);
    }
    void Sparks(V at,int n,float t,float reach,Color hot,int seed)
    {
        for(int i=0;i<n;i++)
        {
            float a=(i*2.39996f+seed*.7f)%Mathf.Tau,v=.45f+.55f*((i*37+seed*13)%17)/17f,u=OutCubic(t)*reach*v; var d=new V(MathF.Cos(a),MathF.Sin(a)*.62f);
            var p=at+d*u+new V(0,60*t*t*v); float life=1-t; if(life<=0)continue;
            pen.DrawLine(p-d*(4+16*life*v),p,new Color(hot.Lerp(Red,t*.8f),life),1.2f+2.2f*life);
        }
    }

    // --show-shots, inside a play test, photographs each staged moment as it peaks.
    static readonly bool showShots=OS.GetCmdlineUserArgs().Contains("--show-shots"); int showShot;
    void ShootStage(bool now,string name){ if(showShots && now && proof!=null && showShot<24) SnapshotView($"stage-{showShot++:00}-{name}"); }

    // ---- opening ----
    const float OpeningSpan=.85f;
    void DrawOpening()
    {
        float t=1-(startTime-.25f)/(OpeningSpan-.25f),enter=OutBack(t*2.6f),gone=Math.Clamp((1-t)*5,0,1); float half=1600*OutCubic(t*2.4f)*.5f;
        UiSkin.Band(pen,new(800-half,200,half*2,160),new Color(.10f,.012f,.02f,.90f*gone));
        foreach(float y in new[]{212f,346f}) pen.DrawPolygon(new V[]{new(800-half,y),new(800,y-2.5f),new(800+half,y),new(800,y+2.5f)},new[]{new Color(Brass,0),new Color(Yellow,gone),new Color(Brass,0),new Color(Yellow,gone)});
        // Two blades of light cross behind the word.
        foreach(int q in new[]{-1,1})
        {
            float reach=420*OutCubic(t*3); var d=new V(q*.93f,-.36f); var n=new V(-d.Y,d.X)*7*(1-t); var o=new V(800,280);
            pen.DrawPolygon(new V[]{o-d*reach,o+n,o+d*reach,o-n},new[]{new Color(1,.8f,.4f,0),new Color(1,.93f,.7f,.8f*gone),new Color(1,.8f,.4f,0),new Color(1,.93f,.7f,.8f*gone)});
        }
        Sparks(new(800,280),34,t,430,Yellow,3);
        Words("개   전",new(800,280),74,new Color(Yellow,gone),1+.75f*(1-Math.Min(1,enter)));
        if(t<.12f)pen.DrawRect(new(0,68,1600,480),new Color(1,.9f,.7f,.34f*(1-t/.12f)));
    }

    // ---- kills ----
    float fallAge=9; NV fallAt; Color fallTint; int fallSeed;
    void KillStage(Fighter f,Fighter g)
    {
        bool mine=g==run.Pick,ours=f==run.Pick && f!=g; fallAge=0;fallAt=g.Pos;fallSeed++; fallTint=mine?Red:ours?Yellow:new Color("f2dcc0");
        Jolt(mine?.12f:ours?.09f:.05f);
    }
    void DrawFall()
    {
        const float span=.75f; if(fallAge>=span || phase!=Phase.Fight)return;
        float t=fallAge/span,k=1-t;
        // A shock runs over the stone from under the body.
        for(int ring=0;ring<2;ring++)
        {
            float r=(.5f+3.1f*OutCubic(t*(1-.22f*ring))),w=(9-4*ring)*k; const int n=44; var pts=new V[n+1];
            for(int i=0;i<=n;i++) pts[i]=Ground(fallAt+new NV(MathF.Cos(i*Mathf.Tau/n),MathF.Sin(i*Mathf.Tau/n))*r);
            if(w>.4f)pen.DrawPolyline(pts,new Color(fallTint,.75f*k*k),w,true);
        }
        var at=Screen(fallAt,.9f); Sparks(at,18,t,130,fallTint,fallSeed);
        if(t<.34f)
        {
            // One clean cut of light through the falling fighter.
            float u=t/.34f,l=150*OutCubic(u*2.2f); var d=new V(fallSeed%2==0?.9f:-.9f,-.44f); var n=new V(-d.Y,d.X)*9*(1-u);
            pen.DrawPolygon(new V[]{at-d*l,at+n,at+d*l,at-n},new[]{new Color(fallTint,0),new Color(1,.97f,.88f,1-u),new Color(fallTint,0),new Color(1,.97f,.88f,1-u)});
        }
        if(fallTint==Red || fallTint==Yellow)EdgeGlow(fallTint,.42f*k*k);
    }
    /// <summary>Light or blood creeping in from the borders of the arena view.</summary>
    void EdgeGlow(Color c,float a)
    {
        if(a<=.004f)return; var on=new Color(c,a);var off=new Color(c,0); const float w=170,h=96,y0=0,y1=548;
        void Quad(V p,V q,V r,V s)=>pen.DrawPolygon(new[]{p,q,r,s},new[]{on,on,off,off});
        Quad(new(0,y0),new(0,y1),new(w,y1),new(w,y0));Quad(new(1600,y0),new(1600,y1),new(1600-w,y1),new(1600-w,y0));
        Quad(new(0,y0),new(1600,y0),new(1600,h),new(0,h));Quad(new(0,y1),new(1600,y1),new(1600,y1-h),new(0,y1-h));
    }

    // ---- a passive goes off ----
    void DrawUltimate()
    {
        var f=ultimatum; float age=1.64f-ultTime,enter=OutBack(age*4.2f),leave=Math.Clamp(ultTime*4,0,1); bool mine=run.Bets.Contains(f); var hue=mine?Yellow:Red;
        // The plate slides in on a slanted ribbon and leaves the same way.
        float shift=(1-Math.Min(1,enter))*-260+(1-leave)*260,alpha=Math.Min(1,age*7)*leave; float cx=800+shift; const float y=103,h=27;
        pen.DrawColoredPolygon(new V[]{new(cx-250,y-h-4),new(cx+282,y-h-4),new(cx+250,y+h+4),new(cx-282,y+h+4)},new Color(hue,.85f*alpha));
        pen.DrawPolygon(new V[]{new(cx-250,y-h),new(cx+277,y-h),new(cx+247,y+h),new(cx-277,y+h)},new[]{new Color("5a1210",alpha),new Color("1c0708",alpha),new Color("120506",alpha),new Color("3a0b0c",alpha)});
        float shine=(age*1.7f)%1.6f; if(shine<1){ float x=cx-250+500*shine; pen.DrawColoredPolygon(new V[]{new(x,y-h),new(x+26,y-h),new(x-4,y+h),new(x-30,y+h)},new Color(1,.9f,.7f,.16f*alpha)); }
        Text(f.Name,cx-14,y-13,17,new Color(hue,alpha),0,440);Text(f.Ultimate,cx-14,y+10,26,new Color(White,alpha),0,470);
    }

    void DrawUltimateBurst()
    {
        if(phase!=Phase.Fight || ultTime<=0 || ultimatum==null)return;
        var f=ultimatum; float age=1.64f-ultTime; var hue=run.Bets.Contains(f)?Yellow:Red;
        if(age<.62f)
        {
            float t=age/.62f; V p=actors[f.Kind].Base-new V(0,55);
            pen.DrawArc(p,40+250*OutCubic(t),0,Mathf.Tau,60,new Color(hue,(1-t)*.8f),7*(1-t)+1,true);
            for(int i=0;i<18 && t<.93f;i++) // thinner slivers cannot be filled
            {
                float a=i*Mathf.Tau/18+f.Kind; var d=new V(MathF.Cos(a),MathF.Sin(a)); float r0=60+190*OutCubic(t),r1=r0+(i%2==0?95:50)*(1-t); var n=new V(-d.Y,d.X)*(4*(1-t));
                pen.DrawPolygon(new V[]{p+d*r0-n,p+d*r1,p+d*r0+n},new[]{new Color(1,.95f,.8f,.8f*(1-t)),new Color(hue,0),new Color(1,.95f,.8f,.8f*(1-t))});
            }
        }
    }

    // ---- announcer ----
    string callShown; float callBorn;
    void DrawCall()
    {
        if(!ShowingCall){callShown=null;return;}
        if(callShown!=callText){callShown=callText;callBorn=now;}
        float fade=Math.Min(1,callTime*3),age=now-callBorn,open=OutCubic(age*5.5f); var box=CallPlate(); float w=(box.Size.X*.5f+70)*open,x=box.GetCenter().X,y=box.GetCenter().Y;
        pen.DrawPolygon(new V[]{new(x-w,y-19),new(x,y-19),new(x+w,y-19),new(x+w,y+19),new(x,y+19),new(x-w,y+19)},
            new[]{new Color(.05f,.02f,.025f,0),new Color(.05f,.02f,.025f,.94f*fade),new Color(.05f,.02f,.025f,0),new Color(.05f,.02f,.025f,0),new Color(.05f,.02f,.025f,.94f*fade),new Color(.05f,.02f,.025f,0)});
        foreach(int q in new[]{-1,1}) pen.DrawPolygon(new V[]{new(x-w,y+19*q),new(x,y+19*q-1.4f),new(x+w,y+19*q),new(x,y+19*q+1.4f)},new[]{new Color(callTint,0),new Color(callTint,.9f*fade),new Color(callTint,0),new Color(callTint,.9f*fade)});
        float pop=callRank>=2?1+.28f*(1-OutCubic(age*4)):1; Words(callText,new(x,y),box.Size.X>=930?18:20,new Color(callTint,fade*Math.Min(1,age*9)),pop);
    }

    // ---- close-up ----
    void DrawCloseBars()
    {
        float env=CloseEnv; if(env<=0)return;
        float h=34*env; pen.DrawRect(new(0,0,1600,68*0+h),new Color(0,0,0,.94f));pen.DrawRect(new(0,548-h,1600,h),new Color(0,0,0,.94f));
        pen.DrawRect(new(0,h,1600,1.5f),new Color(Brass,.7f*env));pen.DrawRect(new(0,548-h-1.5f,1600,1.5f),new Color(Brass,.7f*env));
        bool lost=closeOn==run.Pick; EdgeGlow(lost?new Color("3a0004"):new Color("180a04"),.75f*env);
    }
}

using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    V lastMouse;
    Vector3 closePoint;
    float idleTime;
    Fighter lookTarget;

    void ResetGaze()
    {
        ResetSpotlight();
        lastMouse=mouse;idleTime=0;
        SetView();
    }

    void SetView()
    {
        // The seat never moves on its own or with the mouse. The lens only
        // goes in for a highlight: money earned, the pick kills, or the pick dies.
        cam.Fov=29.7f;
        cam.Position=new(0,11f,29.7f);
        var view=new Vector3(0,-2.025f,0);
        // Center the subject in the visible upper viewport instead of
        // behind the betting cabinet. Use the actual FOV to compensate pitch.
        Vector3 Sight(Vector3 subject)
        {
            float distance=new V(subject.X-cam.Position.X,subject.Z-cam.Position.Z).Length();
            float angle=Mathf.Atan2(cam.Position.Y-subject.Y,distance);
            angle+=Mathf.Atan(97f/450*Mathf.Tan(Mathf.DegToRad(cam.Fov*.5f)));
            return new Vector3(subject.X,cam.Position.Y-distance*Mathf.Tan(angle),subject.Z);
        }
        // Payments slow the fight but leave the lens where it is.
        float close=CloseEnv;
        if(close>0)
        {
            cam.Fov=Mathf.Lerp(cam.Fov,Math.Min(cam.Fov,15.5f),close);
            view=view.Lerp(Sight(closePoint),close);
        }
        cam.LookAt(view);
    }

    void MoveGaze(float dt)
    {
        // Only tracks whether the pointer moved lately, for the name brackets.
        if(phase!=Phase.Fight || mouse.DistanceSquaredTo(lastMouse)>2.25f)
        {
            idleTime=0;lastMouse=mouse;
        }
        else idleTime+=dt;
        if(closeOn!=null && CloseEnv>0)
        {
            var to=Pos(closeOn.Pos,1);
            if(closeWith!=null)to=to.Lerp(Pos(closeWith.Pos,1),.5f);
            closePoint=closePoint.Lerp(to,1-Mathf.Exp(-dt*10));
        }
        SetView();
    }

    void DrawGaze()
    {
        if(phase!=Phase.Fight || idleTime>.65f || paused || aim>=0 || help || startTime>.25f ||
           mouse.Y<=74 || mouse.Y>=Shelf-16)return;
        if(lookTarget==null)return;
        var a=actors[lookTarget.Kind];
        var tint=Mark(lookTarget);
        V center=a.Base.Lerp(a.Top,.47f);
        float half=Math.Max(32,(a.Base.Y-a.Top.Y)*.34f);
        foreach(int i in new[]{-1,1})
        foreach(int j in new[]{-1,1})
        {
            V v=center+new V(i*half,j*half*1.12f);
            var corner=new V[]{v-new V(i*12,0),v,v-new V(0,j*12)};
            pen.DrawPolyline(corner,Ink,4);
            pen.DrawPolyline(corner,tint,2);
        }
        if(!run.Bets.Contains(lookTarget))
            Text(lookTarget.Name,center.X,Math.Max(85,a.Top.Y-32),18,tint);
    }
}

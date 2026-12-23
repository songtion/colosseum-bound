using Godot;
using static System.MathF;
using V=Godot.Vector3;

// The price of an advance: the patron's own hand on the desk, and the
// lender's cleaver through one finger. Sampled in absolute seconds like the
// execution, so a skip or a slow frame lands on the same picture.
public partial class Cellar
{
    public const float CutHit=2.15f, CutPay=3.25f, CutDone=3.9f;
    const float DeskTop=LedgerTop, HandSize=2.3f, HandTurn=.42f, BladeSize=.6f;
    SponsorHand pledge;

    public void FingerCut(Camera3D camera,float t,int fingers)
    {
        if(cleaver==null)ForgeCleaver();
        if(pledge==null)
        {
            AddChild(pledge=new SponsorHand{Name="Pledge"});
            pledge.LayOnDesk();
        }
        float E(float a,float b)=>Mathf.SmoothStep(a,b,t);
        int k=System.Math.Clamp(fingers,1,5)-1;
        bool cut=t>=CutHit;
        pledge.SetMissing(cut?k+1:k);
        pledge.Sever(k,cut?t-CutHit:-1);

        // Fingers forward and a little left, the arm coming in from the near right.
        V fw=P(-Sin(HandTurn),0,-Cos(HandTurn)), side=P(-Cos(HandTurn),0,Sin(HandTurn));
        V Map(V v)=>fw*SponsorHand.Fwd.Dot(v)+V.Down*SponsorHand.Palm.Dot(v)+side*SponsorHand.Thumbward.Dot(v);
        Basis turn=new(Map(V.Right),Map(V.Up),Map(V.Back));
        V rest=P(.07f,DeskTop+HandSize*SponsorHand.DeskPlane,-3.33f)-(fw*-.09f+side*-.03f)*HandSize;
        V arm=Map(P(194,-144,105).Normalized());
        float gone=1-E(0,.8f)+E(3.3f,3.85f);
        float flinch=Max(t-CutHit,0);
        V shake=arm*(.035f*Exp(-flinch*5)*Sin(flinch*30))*(cut?1:0);
        pledge.Transform=new(turn.Scaled(V.One*HandSize),rest+arm*(.6f*gone)+V.Up*(.05f*Sin(PI*Min(1,gone)))+shake);
        pledge.Visible=t>0 && t<CutDone;

        // The blade comes in over the desk from his side, clear of his belly, and reaches no farther
        // than the finger it takes.
        V at=pledge.Transform*pledge.CutPoint(k);
        V edge=P(-Cos(.24f),0,-Sin(.24f));
        Basis flat=new(V.Down,edge,V.Down.Cross(edge));
        V strike=at+edge*(.035f-1.142f*BladeSize)+V.Up*(.285f-(at.Y-DeskTop));
        V high=strike+P(.12f,.30f,-.04f), below=P(.72f,.74f,-4.5f);
        float reach=E(1f,1.35f), lift=E(1.35f,1.9f), swing=E(1.97f,CutHit);
        swing*=swing;
        float raise=E(2.95f,3.3f), stow=E(3.3f,3.65f), home=E(3.65f,CutDone);
        V grip=wrists[1].Lerp(below,reach).Lerp(high,lift).Lerp(strike,swing)
            .Lerp(high,raise).Lerp(below,stow).Lerp(wrists[1],home);
        // Up and over the back of the chest, not through it.
        grip+=V.Up*(.32f*(Sin(PI*reach)*(1-lift)+Sin(PI*home)));
        float angle=Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(1.9f,.75f,lift),-.1f,swing),1.9f,raise);
        Basis blade=new Basis(flat.Z,angle)*flat;
        hands[1].Visible=t<1.35f || t>3.65f;
        cleaver.Visible=!hands[1].Visible;
        cleaver.Transform=At(blade.Scaled(V.One*BladeSize),wrists[0],grip);

        float lean=swing*(1-raise);
        V pivot=P(0,1,-4.71f);
        keeper.Transform=eyes.Transform=At(new Basis(X,.05f*lean),pivot,pivot+P(0,-.03f,.12f)*lean);
        float busy=reach*(1-home);
        V shoulder=keeper.Transform*shoulders[1];
        V hold=cleaver.Visible?Grasp(1,blade.Scaled(V.One*BladeSize),grip,shoulder+P(.3f,.1f,.1f)):grip;
        V elbow=elbows[1].Lerp(shoulder.Lerp(hold,.5f)+P(.30f,.10f,.04f),busy);
        uppers[1].Transform=Limb(shoulders[1],elbows[1],shoulder,elbow);
        lowers[1].Transform=Limb(elbows[1],wrists[1],elbow,hold);
        hands[1].Position=grip-wrists[1];

        // Look down at the hand, then back up at him.
        float look=E(.05f,.85f)*(1-E(3.35f,CutDone));
        float jolt=Sin(flinch*37)*Exp(-flinch*6)*(cut?1:0);
        V eye=camera.GlobalPosition.Lerp(ToGlobal(P(.10f,2.02f,-2.66f)),look);
        eye.Y+=.04f*jolt;
        camera.GlobalPosition=eye;
        camera.Fov=Mathf.Lerp(camera.Fov,60,look);
        camera.LookAt(ToGlobal(P(0,1.64f,-4.6f).Lerp(P(.03f,1.2f,-3.50f),look)));
        camera.RotateObjectLocal(Z,.05f*jolt);
    }
}

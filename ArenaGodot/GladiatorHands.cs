using Godot;
using System;
using System.Linq;
using static System.MathF;
using V=Godot.Vector3;

// Hands of the sculpted fighters. The fist bones follow the weapon, so the hand
// itself hangs under them and turns with the forearm: palm toward the body,
// thumb toward the blade, wrist bent no further than a wrist goes.
public partial class Gladiator
{
    MeshInstance3D[] hands;
    readonly Mesh[] openHands=new Mesh[2],fists=new Mesh[2];
    readonly bool[] bareHand=new bool[2];
    bool cuffed;
    // From the middle of the fist back to the wrist joint, and how far a haft may lean in the grip.
    const float Heel=.085f*Palm,Lean=.75f;

    /// <summary>Shows closed fists, or the loose hands of someone who holds nothing.</summary>
    void HandShapes(bool rightOpen,bool leftOpen)
    {
        for(int k=0;k<2;k++)
        {
            bareHand[k]=(k==0?rightOpen:leftOpen) && openHands[k]!=null;
            hands[k].Mesh=bareHand[k]?openHands[k]:fists[k];
        }
    }

    /// <summary>The elbow between two bones of different length.</summary>
    static V Elbow(V a,V b,V pole,float upper,float lower)
    {
        V delta=b-a; float d=Math.Clamp(delta.Length(),Abs(upper-lower)+.002f,upper+lower); V axis=delta.Normalized(),bend=pole-axis*axis.Dot(pole);
        if(bend.LengthSquared()<.0001f) bend=axis.Cross(V.Right);
        float along=(d*d+upper*upper-lower*lower)/(2*d); return a+axis*along+bend.Normalized()*Sqrt(Max(.0004f,upper*upper-along*along));
    }
    /// <summary>A hand carried straight on the forearm f with the palm toward the body.</summary>
    static Basis Carried(int side,V f,Basis body)
    {
        V outward=body.X*side,inner=body.Z*f.Dot(outward)-outward; inner=(inner-f*f.Dot(inner)).Normalized();
        V x=inner*-side; return new Basis(x,f.Cross(x),f);
    }
    /// <summary>Turns that hand until the haft lies in it, then lets the wrist relax.</summary>
    static Basis Closed(Basis rest,V haft)
    {
        V from=rest.Y,f=rest.Z; float dot=Math.Clamp(from.Dot(haft),-1,1);
        V axis=from.Cross(haft); if(axis.LengthSquared()<1e-5f) axis=f;
        var hand=new Basis(axis.Normalized(),Acos(dot))*rest;
        float bent=Acos(Math.Clamp(hand.Z.Dot(f),-1,1)),ease=bent<.3f?0:Lean*(1-Exp((.3f-bent)/Lean)); V back=hand.Z.Cross(f);
        return ease>0 && back.LengthSquared()>1e-6f?new Basis(back.Normalized(),ease)*hand:hand;
    }
    /// <summary>Places one arm and its hand round a haft (or with nothing in it). Returns how the weapon
    /// ends up: where a pose asks for more than a wrist can bend, the weapon gives way instead.</summary>
    Basis Grasp(int side,V at,Basis haft,V shoulder,V pole,Basis body,bool fixedHaft=false)
    {
        int k=side<0?0:1,arm=Arm+k*SideStride,fist=Fist+k*SideStride;
        if(painted==null){ Set(fist,at,haft); Limb(arm,shoulder,at,pole,.381f); return haft; }
        // A fist never sinks into its own shoulder.
        V from=at-shoulder; if(from.Length()<.31f && !fixedHaft) at=shoulder+from.Normalized()*.31f;
        const float Bone=.381f,Most=1.05f; V elbow=Elbow(shoulder,at,pole,Bone,Bone+Heel),f=(at-elbow).Normalized(),end=at; Basis hand=haft;
        for(int pass=0;pass<3;pass++)
        {
            var rest=Carried(side,f,body);
            hand=bareHand[k]?rest*Roll(-side*(kind==7?.95f:-.45f))*Yaw(-side*(kind==7?-.35f:.18f)):Closed(rest,haft.Y.Normalized());
            // The elbow keeps to the side it bent to at first, so a folded arm never flips over.
            end=at-hand.Z*Heel; elbow=Elbow(shoulder,end,elbow-(shoulder+end)*.5f,Bone,Bone); f=(f+(end-elbow).Normalized()).Normalized();
        }
        f=(end-elbow).Normalized(); float bent=Acos(Math.Clamp(hand.Z.Dot(f),-1,1)); V back=hand.Z.Cross(f);
        if(bent>Most && back.LengthSquared()>1e-6f)
        {
            var give=new Basis(back.Normalized(),bent-Most); hand=give*hand; if(!fixedHaft && !bareHand[k]) haft=give*haft;
            end=at-hand.Z*Heel; elbow=Elbow(shoulder,end,elbow-(shoulder+end)*.5f,Bone,Bone);
        }
        Set(fist,at,haft); hands[k].Basis=haft.Orthonormalized().Inverse()*hand; if(cuffed) extras[k].Basis=hands[k].Basis*Basis.FromScale(V.One*(Arms/Palm));
        Limb(arm,shoulder,end,elbow-(shoulder+end)*.5f,Bone); return haft;
    }

    /// <summary>For photographs: seconds the current move lasts.</summary>
    public float ClipLength=>clip.Length==0?1:length;
    public float ClipStrike=>clip.Length==0?0:strike;

    /// <summary>For checks: how far each wrist is bent and the palm turned from the body, in degrees.</summary>
    public (float bend,float roll)[] WristStrain()=>Enumerable.Range(0,2).Select(k=>
    {
        int side=k*2-1; var hand=(bones[Fist+k*SideStride].Transform.Basis*hands[k].Basis).Orthonormalized();
        V f=-bones[Forearm+k*SideStride].Transform.Basis.Y.Normalized(); var rest=Carried(side,f,bones[Chest].Transform.Basis.Orthonormalized());
        float bend=Mathf.RadToDeg(Acos(Math.Clamp(hand.Z.Dot(f),-1,1))); V flat=hand.X-f*f.Dot(hand.X);
        return (bend,flat.LengthSquared()<.05f?0:Mathf.RadToDeg(Acos(Math.Clamp(flat.Normalized().Dot(rest.X),-1,1))));
    }).ToArray();
}

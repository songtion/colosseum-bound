using Godot;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=Godot.Vector3;
using Part=Gladiator.MeshPart;

// The player's hand itself: a sculpted right hand (HeroGrip.cs) that changes its grip with the
// thickness of the gift, opens when it lets go, lies flat on a desk, and can lose its fingers.
public partial class SponsorHand
{
    // Rig size of one hand unit: in the air, and spread out on a desk.
    const float InAir=.56f, OnDesk=.70f, Yaw=.74f;
    static readonly V Back=P(194,-144,105).Normalized();
    Node3D fist;
    MeshInstance3D palm,arm;
    readonly MeshInstance3D[] tips=new MeshInstance3D[5];
    string pose;
    int missing=-1;

    void BuildHand()
    {
        var skin=HeroModels.Finish(); skin.SetShaderParameter("drawn",HeroModels.Drawn);
        AddChild(fist=new Node3D{Name="Hand"});
        MeshInstance3D Flesh(string name){ var m=new MeshInstance3D{Name=name,MaterialOverride=skin,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off}; fist.AddChild(m); return m; }
        palm=Flesh("Palm"); for(int i=0;i<5;i++) tips[i]=Flesh("Finger"+i);
        arm=Piece("Arm",Arm()); arm.MaterialOverride=skin;
        Take("Grip1");
    }
    void Take(string name)
    {
        if(pose==name) return; pose=name; var parts=HeroModels.Parts("hand-player");
        palm.Mesh=parts.GetValueOrDefault(name); for(int i=0;i<5;i++) tips[i].Mesh=parts.GetValueOrDefault(name+"_"+i);
    }
    /// <summary>Puts the hand at a point and brings the forearm to its wrist.</summary>
    void Place(Basis hand,V at,float unit,V from)
    {
        fist.Transform=new(hand.Scaled(V.One*unit),at); V heel=-hand.Z,way=(heel*.25f+from*.75f).Normalized(),axis=Back.Cross(way);
        var turn=axis.Length()<.001f?Basis.Identity:new Basis(axis.Normalized(),Back.AngleTo(way)); arm.Transform=new(turn.Scaled(V.One*(unit/InAir)),at+heel*(.150f*unit));
    }

    // ---- holding ----------------------------------------------------------
    // Where on its own axis each gift is held (in its own units), and how thick it is there. Things
    // without an entry are measured at the height of the hand.
    readonly System.Collections.Generic.Dictionary<int,int> grips=new();
    static (float At,V Off) Hold(int item)=>item switch
    {
        1 or 3 or 4 or 5=>(-.250f,V.Zero),
        2=>(-.02f,new(-.012f,0,-.088f)),
        _=>(-.19f,V.Zero)
    };
    int Grip(int item,float at,float scale)
    {
        if(grips.TryGetValue(item,out int g)) return g;
        var points=(V[])items[item].SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex]; float half=.06f*InAir/scale; var far=new float[12];
        foreach(var p in points) if(Abs(p.Y-at)<half){ int k=(int)((Atan2(p.Z,p.X)/Tau+1)*12)%12; far[k]=Max(far[k],new Vector2(p.X,p.Z).Length()); }
        float r=far.Where(x=>x>0).OrderBy(x=>x).DefaultIfEmpty(.05f).ToArray() is var o?o[o.Length/2]*scale/InAir:0;
        g=0; for(int i=1;i<HeroHands.Grips.Length;i++) if(Abs(HeroHands.Grips[i]-r)<Abs(HeroHands.Grips[g]-r)) g=i;
        return grips[item]=g;
    }
    void Clasp(int item,float spread,float toss)
    {
        var(at,off)=Hold(item); if(item==2) grips[item]=0; bool open=toss>0;
        Take(open?"Let":"Grip"+Grip(item,at,held.Scale.X)); var tilt=Basis.FromEuler(held.Rotation);
        // Once the gift is gone the wrist follows through: palm turning down, fingers pointing after it.
        var hand=tilt*new Basis(V.Up,Yaw)*new Basis(-V.Right,V.Up,-V.Back);
        if(open)
        {
            V ahead=new V(-.42f,.42f-1.0f*Max(0,toss-.35f),-.82f).Normalized(),down=new V(-.12f,-.90f,-.30f); down=(down-ahead*down.Dot(ahead)).Normalized();
            hand=new Basis(hand.Orthonormalized().GetRotationQuaternion().Slerp(new Basis(down,ahead.Cross(down),ahead).GetRotationQuaternion(),spread));
        }
        Place(hand.Orthonormalized(),held.Position+tilt*(new V(0,at*held.Scale.X,0)+off),InAir,new V(.66f,-.58f,.48f).Normalized());
    }

    // Fingers the lender took, little finger first: only the first length is left.
    static readonly int[] CutOrder={3,2,1,0,4};
    public void SetMissing(int n)
    {
        if(n==missing) return; missing=n;
        for(int k=0;k<5;k++){ int i=CutOrder[k]; tips[i].Visible=k>=n; if(wounds!=null) wounds[i].Visible=k<n; }
    }

    static ArrayMesh Arm()
    {
        var p=new Part(); V C(float x)=>Back*x*.001f; V side=Back.Cross(V.Up).Normalized(),front=side.Cross(Back);
        // Wrist, linen binding, iron shackle, then the coat sleeve.
        Bar(p,C(-6),C(66),24,29,0xb47a58,28);
        Bar(p,C(16),C(46),31,34,Cloth,28); Bar(p,C(15),C(20),32,33,Fray,28); Bar(p,C(29),C(32),33.5f,34,Fray,28); Bar(p,C(42),C(47),35,35,Fray,28);
        Bar(p,C(56),C(98),38,42,Steel,28);
        for(int i=0;i<2;i++){ float v=54+i*38; Bar(p,C(v),C(v+9),42+3.5f*i,42+3.5f*i,Black,28); Bar(p,C(v+2.5f),C(v+6),43+3.5f*i,43+3.5f*i,Bronze,28); }
        for(int i=0;i<8;i++){ V n=side*Cos(i*Tau/8)+front*Sin(i*Tau/8); Bar(p,C(77)+n*.038f,C(77)+n*.045f,5,4,Bronze,8); }
        V anchor=C(74)-front*.043f+side*.006f; Ball(p,anchor,11,9,9,Black);
        for(int i=0;i<4;i++)
        {
            V center=anchor+P(-2*i,-14-22*i,1.5f*i),w=(i%2==0?V.Right:P(590,0,807))*.0095f; V Link(float a)=>center+V.Up*(.016f*Cos(a))+w*Sin(a);
            for(int j=0;j<10;j++) Bar(p,Link(j*Tau/10),Link((j+1)*Tau/10),3.6f,3.6f,i==0?Rust:Steel,6);
        }
        Bar(p,C(100),C(126),42,45,0x4a3426,28); Bar(p,C(100),C(105),45,46,Fray,28);
        Bar(p,C(118),C(330),43,54,0x2f241d,28); Bar(p,C(300),C(860),53,92,0x2f241d,28);
        Bar(p,C(196),C(216),49.5f,50.5f,Leather,28); p.Box(C(206)-front*.050f,P(20,17,10),Bronze);
        return p.Bake();
    }

    // ---- on the desk ------------------------------------------------------
    // Laid palm down. Fwd runs along the fingers, Palm points into the wood and Thumbward at the
    // index side, all in rig space.
    public static readonly V Fwd=new(-.783f,0,-.622f), Palm=new(-.622f,0,.783f), Thumbward=V.Up;
    public const float DeskPlane=.006f;
    MeshInstance3D[] wounds;
    MeshInstance3D pool;
    readonly MeshInstance3D[] drops=new MeshInstance3D[7];
    Node3D cutPart;
    int cutFinger=-1;
    static float Girth(int i)=>HeroHands.Cut("Flat",i).Girth*OnDesk;
    V Joint(int i)=>fist.Transform*HeroHands.Cut("Flat",i).At;
    V Way(int i){ V w=fist.Basis*HeroHands.Cut("Flat",i).Way; return (w-Palm*w.Dot(Palm)).Normalized(); }
    public void LayOnDesk()
    {
        Visible=true; held.Visible=false; Take("Flat");
        // Tipped forward a little so that the heel and the finger pads both touch the wood.
        const float dip=.13f; var hand=new Basis(Palm*Cos(dip)-Fwd*Sin(dip),Thumbward,Fwd*Cos(dip)+Palm*Sin(dip)); float low=float.MinValue;
        foreach(var m in tips.Append(palm)) if(m.Mesh!=null) foreach(var v in (V[])m.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex]) if(v.Z>-.10f) low=Max(low,(hand*v).Dot(Palm)*OnDesk);
        Place(hand,Thumbward*-.03f+Palm*(DeskPlane-low),OnDesk,Back);
        wounds=new MeshInstance3D[5];
        for(int i=0;i<5;i++)
        {
            // A flat cut across the finger: raw flesh with the bone showing.
            var cap=new Part(); float r=Girth(i)*1000; Ball(cap,V.Zero,r*.92f,r*.20f,r*.92f,0x7a0f0c); Ball(cap,P(0,r*.12f,0),r*.44f,r*.18f,r*.44f,0xc9b48e); Ball(cap,P(0,r*.24f,0),r*.20f,r*.09f,r*.20f,0x6a1d17);
            wounds[i]=Piece($"Wound{i}",cap.Bake()); wounds[i].Transform=new(Upon((fist.Basis*HeroHands.Cut("Flat",i).Way).Normalized()),Joint(i)); wounds[i].Visible=false;
        }
        var blood=new Part(); Ball(blood,V.Zero,1000,1000,1000,0x8c0d0b); var drop=blood.Bake();
        pool=Piece("Pool",drop); pool.Visible=false;
        for(int n=0;n<drops.Length;n++){ drops[n]=Piece($"Drop{n}",drop); drops[n].Visible=false; }
    }
    static Basis Upon(V y){ V x=y.Cross(Palm).Normalized(); return new(x,y,x.Cross(y)); }
    public V CutPoint(int k)=>Joint(CutOrder[System.Math.Clamp(k,0,4)]);
    // The taken finger leaves the hand: a hop, a skid and a spin on the wood.
    public void Sever(int k,float s)
    {
        int i=CutOrder[System.Math.Clamp(k,0,4)]; V up=-Palm,flat=Way(i),pivot=Joint(i); float r=Girth(i);
        if(cutPart==null || cutFinger!=i)
        {
            cutPart?.QueueFree(); AddChild(cutPart=new Node3D{Name="Forfeit"}); cutFinger=i;
            cutPart.AddChild(new MeshInstance3D{Mesh=HeroModels.Parts("hand-player").GetValueOrDefault("Cut_"+i),MaterialOverride=palm.MaterialOverride,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Transform=new(fist.Basis,-(fist.Basis*HeroHands.Cut("Flat",i).At))});
            cutPart.AddChild(new MeshInstance3D{Mesh=wounds[i].Mesh,MaterialOverride=finish,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,Transform=new(Upon(-(fist.Basis*HeroHands.Cut("Flat",i).Way).Normalized()),V.Zero)});
        }
        bool on=s>=0; cutPart.Visible=pool.Visible=on; foreach(var d in drops) d.Visible=on; if(!on) return;
        float height=DeskPlane-Palm.Dot(pivot),go=1-Exp(-5*s),settle=Min(1,s*5),hop=.035f*Sin(PI*Min(1,s/.3f));
        V pos=pivot+flat*(.11f*go)-Thumbward*(.035f*go)+Palm*((height-r)*settle)+up*hop;
        cutPart.Transform=new Transform3D(new Basis(up,2.3f*go),pos);
        // Blood wells under the stump and spatters ahead of it.
        V Floor(V p)=>p+Palm*(DeskPlane-Palm.Dot(p))+up*.0012f;
        float grow=1-Exp(-2.2f*s);
        pool.Transform=new Transform3D(new Basis(Fwd*(.006f+.05f*grow),up*.0012f,-Thumbward*(.005f+.036f*grow)),Floor(pivot+flat*.012f));
        for(int n=0;n<drops.Length;n++)
        {
            float rise=.5f+.13f*(n%3),fall=6,land=(rise+Sqrt(rise*rise+2*fall*height))/fall,u=Min(s,land),size=.005f+.0015f*(n%3);
            V p=pivot+(flat*(.22f+.07f*(n%4))+Thumbward*((n-3)*.07f))*u+up*(rise*u-.5f*fall*u*u);
            drops[n].Transform=s>=land?new Transform3D(new Basis(Fwd*size*2.4f,up*.001f,-Thumbward*size*1.8f),Floor(p)):new Transform3D(Basis.Identity.Scaled(V.One*size),p);
        }
    }
}

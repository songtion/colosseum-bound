using Godot;
using static System.MathF;
using V=Godot.Vector3;
using Part=Gladiator.MeshPart;

// The camera owns this rig. The forearm, knuckles and held object use the
// same worn-metal shader as the fighters, including in-flight miniatures.
public partial class SponsorHand : Node3D
{
    const uint Skin=0xb47554, Light=0xc48d67, Shadow=0x865039, Nail=0xc49f7f,
        Cloth=0xb29973, Fray=0x71533e, Leather=0x42271c,
        Steel=0x02535358, Black=0x02292321, Rust=0x02714933, Bronze=0x02ae7137,
        Brass=0x02efb965, Edge=0x02ccc2ad, Red=0x850b0c, Fire=0x01f8400b;
    ArrayMesh[] items;
    readonly MeshInstance3D[,] joints=new MeshInstance3D[5,3];
    readonly V[,] closed=new V[5,4];
    ShaderMaterial finish;
    MeshInstance3D held;
    float clock;
    int equipped=-1;
    // Copy this before starting the follow-through for a seamless launch.
    public Transform3D GripTransform => held?.GlobalTransform ?? GlobalTransform;
    public V GripPoint => GripTransform.Origin;

    static V P(float x,float y,float z)=>new V(x,y,z)*.001f;
    static void Bar(Part p,V a,V b,float start,float end,uint c,int sides=8)
        =>p.Tube(a,b,start*.001f,end*.001f,c,sides);
    static void Ball(Part p,V a,float x,float y,float z,uint c)
        =>p.Orb(a,P(x,y,z),c,9,5);
    MeshInstance3D Piece(string name,ArrayMesh mesh)
    {
        var node=new MeshInstance3D{Name=name,Mesh=mesh,MaterialOverride=finish,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        AddChild(node);
        return node;
    }

    public override void _Ready()
    {
        Visible=false;
        PrepareItems();
        Piece("Arm",Arm());
        Fingers();
        held=Piece("Offering",items[0]);
    }

    void PrepareItems()
    {
        if(finish!=null)return;
        finish=new ShaderMaterial{Shader=GD.Load<Shader>("res://ActorArt/BlackIron.gdshader")};
        items=Catalogue();
    }

    public Node3D MakeProjectile(int item)
    {
        PrepareItems();
        return new MeshInstance3D { Mesh=items[item], MaterialOverride=finish,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
    }

    public void ShowItem(int item,float charge,float toss,float dt,float fov)
    {
        if(items==null || (uint)item>=items.Length){Visible=false;equipped=-1;return;}
        Visible=true;
        clock+=dt;
        if(equipped!=item)
        {
            held.Mesh=items[item];
            equipped=item;
        }
        held.Visible=toss<=0;
        float spread=Min(1,toss*5.8f);
        float thrust=Sin(PI*Min(1,toss*1.19f)), drop=Max(0,(toss-.47f)/.53f);
        float pull=charge*(1-spread);
        float x=1132+72*pull-125*thrust+4*Sin(clock*1.84f);
        float y=428+17*pull-66*thrust+250*drop*drop+3*Sin(clock*3.4f);
        float depth=.54f-.073f*pull+.20f*thrust;
        float px=depth*Tan(Mathf.DegToRad(fov*.5f))/450;
        Position=new V((x-800)*px,(450-y)*px,-depth);
        Scale=V.One*(1000*px*(1+.10f*pull-.19f*thrust));
        Rotation=new V(.12f*pull-.42f*thrust,.16f*pull,.17f-.25f*pull+.14f*thrust+.022f*Sin(clock*2));
        bool blade=item is 1 or 3 or 4 or 5;
        float height=item switch {0=>.035f,1=>.063f,2=>.060f,_=>blade?.063f:.045f};
        held.Position=new V(-.015f,height,item==2?-.022f:0);
        held.Scale=V.One*(item switch {0=>.233f,1=>.333f,2=>.261f,_=>blade?.32f:.24f});
        held.Rotation=new V(-.08f,item==2?-.32f:-.13f,blade?.21f:.012f);
        PoseDigits(spread,blade?.53f:item is 2 or 9 or 10?.8f:1);
    }

    static ArrayMesh Arm()
    {
        var p=new Part();
        V hand=P(62,-37,14), wrist=P(111,-79,49), elbow=P(305,-223,154);
        V along=(elbow-wrist).Normalized();
        V C(float x)=>wrist+along*x*.001f;
        Bar(p,wrist,elbow,48,93,Leather,11);
        Bar(p,C(56),elbow,72,111,0x332823,10);
        Bar(p,C(49),C(75),74,82,Fray,11);
        Bar(p,C(47),C(59),73,79,Cloth,10);
        Bar(p,C(-35),C(21),49,55,Cloth,10);
        Bar(p,C(-25),C(-21),50,52,Fray,10);
        // Cast-iron shackle with rolled lips, rivets and a hanging chain.
        Bar(p,C(-10),C(45),62,67,Steel,12);
        for(int i=0;i<2;i++)
        {
            float v=i*47-12;
            Bar(p,C(v),C(v+10),66+5*i,66+5*i,Black,12);
            Bar(p,C(v+2),C(v+5),67+5*i,67+5*i,Bronze,12);
        }
        V side=along.Cross(V.Up).Normalized(), front=side.Cross(along);
        for(int i=0;i<9;i++)
        {
            V n=side*Cos(i*Tau/9)+front*Sin(i*Tau/9);
            Bar(p,C(18)+n*.058f,C(18)+n*.069f,7,6,Bronze,6);
        }
        V anchor=C(12)+side*.067f;
        Ball(p,anchor,16,12,12,Black);
        for(int i=0;i<3;i++)
        {
            V center=anchor+P(-4*i,-17-29*i,2*i);
            V w=(i%2==0 ? V.Right : P(590,0,807))*.013f;
            V Link(float a)=>center+V.Up*(.022f*Cos(a))+w*Sin(a);
            for(int j=0;j<8;j++)Bar(p,Link(j*Tau/8),Link((j+1)*Tau/8),5,5,i==0?Rust:Steel,6);
        }
        // Fleshy heel of the palm, binding and raised tendons.
        Bar(p,hand,wrist,48,43,Skin,10);
        Ball(p,P(47,-30,-4),49,57,37,Skin);
        Ball(p,P(57,-42,17),46,39,37,Shadow);
        Ball(p,P(66,-25,22),33,41,28,Skin);
        Bar(p,C(-52),C(-37),47,51,Cloth,10);
        Bar(p,C(-48),C(-44),49,50,Fray,10);
        for(int i=0;i<3;i++)
            Bar(p,P(94,-49-i*5,39+i*3),P(59,-5-i*11,42+i*4),2,4,Light,5);
        Bar(p,P(65,1,39),P(81,-19,44),1,2,0x69251b,4);
        return p.Bake();
    }

    // Fingers the lender took, pinky first: only the first knuckle is left.
    int missing=-1;
    public void SetMissing(int n)
    {
        if(n==missing)return;
        missing=n;
        int[] order={3,2,1,0,4};
        for(int k=0;k<5;k++)
        {
            bool gone=k<n;
            int i=order[k];
            joints[i,1].Visible=joints[i,2].Visible=!gone;
            if(wounds!=null)wounds[i].Visible=gone;
        }
    }

    // Laid palm down on the lender's desk. Fwd runs along the fingers, Palm
    // points into the wood and Thumbward at the index side, all in rig space.
    public static readonly V Fwd=new(-.783f,0,-.622f), Palm=new(-.622f,0,.783f), Thumbward=V.Up;
    public const float DeskPlane=.006f;
    static readonly int[] CutOrder={3,2,1,0,4};
    MeshInstance3D[] wounds;
    MeshInstance3D pool;
    readonly MeshInstance3D[] drops=new MeshInstance3D[7];
    readonly V[] flatWay=new V[5];
    Node3D cutPart;
    int cutFinger=-1;
    const float Stretch=1.35f;
    static float Girth(int i)=>(i==4?17:i==3?10:12)*.001f;
    public void LayOnDesk()
    {
        Visible=true;
        held.Visible=false;
        var sleeve=new Part();
        V wrist=P(111,-79,49), elbow=P(305,-223,154), along=(elbow-wrist).Normalized();
        Bar(sleeve,elbow-along*.03f,elbow+along*.8f,100,104,0x332823,10);
        Piece("Reach",sleeve.Bake());
        wounds=new MeshInstance3D[5];
        V up=-Palm;
        for(int i=0;i<5;i++)
        {
            V a=i==4?P(71,22,36):closed[i,0];
            float r=Girth(i);
            float splay=i switch {0=>.16f,1=>.04f,2=>-.07f,3=>-.2f,_=>.95f};
            V flat=(Fwd*Cos(splay)+Thumbward*Sin(splay)).Normalized();
            flatWay[i]=flat;
            float l0=closed[i,0].DistanceTo(closed[i,1])*Stretch, l1=closed[i,1].DistanceTo(closed[i,2])*Stretch;
            float height=DeskPlane-Palm.Dot(a);
            float tilt=Asin(Mathf.Clamp((height-r)/(l0+l1),0,.8f));
            for(int j=0;j<3;j++)
            {
                V axis=j<2?(flat*Cos(tilt)+Palm*Sin(tilt)).Normalized():flat;
                V x=axis.Cross(up).Normalized();
                joints[i,j].Transform=new Transform3D(new Basis(x,axis*Stretch,x.Cross(axis)),a);
                a+=axis*closed[i,j].DistanceTo(closed[i,j+1])*Stretch;
            }
            var cap=new Part();
            Ball(cap,V.Zero,r*1040,r*1040,r*1040,0x7a0f0c);
            wounds[i]=Piece($"Wound{i}",cap.Bake());
            wounds[i].Position=joints[i,1].Position;
            wounds[i].Scale=new V(1,1,1)*.92f;
            wounds[i].Visible=false;
        }
        var blood=new Part();
        Ball(blood,V.Zero,1000,1000,1000,0x8c0d0b);
        var drop=blood.Bake();
        pool=Piece("Pool",drop);
        pool.Visible=false;
        for(int n=0;n<drops.Length;n++){drops[n]=Piece($"Drop{n}",drop);drops[n].Visible=false;}
    }
    public V CutPoint(int k)=>joints[CutOrder[System.Math.Clamp(k,0,4)],1].Position;
    // The taken finger leaves the hand: a hop, a skid and a spin on the wood.
    public void Sever(int k,float s)
    {
        int i=CutOrder[System.Math.Clamp(k,0,4)];
        V up=-Palm, flat=flatWay[i];
        float r=Girth(i);
        if(cutPart==null || cutFinger!=i)
        {
            cutPart?.QueueFree();
            AddChild(cutPart=new Node3D{Name="Forfeit"});
            cutFinger=i;
            V x=flat.Cross(up).Normalized();
            var lie=new Basis(x,flat*Stretch,x.Cross(flat));
            float l1=closed[i,1].DistanceTo(closed[i,2])*Stretch;
            for(int j=1;j<3;j++)
                cutPart.AddChild(new MeshInstance3D{Mesh=joints[i,j].Mesh,MaterialOverride=finish,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
                    Transform=new Transform3D(lie,j==1?V.Zero:flat*l1)});
            cutPart.AddChild(new MeshInstance3D{Mesh=wounds[i].Mesh,MaterialOverride=finish,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        bool on=s>=0;
        cutPart.Visible=pool.Visible=on;
        foreach(var d in drops)d.Visible=on;
        if(!on)return;
        V pivot=joints[i,1].Position;
        float height=DeskPlane-Palm.Dot(pivot);
        float go=1-Exp(-5*s), settle=Min(1,s*5);
        float hop=.035f*Sin(PI*Min(1,s/.3f));
        V pos=pivot+flat*(.11f*go)-Thumbward*(.035f*go)+Palm*((height-r)*settle)+up*hop;
        cutPart.Transform=new Transform3D(new Basis(up,2.3f*go),pos);
        // Blood wells under the stump and spatters ahead of it.
        V Floor(V p)=>p+Palm*(DeskPlane-Palm.Dot(p))+up*.0012f;
        float grow=1-Exp(-2.2f*s);
        pool.Transform=new Transform3D(new Basis(Fwd*(.006f+.06f*grow),up*.0012f,-Thumbward*(.005f+.042f*grow)),Floor(pivot+flat*.012f));
        for(int n=0;n<drops.Length;n++)
        {
            float rise=.5f+.13f*(n%3), fall=6;
            float land=(rise+Sqrt(rise*rise+2*fall*height))/fall;
            float u=Min(s,land);
            V p=pivot+(flat*(.22f+.07f*(n%4))+Thumbward*((n-3)*.07f))*u+up*(rise*u-.5f*fall*u*u);
            bool wet=s>=land;
            float size=.005f+.0015f*(n%3);
            drops[n].Transform=wet
                ? new Transform3D(new Basis(Fwd*size*2.4f,up*.001f,-Thumbward*size*1.8f),Floor(p))
                : new Transform3D(Basis.Identity.Scaled(V.One*size),p);
        }
    }
    void Fingers()
    {
        for(int i=0;i<4;i++)
        {
            float y=10-i*21, shorten=Max(0,i-1)*5;
            closed[i,0]=P(55+i*3,y-9,-6);
            closed[i,1]=P(25+shorten,y+3,-53+shorten);
            closed[i,2]=P(-21+shorten*2,y+2,-51+shorten);
            closed[i,3]=P(-48+shorten*2,y-3,-16+shorten);
        }
        closed[4,0]=P(75,-48,26);
        closed[4,1]=P(48,-17,47);
        closed[4,2]=P(16,0,53);
        closed[4,3]=P(-22,3,46);
        for(int i=0;i<5;i++)
        for(int j=0;j<3;j++)
        {
            var p=new Part();
            float r=(i==4?17:i==3?10:12)-j*.81f;
            float length=closed[i,j].DistanceTo(closed[i,j+1])*1000;
            Bar(p,V.Zero,P(0,length,0),r,r*.89f,Skin);
            Ball(p,V.Zero,r*1.06f,r*.95f,r,Light);
            Ball(p,P(0,length,0),r*.86f,r*.78f,r*.86f,Skin);
            if(j==2)
            {
                Ball(p,P(0,length*.77f,r*.84f),r*.71f,r*.85f,r*.205f,Nail);
                Bar(p,P(-r*.54f,length*.99f,r*.91f),P(r*.53f,length*.99f,r*.91f),1.5f,1.2f,Fray,4);
            }
            if(i==2&&j==1 || i==0&&j==0 || i==4&&j==1)
            {
                Bar(p,P(0,5,0),P(0,length-4,0),r*1.05f,r*1.08f,Cloth);
                Bar(p,P(0,9,0),P(0,13,0),r*1.09f,r*1.12f,Fray);
            }
            else Bar(p,P(0,2,0),P(0,5,0),r*1.03f,r*.99f,Shadow);
            joints[i,j]=Piece($"Digit{i}_{j}",p.Bake());
        }
    }

    void PoseDigits(float open,float grip)
    {
        for(int i=0;i<5;i++)
        {
            V a=closed[i,0];
            for(int j=0;j<3;j++)
            {
                V delta=closed[i,j+1]-closed[i,j];
                V extended=i==4?P(-84,59,28):P(-68,50-i*27,-54-j*6);
                V rest=delta.Normalized();
                if(i!=4 && j==0)rest=new V(rest.X-(1-grip),rest.Y,rest.Z*grip).Normalized();
                if(i!=4 && j==1)rest=new V(rest.X,rest.Y,rest.Z+(1-grip)).Normalized();
                V axis=rest.Lerp(extended.Normalized(),open).Normalized();
                V face=i==4?V.Back:V.Left;
                V x=axis.Cross(face).Normalized();
                if(x.IsZeroApprox()) x=V.Up;
                joints[i,j].Transform=new Transform3D(new Basis(x,axis,x.Cross(axis)),a);
                a+=axis*delta.Length();
            }
        }
    }

    static ArrayMesh Potion()
    {
        var p=new Part();
        Ball(p,P(0,-96,0),229,238,229,Red);
        Bar(p,P(0,-325,0),P(0,-286,0),98,143,Bronze,10);
        Bar(p,P(0,-97,0),P(0,43,0),229,193,0xc7261c,10);
        Bar(p,P(0,56,0),P(0,157,0),169,77,0x6e1916,10);
        Bar(p,P(0,134,0),P(0,265,0),93,95,0x653e31,10);
        Bar(p,P(0,140,0),P(0,181,0),108,105,Bronze,10);
        Bar(p,P(0,223,0),P(0,262,0),115,115,Brass,10);
        Bar(p,P(0,256,0),P(0,343,0),76,92,Fray,9);
        Bar(p,P(0,-133,0),P(0,-78,0),236,236,Rust,12);
        Bar(p,P(0,-81,212),P(0,-81,243),126,118,Brass,10);
        Bar(p,P(0,-81,242),P(0,-81,251),102,102,Red,10);
        p.Box(P(0,-81,254),P(126,43,14),0x01ffe5ae);
        p.Box(P(0,-81,254),P(43,126,14),0x01ffe5ae);
        Bar(p,P(-123,55,121),P(-169,-33,147),16,8,0x01ffae7b);
        return p.Bake();
    }

    static ArrayMesh Sword()
    {
        var p=new Part();
        Bar(p,P(0,-313,0),P(0,-79,0),44,44,Leather,9);
        for(int i=0;i<6;i++) Bar(p,P(0,-306+33*i,0),P(0,-293+33*i,0),46,46,Rust,9);
        Ball(p,P(0,-301,0),51,39,50,Brass);
        V tip=P(0,340,0);
        foreach(int s in new[]{-1,1})
        {
            V root=P(s*66,-66,0), edge=P(55*s,208,0);
            foreach(int z in new[]{-1,1})
            {
                V a=P(0,-68,z*32), b=P(0,213,z*20);
                p.Quad(root,edge,b,a,s==1?0x02973016u:0x02f46818u);
                p.Tri(b,edge,tip,Fire);
            }
            Bar(p,root,edge,8,8,0x01ffcc45,5);
            Bar(p,edge,tip,8,0,0x01ffcc45,5);
            Bar(p,P(0,-81,0),P(s*119,-85,0),34,22,Bronze);
            Bar(p,P(s*119,-85,0),P(s*153,-32,0),25,0,Brass);
            for(int i=0;i<3;i++)
            {
                float y=-21+i*83;
                V tongue=P(s*(94+11*(i%2)),y+33,0);
                p.Tri(P(s*41,y,0),tongue,P(s*68,y+101,0),Fire);
            }
        }
        Bar(p,P(0,-39,35),P(0,243,19),9,3,0x01ffcd4a,5);
        Ball(p,P(0,-79,19),53,51,34,Brass);
        Ball(p,P(0,-78,44),34,33,19,Fire);
        return p.Bake();
    }

    static ArrayMesh Shield()
    {
        var p=new Part();
        V[] outline={P(0,340,0),P(237,238,-40),P(219,-88,-40),P(129,-228,-22),
            P(0,-340,0),P(-129,-228,-22),P(-219,-88,-40),P(-237,238,-40)};
        for(int i=0;i<outline.Length;i++)
        {
            V a=outline[i], b=outline[(i+1)%outline.Length];
            p.Tri(a,b,P(0,0,54),i%2==0?0x02445766u:0x02384856u);
            p.Tri(a,b,P(0,0,-64),Leather);
            Bar(p,a,b,21,21,Edge,6);
            Bar(p,a*.86f+P(0,0,16),b*.86f+P(0,0,16),9,9,Bronze,6);
            Ball(p,a+P(0,0,9),26,26,22,Brass);
        }
        Bar(p,P(0,-282,30),P(0,297,39),12,19,Edge,5);
        Bar(p,P(-198,29,18),P(198,29,18),19,19,Brass,6);
        Bar(p,P(0,30,30),P(0,30,74),119,100,Brass,10);
        Bar(p,P(0,30,73),P(0,30,114),83,51,Steel,10);
        Ball(p,P(0,30,110),28,28,26,Edge);
        return p.Bake();
    }
}

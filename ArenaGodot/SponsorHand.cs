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
        BuildHand();
        held=Piece("Offering",items[0]);
    }

    void PrepareItems()
    {
        if(finish!=null)return;
        finish=Gladiator.PartFinish();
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
        Rotation=new V(.12f*pull+.10f*thrust,.16f*pull-.38f*thrust,.17f-.25f*pull-.16f*thrust+.022f*Sin(clock*2));
        bool blade=item is 1 or 3 or 4 or 5;
        float height=item switch {0=>.035f,1=>.063f,2=>.060f,_=>blade?.063f:.045f};
        held.Position=new V(-.015f,height,item==2?-.022f:0);
        held.Scale=V.One*(item switch {0=>.233f,1=>.333f,2=>.261f,_=>blade?.32f:.24f});
        held.Rotation=new V(-.08f,item==2?-.32f:-.13f,blade?.21f:.012f);
        Clasp(item,spread,toss);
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

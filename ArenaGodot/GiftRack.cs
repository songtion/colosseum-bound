using Godot;
using System;
using V=Godot.Vector2;
using W=Godot.Vector3;

/// <summary>The sponsor's goods standing in front of the seat, at the lower right of the arena.
/// They are real models on small stands: grab one and drag it onto the stone to throw it.</summary>
public partial class GiftRack : Node3D
{
    const float Depth=.95f;
    sealed class Place { public Node3D Root; public MeshInstance3D Good, Stand; public int Item=-1; public float Lift, Turn; }
    readonly Place[] places=new Place[Run.MaxItemSlots];
    readonly SponsorHand hand;
    public GiftRack(SponsorHand hand){ this.hand=hand; }
    public GiftRack(){}

    static ArrayMesh Stand()
    {
        var p=new Gladiator.MeshPart();
        const uint wood=0x4a2c1c, iron=0x02292321, bronze=0x02ae7137;
        p.Tube(new(0,-.030f,0),new(0,-.006f,0),.040f,.046f,wood,16);
        p.Tube(new(0,-.010f,0),new(0,0,0),.049f,.049f,bronze,16);
        p.Tube(new(0,-.001f,0),new(0,.002f,0),.042f,.042f,0x7a1418,16);
        p.Tube(new(0,-.040f,0),new(0,-.029f,0),.045f,.042f,iron,16);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.Tau/8;
            var n=new W(MathF.Cos(a),0,MathF.Sin(a));
            p.Orb(n*.0495f+W.Up*-.005f,new(.0045f,.0045f,.0045f),0x02efb965,8,5);
        }
        return p.Bake();
    }

    /// <summary>Puts a good on stand i, whose hit box is `box` on the 1600×900 screen; item -1 clears it.</summary>
    public void Set(int i,int item,Rect2 box,bool hot,bool chosen,float fov,float clock,float dt)
    {
        var q=places[i];
        if(item<0){ if(q!=null) q.Root.Visible=false; return; }
        if(q==null)
        {
            q=places[i]=new Place{Root=new Node3D()}; AddChild(q.Root);
            q.Root.AddChild(q.Stand=new MeshInstance3D{Mesh=Stand(),MaterialOverride=Gladiator.PartFinish(),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        if(q.Item!=item)
        {
            q.Good?.QueueFree(); q.Item=item;
            q.Root.AddChild(q.Good=(MeshInstance3D)hand.MakeProjectile(item));
        }
        q.Root.Visible=true;
        float want=chosen?1:hot?.7f:0;
        q.Lift+=(want-q.Lift)*(1-MathF.Exp(-14*dt));
        q.Turn=chosen||hot?q.Turn+dt*1.6f:Mathf.LerpAngle(q.Turn,0,1-MathF.Exp(-6*dt));
        // One unit of the root is a thousand screen pixels, as for the hand.
        float px=Depth*MathF.Tan(Mathf.DegToRad(fov*.5f))/450;
        var c=box.GetCenter();
        q.Root.Position=new W((c.X-800)*px,(450-(box.End.Y-30))*px,-Depth);
        q.Root.Scale=W.One*(1000*px);
        q.Root.Rotation=new W(.36f,0,0);
        var b=q.Good.Mesh.GetAabb();
        float fit=Math.Min(.086f/Math.Max(.01f,b.Size.Y),.108f/Math.Max(.01f,Math.Max(b.Size.X,b.Size.Z)));
        var turn=new Basis(W.Up,-.35f+q.Turn);
        var mid=b.GetCenter();
        q.Good.Transform=new Transform3D(turn.Scaled(W.One*fit),turn*(new W(-mid.X,-b.Position.Y,-mid.Z)*fit)+W.Up*(.003f+q.Lift*(.010f+.003f*MathF.Sin(clock*3))));
    }
}

public partial class Game
{
    GiftRack rack;
    /// <summary>Holds what belongs to the viewer, and rides along when a blow shakes the lens.</summary>
    Node3D viewModel;
    /// <summary>Hit box of a good on its stand: two at the lower right, any more climb the right edge.</summary>
    static Rect2 GiftBox(int i)
    {
        var c=i==0?new V(1383,476):new V(1529,476-(i-1)*128);
        return new Rect2(c.X-62,c.Y-66,124,122);
    }
    bool OverGift(V at)
    {
        for(int i=0;i<HotSlots;i++) if(QuickItem(i)>=0 && SupplyBtn(i).HasPoint(at)) return true;
        return false;
    }
    bool GiftChosen(int item)=>phase==Phase.Betting?queuedSupply==item:aim==item || quickGift && run.FirstGift==item;
    void TickRack(float dt)
    {
        bool live=QuickBar && arena.Visible && !title && !loanNote && !RoyalIntro;
        rack.Visible=live;
        if(!live)return;
        for(int i=0;i<Run.MaxItemSlots;i++)
        {
            int item=i<HotSlots?QuickItem(i):-1;
            // The last one of its kind leaves the stand while it is in the hand.
            if(item>=0 && aim==item && run.Inventory[item]<2)item=-1;
            rack.Set(i,item,GiftBox(i),item>=0 && !charging && GiftBox(i).HasPoint(mouse),item>=0 && GiftChosen(item) && aim!=item,cam.Fov,now,dt);
        }
    }

    void DrawGifts()
    {
        int hot=-1;
        for(int i=0;i<HotSlots;i++)
        {
            int item=QuickItem(i);
            if(item<0 || aim==item && run.Inventory[item]<2)continue;
            var r=GiftBox(i);
            bool chosen=GiftChosen(item), blocked=!run.CanThrow || item==22 && match.Royal==3;
            if(r.HasPoint(mouse) && !charging)hot=item;
            var key=new V(r.Position.X+20,r.End.Y-20);
            pen.DrawCircle(key,14,new Color(Ink,.85f));
            pen.DrawArc(key,14,0,Mathf.Tau,28,blocked?Red:chosen?Cyan:Brass,2,true);
            Text((i+1)+"",key.X,key.Y,18,blocked?Red:chosen?Cyan:White);
            if(run.Inventory[item]>1)Text("×"+run.Inventory[item],r.End.X-8,key.Y,20,Yellow,1);
        }
        if(hot<0)return;
        Box(new(648,465,652,74),Ink,Bronze,false);
        string hint=!run.CanThrow?run.ThrowBlock:hot==22 && match.Royal==3?"황제 전용 우리 · 열쇠 사용 불가":
            phase==Phase.Betting?"클릭하면 개전 때 손에 들기":"잡고 경기장으로 끌어서 던지기";
        Text(run.ItemLabel(hot),666,487,19,Run.Hostile(hot)?Red:Yellow,-1,180);
        Text(hint,1282,487,15,Soft,1,427);
        Text(Run.ItemInfo[hot],666,515,17,White,-1,614);
    }
}

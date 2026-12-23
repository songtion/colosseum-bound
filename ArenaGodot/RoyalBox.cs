using Godot;
using static System.MathF;
using static RoyalCraft;
using Part = Gladiator.MeshPart;
using V3 = Godot.Vector3;

public partial class Game
{
    RoyalBalcony royalBox;
    Battle royalBattle;
    int royalDay, royalEvent;
    float royalAge;
    bool royalAnnounced;
    bool CurrentCeremony=>royalBattle==match && royalDay==match.Day && royalEvent==match.Royal;
    bool RoyalIntro=>run!=null && phase==Phase.Betting && match.Royal>0 && (!CurrentCeremony || !royalAnnounced);
    bool RoyalShot=>RoyalIntro && !EntryLive && !loanNote && arena.Visible && CurrentCeremony;
    void BuildRoyalBox()=>royalBox=new RoyalBalcony(arena);

    void TickRoyalBox(float dt)
    {
        if(!CurrentCeremony)
        {
            royalBattle=match;royalDay=match.Day;royalEvent=match.Royal;
            royalAge=0;
            royalAnnounced=phase!=Phase.Betting || run.Pick!=null;
        }
        // Reveal the whole balcony on the cut to the proclamation. A normal
        // Thumb hazard never summons it, even after a day with a decree.
        royalBox.Visible=royalEvent>0 && (RoyalShot || royalAnnounced) &&
            phase is Phase.Betting or Phase.Fight or Phase.Result;
        if(!royalBox.Visible)return;
        float duration=run.Rings<=1?2.9f:1f;
        if(RoyalShot)
        {
            float last=royalAge;
            royalAge+=dt;
            if(last==0)sound.Play("gate",.77f);
            if(last<duration*.46f && royalAge>=duration*.46f)sound.Play("metal",.69f);
            if(royalEvent==6 && last<duration*.64f && royalAge>=duration*.64f)sound.Play("metal",.80f);
            if(royalAge>=duration)royalAnnounced=true;
        }
        if(phase!=Phase.Betting)royalAnnounced=true;
        float p=RoyalShot?royalAge/duration:royalAnnounced?1:0;
        royalBox.Pose(now,royalEvent,p,run.Rings==3,phase==Phase.Result?resultTime:-1,
            run.Pick is {Alive:true});
        if(RoyalShot)royalBox.Film(cam,p,run.Rings==3);
    }
}

internal sealed class RoyalBalcony
{
    readonly RoyalCraft craft=new();
    readonly Node3D box,body,head,waist,fire,chains;
    public bool Visible {get=>box.Visible;set=>box.Visible=value;}
    readonly Node3D[] curtains=new Node3D[2], hands=new Node3D[2], upper=new Node3D[2],
        lower=new Node3D[2], thighs=new Node3D[2], regalia=new Node3D[7];
    readonly Node3D[] falling=new Node3D[12];
    readonly Node3D finger;
    // Sculpted gauntlets: on the armrest the palm is down, a held thing stands upright, one finger points at the sky.
    Node3D pointing,shut;
    static readonly Quaternion Raised=new(new Basis(Z,X,Y));
    static Quaternion Resting(int s)=>new(Z,s*PI*.5f);
    const float WristBack=.150f*HeroHands.RegalSize;
    const float CentreZ=-10.96f;
    const uint Jet=0x021d1a23, Garnet=0x02b52621;
    static readonly int[] Sides={-1,1};
    public RoyalBalcony(Node3D arena)
    {
        box=Group(arena,"FirstSeat",P(0,.28f,CentreZ));
        box.Visible=false;
        fire=Group(box,"Braziers");
        chains=Group(box,"ThroneShackles");
        Gallery();
        Throne();
        Drapes();
        waist=Group(box,"SeatedEmperor",P(0,.72f,0));
        body=Group(waist,"Breastplate");
        head=Group(body,"IronMask",P(0,.87f,.046f));
        Armor();
        Mask();
        for(int i=0;i<2;i++)Limbs(i);
        var index=new Part();
        for(int i=0;i<3;i++)
        {
            float y=.078f*i;
            index.Tube(Y*y,Y*(y+.078f),.033f-i*.003f,.031f-i*.003f,i==1?Pale:Gold);
            Bar(index,Y*y,Y*(y+.016f),.036f-i*.003f,Brass);
        }
        index.Orb(Y*.232f,P(.026f,.025f,.026f),Pale);
        Diamond(index,P(0,.187f,.028f),.017f,.03f,Ember);
        finger=craft.Put(hands[0],"Forefinger",index,P(.048f,.053f,.035f));
        Orders();
    }
    void Gallery()
    {
        var m=new Part();
        var lit=new Part();
        Beam(m,0,-.26f,-.15f,4.74f,.48f,3.43f,Stone);
        Beam(m,0,-.48f,-.18f,4.38f,.14f,3.23f,Iron);
        Beam(m,0,-.07f,-.16f,4.9f,.14f,3.58f,Steel);
        for(int i=-8;i<=8;i++)
        {
            float x=i*.269f;
            Diamond(m,P(x,-.28f,1.57f),.112f,i%2==0?.17f:.105f,i%2==0?Brass:Iron);
            Beam(m,x,-.06f,1.639f,.24f,.042f,.045f,Gold);
        }
        Beam(m,0,.01f,.66f,1.64f,.02f,1.9f,Silk);
        Beam(m,0,-.23f,1.65f,1.64f,.49f,.03f,Silk);
        m.Tri(P(-.82f,-.47f,1.67f),P(.82f,-.47f,1.67f),P(0,-1.06f,1.68f),Silk);
        Seal(m,P(0,-.39f,1.71f),.29f);
        Beam(m,0,1.48f,-.84f,4.4f,3,.2f,Night);
        foreach(int s in Sides)
        {
            float x=2.13f*s;
            Bar(m,P(x,0,.54f),P(x,2.8f,.54f),.15f,Jet,10);
            for(int i=0;i<=7;i++)
            {
                float h=.10f+i*.373f;
                m.Tube(P(x,h,.54f),P(x,h+.08f,.54f),.194f,.147f,i%2==0?Brass:Steel);
            }
            Beam(m,x,2.8f,.54f,.52f,.25f,.51f,Stone);
            Beam(m,x,2.96f,.54f,.56f,.085f,.58f,Gold);
            m.Tube(P(x,2.98f,.54f),P(x,3.69f,.54f),.17f,0,Brass,5);
            Bar(m,P(x,-.47f,1.32f),P(s*1.83f,-1.86f,-1.1f),.136f,Steel);
            Chain(m,P(x,.39f,1.33f),P(x,3.6f,-1.41f),.12f,.105f);
            // Fire bowls on tall octagonal plinths.
            V3 a=P(s*1.93f,0,1.29f);
            m.Tube(a,a+Y*.82f,.207f,.111f,Iron);
            m.Tube(a+Y*.78f,a+Y*1.03f,.093f,.256f,Brass);
            Bar(m,a+Y*1.008f,a+Y*1.06f,.266f,Gold,10);
            for(int i=-2;i<=2;i++)Fire(lit,a+Y*1.05f+X*i*.071f,.55f-.14f*Abs(i));
            craft.Glow(fire,a+Y*1.28f,1.5f);
            for(int i=0;i<6;i++)
            {
                var p=P(s*(1.19f+i*.103f),0,.69f+.14f*Cos(i*3));
                float h=.137f+.082f*(i%3);
                Candle(m,p,h);Fire(m,p+Y*h,.138f);
            }
            for(int i=0;i<4;i++)
            {
                var top=P(s*(.4f+.33f*i),2.87f,.68f);
                Chain(m,top-X*s*.31f,top,.11f,.045f);
            }
        }
        Beam(m,0,2.79f,.55f,4.55f,.22f,.25f,Iron);
        Beam(m,0,2.69f,.58f,4.55f,.043f,.31f,Gold);
        Seal(m,P(0,2.85f,.76f),.27f);
        craft.Put(box,"BlackMarbleLoggia",m);
        craft.Put(fire,"BrazierFlames",lit);
    }

    void Throne()
    {
        var m=new Part();
        Beam(m,0,.365f,-.02f,1.47f,.61f,.83f,Jet);
        Beam(m,0,.633f,.04f,1.18f,.129f,.79f,Silk);
        Beam(m,0,1.24f,-.39f,1.46f,2.25f,.2f,Iron);
        Beam(m,0,1.35f,-.255f,1.21f,1.9f,.085f,Silk);
        V3 centre=P(0,1.67f,-.186f);
        for(int k=0;k<32;k++)
        {
            float a=k*Tau/32;
            V3 r=Circle(a);
            m.Tri(centre+.36f*Circle(a-.087f),centre+.36f*Circle(a+.087f),
                centre+r*(k%2==0?.71f:.58f),k%2==0?Gold:Brass);
        }
        Loop(m,centre-Z*.01f,X*.59f,Y*.59f,.021f,Brass,28);
        Loop(m,centre+Z*.025f,X*.395f,Y*.395f,.034f,Gold,24);
        foreach(int s in Sides)
        {
            float x=s*.702f;
            Beam(m,x,1.25f,-.192f,.135f,2.44f,.22f,Brass);
            Beam(m,x,1.25f,-.07f,.054f,2.44f,.024f,Pale);
            m.Tube(P(x,2.37f,-.19f),P(x,2.68f,-.18f),.126f,0,Gold,5);
            Beam(m,x,.48f,.339f,.148f,.93f,.17f,Iron);
            Beam(m,x,.94f,.086f,.266f,.19f,1.04f,Wine);
            Beam(m,x,.833f,.09f,.285f,.057f,1.07f,Brass);
            for(int i=0;i<6;i++)Stud(m,P(x,.17f+i*.108f,.431f),.029f,Gold);
            Seal(m,P(x,.92f,.622f),.124f);
            for(int j=0;j<5;j++)
            {
                float dx=s*(.84f+j*.12f);
                m.Tube(P(dx,.04f,-.42f),P(dx,1.91f-.23f*j,-.42f),.072f,.035f,Steel,5);
                m.Tube(P(dx,1.91f-.23f*j,-.42f),P(dx,2.21f-.23f*j,-.42f),.084f,0,Brass,5);
            }
            // Draped train running down each side of the throne.
            for(int j=0;j<6;j++)
            {
                float u=j/6f;
                V3 Edge(float f)=>P(s*(.48f+.73f*f),.032f,.34f-.12f*f+.085f*Cos(18*f));
                m.Quad(P(s*.4f,1.27f,-.17f),P(s*.59f,1.21f,-.14f),Edge(u+.167f),Edge(u),j%2==0?Silk:Cloth);
            }
        }
        craft.Put(box,"SolarThrone",m);
        // An empty, smaller seat beside the emperor.
        var chair=new Part();
        Beam(chair,0,.408f,0,.469f,.065f,.387f,Wood);
        Beam(chair,0,.81f,-.156f,.464f,.64f,.087f,Leather);
        foreach(int s in Sides)
        {
            Beam(chair,.211f*s,.616f,-.151f,.051f,1.21f,.065f,Brass);
            Beam(chair,.211f*s,.204f,.146f,.047f,.409f,.061f,Iron);
        }
        Seal(chair,P(0,.855f,-.084f),.12f);
        craft.Put(box,"VacantSeat",chair,P(1.49f,0,.257f)).Rotation=Y*-.42f;
    }

    void Drapes()
    {
        for(int k=0;k<2;k++)
        {
            int s=Sides[k];var p=new Part();
            V3 At(int i,int j)
            {
                float u=i/32f, t=j/10f;
                float z=.114f*Cos(i*PI/2+t*.48f)+.061f*Sin(i*.7f)+.078f*Sin(t*PI);
                return P(-2.04f*s*u,2.72f-t*(2.692f-.04f*Cos(i*.73f)),z);
            }
            for(int i=0;i<32;i++)
            {
                for(int j=0;j<10;j++)
                    p.Quad(At(i,j),At(i+1,j),At(i+1,j+1),At(i,j+1),i%4 is 1 or 2?Night:Cloth);
                Bar(p,At(i,10),At(i+1,10),.023f,Brass,5);
                if(i%4==0)p.Tri(At(i,0)+Z*.01f,At(i+4,0)+Z*.01f,At(i+2,1)+Z*.16f,Silk);
            }
            for(int i=0;i<10;i++)
            {
                Bar(p,At(32,i),At(32,i+1),.021f,Gold,5);
                Bar(p,At(31,i),At(31,i+1),.023f,Wine,5);
            }
            curtains[k]=craft.Put(box,"Velvet"+k,p,P(2.13f*s,0,1.074f));
        }
    }

    void Armor()
    {
        var m=new Part();
        m.Ring(Y*-.04f,Y*.56f,new(.265f,.21f),new(.43f,.26f),Jet,12);
        for(int i=0;i<4;i++)
        {
            float y=.09f*i, r=.31f+.031f*i;
            m.Ring(Y*y,Y*(y+.15f),new(r,.226f),new(r+.028f,.237f),Iron,12);
            m.Ring(Y*y,Y*(y+.027f),new(r,.238f),new(r+.015f,.241f),Brass,12);
        }
        m.Ring(Y*.36f,Y*.63f,new(.395f,.269f),new(.462f,.227f),Steel,10);
        m.Ring(Y*.55f,Y*.721f,new(.439f,.238f),new(.192f,.17f),Iron,12);
        Bar(m,Y*.67f,Y*.79f,.169f,Jet,10);
        Bar(m,Y*.69f,Y*.727f,.19f,Gold,12);
        foreach(int s in Sides)
        {
            // Winged breast plate, and individually curled lamés over the shoulders.
            for(int i=0;i<4;i++)
            {
                var tip=P(s*(.342f+.021f*i),.397f+.071f*i,.173f);
                var baseAt=P(.084f*s,.278f+.05f*i,.277f);
                m.Quad(baseAt,tip,tip+P(.052f*s,.064f,-.013f),baseAt+Y*.061f,i%2==0?Brass:Gold);
                Bar(m,tip,baseAt,.012f,Pale,5);
            }
            var a=P(.445f*s,.582f,.006f);
            m.Orb(a,P(.235f,.165f,.259f),Brass,10,5);
            for(int j=0;j<3;j++)
            {
                V3 b=a+P(s*.033f*j,.03f-.085f*j,.015f*j);
                m.Ring(b-Y*.09f,b+Y*.043f,new(.233f,.267f),new(.195f,.244f),j==1?Steel:Jet,10);
                m.Ring(b-Y*.099f,b-Y*.073f,new(.246f,.275f),new(.239f,.27f),Gold,10);
            }
            for(int j=-1;j<=1;j++)
            {
                V3 b=a+P(s*.072f,.103f,.095f*j);
                m.Tube(b,b+P(s*.123f,.148f-.022f*j,.012f*j),.056f,0,Brass,5);
            }
            m.Orb(a+P(.012f*s,.014f,.253f),P(.063f,.062f,.039f),Gold);
            Chain(m,P(.391f*s,.604f,.266f),P(.015f*s,.47f,.293f),.074f,.031f);
        }
        Seal(m,P(0,.355f,.29f),.124f);
        Diamond(m,P(0,.077f,.247f),.092f,.104f,Garnet);
        craft.Put(body,"Cuirass",m);
        var skirt=new Part();
        foreach(int s in Sides)
        {
            var l=P(s*.176f,.059f,.228f);var r=P(s*.194f,-.022f,.763f);
            var b=P(s*.147f,-.531f,.783f);
            skirt.Quad(l,r,P(0,-.027f,.79f),P(0,.074f,.267f),Wine);
            skirt.Quad(r,b,P(0,-.697f,.825f),P(0,-.027f,.79f),Silk);
            Bar(skirt,r,b,.016f,Gold);
            Bar(skirt,b,P(0,-.697f,.825f),.015f,Gold);
        }
        Diamond(skirt,P(0,-.367f,.831f),.089f,.176f,Brass);
        craft.Put(waist,"Tabard",skirt);
    }
    void Mask()
    {
        var m=new Part();
        m.Orb(P(0,.027f,0),P(.209f,.256f,.193f),Jet,12,7);
        // A rigid, creased face plate over black eye sockets.
        foreach(int s in Sides)
        {
            V3 brow=P(s*.174f,.124f,.136f),inner=P(s*.011f,.05f,.212f),
                eye=P(s*.142f,.079f,.174f), temple=P(s*.175f,-.024f,.143f);
            m.Quad(inner,brow,brow+Y*.044f,P(0,.182f,.185f),Gold);
            Bar(m,inner,brow,.012f,Pale,5);
            m.Tri(P(s*.033f,.026f,.211f),eye,P(s*.107f,.026f,.192f),Night);
            m.Tri(P(s*.045f,.026f,.215f),P(s*.126f,.056f,.188f),P(s*.089f,.024f,.201f),Hot);
            m.Quad(P(s*.031f,-.008f,.214f),eye,temple,P(s*.113f,-.114f,.181f),Brass);
            m.Tri(P(s*.035f,-.022f,.226f),P(s*.147f,.004f,.208f),P(s*.075f,-.091f,.209f),Gold);
            m.Quad(temple,P(s*.113f,-.111f,.174f),P(s*.071f,-.202f,.135f),P(s*.161f,-.153f,.124f),Steel);
            for(int k=0;k<4;k++)
            {
                float x=(.014f+.024f*k)*s;
                m.Tube(P(x,-.061f,.212f-.004f*k),P(x*.87f,-.224f+.023f*k,.157f),
                    .009f,.006f,k%2==0?Gold:Brass,5);
            }
            Bar(m,P(s*.189f,.106f,.055f),P(s*.205f,-.205f,.049f),.04f,Brass);
            Loop(m,P(s*.21f,-.127f,.059f),X*.051f,Y*.086f,.012f,Gold);
            m.Tri(P(0,.075f,.235f),P(s*.049f,-.031f,.204f),P(0,-.079f,.262f),Gold);
        }
        // Alternating tall and short prongs framed by the sun behind the head.
        Bar(m,Y*.124f,Y*.218f,.232f,Brass,14);
        Bar(m,Y*.114f,Y*.143f,.241f,Gold,14);
        for(int i=0;i<14;i++)
        {
            float a=Tau*i/14;
            V3 radial=P(Sin(a),0,Cos(a)), at=radial*.214f+Y*.195f;
            float h=i%2==0?.308f:.137f;
            m.Tube(at,at+Y*h+radial*(.047f+h*.076f),.067f,0,i%2==0?Gold:Brass,5);
            Stud(m,at+radial*.041f,.035f,i%2==0?Garnet:Pale);
        }
        Diamond(m,P(0,.169f,.276f),.051f,.071f,Garnet);
        craft.Put(head,"GildedVisor",m);
    }

    void Limbs(int index)
    {
        int s=Sides[index];
        var m=new Part();
        V3 boot=P(.33f*s,.122f,.791f), knee=P(.315f*s,.603f,.676f);
        m.Tube(boot,knee,.105f,.148f,Jet,9);
        m.Orb(boot+Z*.072f,P(.138f,.098f,.23f),Iron,10);
        for(int i=0;i<4;i++)
        {
            var a=boot+Z*(i*.056f);
            m.Orb(a,P(.134f-i*.005f,.105f-i*.014f,.08f),i==3?Brass:Steel,8,4);
        }
        m.Orb(knee,P(.153f,.158f,.143f),Steel,8,5);
        Diamond(m,knee+Z*.137f,.095f,.122f,Brass);
        for(int j=0;j<3;j++)
        {
            V3 pos=boot.Lerp(knee,.22f+j*.197f);
            Bar(m,pos,pos+Y*.029f,.126f+.012f*j,j==0?Silver:Brass,10);
        }
        craft.Put(box,"Greave"+index,m);
        var irons=new Part();
        var cuff=boot+Y*.152f;
        Bar(irons,cuff,cuff+Y*.089f,.158f,Iron,12);
        Loop(irons,cuff,X*.156f,Z*.156f,.014f,Silver);
        Loop(irons,cuff+Y*.085f,X*.156f,Z*.156f,.014f,Silver);
        Chain(irons,cuff+P(.096f*s,.032f,.099f),P(.934f*s,.067f,1.016f),.058f,.065f);
        Bar(irons,P(.934f*s,0,1.016f),P(.934f*s,.111f,1.016f),.097f,Steel);
        craft.Put(chains,"AnkleIron"+index,irons);

        var thigh=new Part();
        thigh.Tube(V3.Zero,Y,.18f,.145f,Iron);
        for(int i=0;i<4;i++)
            thigh.Tube(Y*(.12f+i*.17f),Y*(.25f+i*.17f),.172f,.194f,i%2==0?Steel:Jet);
        thighs[index]=craft.Put(box,"Thigh"+index,thigh);
        var arm=new Part();
        arm.Tube(V3.Zero,Y,.143f,.084f,Leather);
        Bar(arm,Y*.34f,Y*.61f,.124f,Iron);
        upper[index]=craft.Put(box,"Arm"+index,arm);
        var gauntlet=new Part();
        gauntlet.Tube(V3.Zero,Y,.119f,.073f,Steel,9);
        for(int i=0;i<5;i++)
            Bar(gauntlet,Y*(.17f*i),Y*(.17f*i+.046f),.135f-.008f*i,i%2==0?Brass:Iron);
        Bar(gauntlet,Y*.92f,Y,.116f,Gold,10);
        lower[index]=craft.Put(box,"Vambrace"+index,gauntlet);
        var hand=new Part();
        hand.Orb(V3.Zero,P(.114f,.103f,.086f),Jet);
        hand.Orb(P(-s*.081f,-.01f,.037f),P(.042f,.064f,.052f),Brass);
        for(int j=0;j<4;j++)
        {
            float x=-s*(.054f-j*.043f);
            Bar(hand,P(x,.046f,.044f),P(x,-.056f,.083f),.024f,Steel);
            Stud(hand,P(x,.042f,.067f),.027f,Gold);
            Bar(hand,P(x,-.012f,.077f),P(x,-.039f,.082f),.025f,Brass);
        }
        if(HeroModels.Enabled)
        {
            hands[index]=Group(box,"Signet"+index); var paint=HeroModels.Finish(); paint.SetShaderParameter("drawn",HeroModels.Drawn);
            foreach(string pose in s<0?new[]{"R","One"}:new[]{"L"})
            {
                var mesh=new MeshInstance3D{Name=pose,Mesh=HeroModels.Parts("hand-regal")[pose],MaterialOverride=paint,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                hands[index].AddChild(mesh); if(pose=="One"){ mesh.Visible=false; pointing=mesh; } else if(s<0) shut=mesh;
            }
        }
        else hands[index]=craft.Put(box,"Signet"+index,hand);
    }

    void Orders()
    {
        var cup=new Part();
        if(HeroModels.Enabled)
        {
            // A turned goblet: foot, knop, round bowl with a rolled lip, wine inside.
            cup.Turned(V3.Zero,new[]{(-.172f,.094f),(-.160f,.096f),(-.148f,.070f),(-.120f,.028f),(-.02f,.020f),(.090f,.022f),(.104f,.036f),(.118f,.024f)},Gold,28,26);
            cup.Turned(V3.Zero,new[]{(.116f,.026f),(.128f,.070f),(.160f,.106f),(.210f,.121f),(.262f,.122f)},Garnet,28,20);
            cup.Turned(V3.Zero,new[]{(.196f,.123f),(.204f,.128f),(.212f,.124f)},Gold,28,9);
            cup.Turned(V3.Zero,new[]{(.258f,.123f),(.272f,.130f),(.290f,.132f),(.298f,.126f),(.290f,.114f)},Pale,28,14);
            Bar(cup,Y*.280f,Y*.286f,.116f,0x018a1a14,24);
        }
        else
        {
        Bar(cup,Y*-.16f,Y*.198f,.021f,Gold);
        Bar(cup,-Y*.167f,-Y*.152f,.093f,Gold);
        cup.Tube(Y*.096f,Y*.277f,.037f,.13f,Garnet,10);
        Bar(cup,Y*.275f,Y*.3f,.143f,Pale,10);
        Bar(cup,Y*.3f,Y*.307f,.126f,0x01b52a20,10);
        }
        regalia[2]=craft.Put(hands[0],"CrimsonChalice",cup);
        var keys=new Part();
        Loop(keys,HeroModels.Enabled?X*.101f:V3.Zero,X*.101f,Y*.117f,.015f,Gold);
        regalia[3]=craft.Put(hands[0],"KeeperRing",keys);
        var coin=new Part();
        // Balanced on the thumb, face to the crowd.
        V3 face=HeroModels.Enabled?P(0,.196f,-.075f):V3.Zero;
        Bar(coin,face+Z*.065f,face+Z*.1f,.083f,Gold,12);
        Seal(coin,face+P(0,0,.118f),.067f);
        regalia[4]=craft.Put(hands[0],"Aureus",coin);
        var sword=new Part();
        Bar(sword,-Y*.204f,Y*.163f,.031f,Leather);
        Stud(sword,-Y*.195f,.067f,Gold);
        Bar(sword,P(-.197f,.15f,0),P(.197f,.15f,0),.024f,Gold);
        Diamond(sword,P(0,.165f,.015f),.062f,.08f,Garnet);
        foreach(int s in Sides)
        {
            V3 a=P(.075f*s,.181f,0);
            sword.Quad(a,a+P(-s*.034f,.67f,0),Y*1.01f,P(0,.174f,.032f),s<0?Silver:Pale);
        }
        regalia[5]=craft.Put(hands[0],"SwordOfOffice",sword);
        var rod=new Part();
        Bar(rod,Y*-1.08f,Y*.42f,.031f,Brass,10);
        Bar(rod,Y*-1.1f,Y*-.95f,.043f,Gold);
        Seal(rod,Y*.505f,.119f);
        regalia[6]=craft.Put(hands[0],"Gavel",rod);
        for(int i=0;i<12;i++)
        {
            var m=new Part();
            if(i<3)
            {
                Loop(m,Y*.135f,.057f*X,.06f*Y,.016f,Pale,10);
                Bar(m,Y*.072f,Y*-.148f,.016f,Gold);
                Beam(m,.035f,-.116f,0,.062f,.048f,.029f,Brass);
            }
            else if(i<8)
            {
                Bar(m,-Y*.012f,Y*.011f,.058f,Pale,10);
                Bar(m,Y*.011f,Y*.014f,.046f,Gold,10);
            }
            else if(HeroModels.Enabled) m.Turned(V3.Zero,new[]{(-.062f,.004f),(-.054f,.018f),(-.034f,.026f),(-.010f,.022f),(.040f,.010f),(.110f,.002f)},0x01a01812,14,16);
            else m.Orb(V3.Zero,P(.033f,.123f,.035f),0x01ca241b,6,4);
            falling[i]=craft.Put(box,"Offering"+i,m);
        }
    }
    static void Segment(Node3D n,V3 a,V3 b)
    {
        V3 d=b-a;
        Basis basis=new Basis(new Quaternion(Y,d.Normalized()))*Basis.FromScale(P(1,d.Length(),1));
        n.Transform=new Transform3D(basis,a);
    }

    public void Pose(float now,int rule,float p,bool third,float result,bool won)
    {
        float S(float lo,float hi)=>Mathf.SmoothStep(lo,hi,p);
        float decree=S(.22f,.44f)*(1-S(.76f,.945f));
        float rise=third?S(.42f,.64f)*(1-S(.67f,.84f)):0;
        float open=S(.036f,.34f);
        float clap=won && result>0?Mathf.SmoothStep(.02f,.2f,result)*(1-Mathf.SmoothStep(.24f,.48f,result)):0;
        float ignore=!won && result>0?Mathf.SmoothStep(0,.43f,result):0;
        waist.Position=P(0,.72f+rise*.177f,rise*.133f);
        body.Rotation=X*(.043f+.19f*decree+.087f*rise+.014f*Sin(2*now));
        head.Rotation=P(.083f*Sin(.83f*now)+.12f*decree,-.132f*decree+.66f*ignore+.08f*Sin(now*.52f),-.08f*ignore);
        fire.Scale=Y*(1+.014f*Sin(17*now))+X+Z;
        chains.Visible=third;
        for(int k=0;k<2;k++)
        {
            int s=Sides[k];
            var cloth=curtains[k];
            cloth.Scale=P(.949f-.72f*open+.009f*Sin(2.3f*now+k),1,1);
            cloth.Rotation=Y*(s*.049f*Sin(now*1.63f+k));
            V3 shoulder=waist.Position+body.Basis*P(s*.438f,.542f,0);
            V3 elbow=P(.63f*s,1.055f,.162f);
            V3 wrist=P(.648f*s,1.12f,.61f);
            float strike=rule==6?(Abs(Sin((p-.375f)*PI/.18f))*S(.37f,.42f)*(1-S(.67f,.735f))):0;
            if(k==0)
            {
                V3 high=rule switch
                {
                    1=>P(-1.024f,1.733f,.656f),5=>P(-.78f,1.36f,.569f),6=>P(-.715f,1.373f-.26f*strike,.88f),
                    2=>P(-.671f,1.57f,.873f),_=>P(-.554f,1.558f,.791f)
                };
                wrist=wrist.Lerp(high,decree);
                elbow+=(rule==1?P(-.224f,.182f,.152f):P(-.092f,.094f,.169f))*decree;
                hands[k].Rotation=Z*(rule switch
                {
                    2=>1.98f*S(.38f,.55f)*(1-S(.72f,.88f)),5=>.33f*decree,
                    1=>-.024f*decree,3=>-.36f*decree,_=>.112f*decree
                });
            }
            else
            {
                float stamp=S(.31f,.406f)*(1-S(.415f,.485f));
                wrist+=P(-.064f*decree,.25f*stamp,.02f*decree);
            }
            wrist=wrist.Lerp(P(s*.099f,1.35f,.66f),clap);
            elbow+=P(.04f*s,.06f,.073f)*clap;
            var cuff=wrist;
            if(HeroModels.Enabled)
            {
                var turn=k==0?Resting(s).Slerp(rule==1?Raised:rule==3?Resting(s):Quaternion.Identity,decree):Resting(s); turn=turn.Slerp(Quaternion.Identity,clap);
                if(k==0) turn=new Quaternion(Z,rule switch{2=>1.98f*S(.38f,.55f)*(1-S(.72f,.88f)),5=>.33f*decree,1=>-.024f*decree,3=>0,_=>.112f*decree})*turn;
                hands[k].Quaternion=turn; wrist+=Z*(.085f*(1-(k==0?decree:0))); cuff=wrist-new Basis(turn)*(Z*WristBack);
            }
            hands[k].Position=wrist;
            Segment(upper[k],shoulder,elbow);
            Segment(lower[k],elbow,cuff);
            Segment(thighs[k],waist.Position+P(.156f*s,0,0),P(.315f*s,.603f,.676f));
        }
        bool point=rule==1 && decree>.13f; finger.Visible=point && !HeroModels.Enabled;
        if(pointing!=null){ pointing.Visible=point; shut.Visible=!point; }
        for(int i=2;i<regalia.Length;i++)
        {
            regalia[i].Visible=i==rule && decree>.02f;
            if(regalia[i].Visible)regalia[i].Scale=V3.One*Max(.03f,S(.22f,.37f)*(1-S(.77f,.916f)));
        }
        for(int i=0;i<falling.Length;i++)
        {
            var n=falling[i];
            float t=(p-.49f-(i%4)*.029f)/.335f;
            n.Visible=t is >=0 and <=1 && rule==(i<3?3:i<8?4:2);
            if(!n.Visible)continue;
            n.Position=P(-.54f+(i>=8?.12f:1.09f)*Sin(i*4)*t,1.59f-1.54f*t*t,.9f+t*.45f);
            n.Rotation=i>=8?V3.Zero:P(i,t*7,i-4*t);
            // The wine leaves the lip of the tipped goblet.
            if(i>=8 && HeroModels.Enabled) n.Position=P(-.945f+.05f*Sin(i*4)*t,1.40f-1.35f*t*t,.90f+t*.10f);
        }
    }
    public void Film(Camera3D camera,float p,bool third)
    {
        // Hard cut past the arena, drift from the left, ease in to the face.
        // Leave the lower fifth free for the proclamation.
        float move=Mathf.SmoothStep(0,.83f,p);
        float reveal=third?Mathf.SmoothStep(.46f,.73f,p):0;
        var origin=box.GlobalPosition;
        camera.Position=origin+P(-1.19f+1.57f*move,1.48f-.195f*move-.62f*reveal,5.34f-.83f*move);
        camera.Fov=36.4f-3.85f*move;
        camera.LookAt(origin+P(-.132f*move,1.04f+.27f*move-.76f*reveal,.29f));
    }
}

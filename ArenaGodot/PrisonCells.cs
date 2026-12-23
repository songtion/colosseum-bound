using Godot;
using static System.MathF;
using static RoyalCraft;
using Part=Gladiator.MeshPart;
using V=Godot.Vector3;

// The front of each cage is local +Z. The first two face the opposite
// bunk across the passage. Gameplay decides who is here and who can speak.
internal sealed class PrisonCells
{
    const float Front=.78f;
    const uint Rust=0x02754a38, DarkStone=0x30282a, Ash=0x655a4f;
    static readonly Color Dim=new("917960"),Warm=new("efce97"),Bright=new("fff2c7");
    readonly RoyalCraft craft=new();
    readonly Cellar hall;
    readonly Slot[] slots=new Slot[3];

    sealed class Slot
    {
        public Node3D Root,Empty;
        public Label3D Plate;
        public Fighter Person;
        public Gladiator Actor;
        public float Interest,Phase,Turn,Pitch,Elapsed;
    }

    public PrisonCells(Cellar cellar,Font font)
    {
        hall=cellar;
        for(int i=0;i<slots.Length;i++)
        {
            var p=i switch {0=>P(10,0,.3f),1=>P(12.9f,0,.3f),_=>P(11.4f,0,6.25f)};
            var root=Group(hall,"SideCell"+(i+1),p);
            if(i==2)root.Rotation=Y*PI;
            // The bars, masonry, lock, straw and tally marks share a mesh.
            var iron=new Part();
            Cage(iron,i);
            craft.Put(root,"Ironwork",iron);
            var chain=new Part();
            Vacant(chain,i);
            var plate=Inscription(root,font,"빈 감방",P(0,.844f,.844f),.11f);
            plate.Modulate=Dim;
            slots[i]=new Slot{Root=root,Plate=plate,Empty=craft.Put(root,"DiscardedIrons",chain)};
        }
    }

    public void Retire()
    {
        foreach(var cell in slots)
        {
            cell.Root.Visible=false;
            cell.Root.QueueFree();
        }
    }

    public void Set(int index,Fighter fighter)
    {
        if(index is <1 or >3)return;
        var cell=slots[index-1];
        if(cell.Person==fighter)return;
        cell.Person=fighter;
        cell.Interest=cell.Elapsed=cell.Turn=cell.Pitch=0;
        cell.Empty.Visible=fighter==null;
        if(fighter==null)
        {
            if(cell.Actor!=null)cell.Actor.Visible=false;
            cell.Plate.Text="빈 감방";
            cell.Plate.Modulate=Dim;
            return;
        }
        if(cell.Actor==null)
        {
            cell.Actor=new Gladiator{Name="Survivor"};
            cell.Root.AddChild(cell.Actor);
        }
        var actor=cell.Actor;
        actor.Build(fighter);
        actor.Scale=V.One*System.Math.Clamp(actor.Scale.X,.90f,1.01f);
        actor.DisarmInCellar(false);
        actor.FitCellLids(craft);
        cell.Phase=fighter.PersonId*.853f+index*.71f;
        cell.Plate.Text=fighter.Name+"  ·  "+fighter.Job;
        cell.Plate.Modulate=Warm;
        actor.Position=P(0,.102f,.137f);
        actor.GripBars(cell.Phase,0,Front-actor.Position.Z);
        actor.Visible=true;
    }

    public void Tick(float now,float dt,int focus)
    {
        var cam=hall.IsInsideTree()?hall.GetViewport().GetCamera3D():null;
        for(int i=0;i<slots.Length;i++)
        {
            var cell=slots[i];
            var f=cell.Person;
            if(f==null)continue;
            bool listening=focus==i+1;
            var eye=cam!=null?cell.Root.ToLocal(cam.GlobalPosition):P(0,1.64f,3);
            cell.Elapsed+=dt;
            // Do not run three full sets of inverse kinematics at frame rate
            // when the player is still at the counter in the other room.
            if(!listening && cell.Interest==0 && eye.LengthSquared()>36 && cell.Elapsed<.12f)continue;
            float elapsed=cell.Elapsed;
            cell.Elapsed=0;
            cell.Interest=Mathf.MoveToward(cell.Interest,listening?1:0,elapsed*(listening?3.5f:1.9f));
            float attention=Mathf.SmoothStep(0,1,cell.Interest);
            float t=now+cell.Phase;
            bool wary=f.Personality is "소심함" or "신중함";
            bool bold=f.Personality is "앙심" or "호전적" or "도전적";
            float idle=wary?.26f:bold?.055f:.145f;
            float glance=Sin(t*.81f)*.19f+.079f*Sin(t*1.32f);
            float face=System.Math.Clamp(Atan2(eye.X,Max(.3f,eye.Z)),-.72f,.72f);
            float pitch=System.Math.Clamp(Atan2(1.8f-eye.Y,Max(.3f,eye.Z)),-.25f,.33f);
            float turnSpeed=1-Exp(-elapsed*9);
            cell.Turn=Mathf.Lerp(cell.Turn,Mathf.Lerp(glance,face,attention),turnSpeed);
            cell.Pitch=Mathf.Lerp(cell.Pitch,Mathf.Lerp(idle,pitch,attention),turnSpeed);
            cell.Plate.Modulate=Warm.Lerp(Bright,attention);
            var actor=cell.Actor;
            actor.Position=P(0,.102f,.137f+attention*(wary?.025f:bold?.119f:.074f)+.008f*Sin(2.2f*t));
            actor.FaceVisitor(t,elapsed,Front-actor.Position.Z,cell.Turn,cell.Pitch,attention);
        }
    }

    static void Cage(Part m,int index)
    {
        const float post=1.17f;
        Beam(m,0,.05f,0,2.47f,.10f,1.66f,DarkStone);
        Beam(m,0,1.24f,-.757f,2.42f,2.44f,.12f,Night);
        Beam(m,0,2.45f,0,2.48f,.14f,1.66f,Iron);
        for(int i=0;i<6;i++)
        {
            float x=(i-2.5f)*.396f;
            Beam(m,x,.089f,0,.389f,.024f,1.63f,i%2==0?Stone:Ash);
            Beam(m,x,1.238f,-.676f,.387f,2.29f,.048f,i%3==0?DarkStone:0x251e21);
        }
        foreach(int s in new[]{-1,1})
        {
            float x=s*post;
            Beam(m,x,1.235f,Front,.116f,2.47f,.12f,Iron);
            for(int j=0;j<5;j++)
            {
                float z=.53f-j*.258f;
                Bar(m,P(x,.1f,z),P(x,2.4f,z),.032f,j%2==0?Iron:Steel);
            }
            foreach(float y in new[]{.185f,.841f,2.29f})
            {
                Beam(m,x,y,0,.155f,.137f,1.67f,Rust);
                Beam(m,x,y,Front,.185f,.093f,.123f,Brass);
            }
            // Leave an opening over the face. The two middle pairs line
            // up with the prisoner's curled fingers in GripBars.
            for(int j=1;j<=4;j++)
            {
                var b=P(.241f*s*j,0,Front);
                Bar(m,b+Y*.1f,b+Y*2.32f,j==2?.029f:.024f,j%2==0?Steel:Iron);
                foreach(float h in new[]{.19f,.84f,2.29f})
                {
                    Bar(m,b+Y*(h-.068f),b+Y*(h+.068f),.039f,Rust);
                    Stud(m,b+Y*h+Z*.041f,.017f,Brass);
                }
            }
            // Diagonal braces frame the face without crossing it.
            Bar(m,P(x,1.77f,.75f),P(.635f*s,2.307f,.75f),.044f,Steel);
            Chain(m,P(s*.934f,2.38f,-.55f),P(s*.867f,1.43f,-.478f),.022f,.085f);
            Loop(m,P(s*.867f,1.33f,-.478f),X*.094f,Y*.112f,.021f,Rust,10);
        }
        foreach(float y in new[]{.19f,.84f,2.29f})Beam(m,0,y,Front,2.385f,.083f,.077f,Iron);
        Beam(m,0,.84f,.813f,1.53f,.24f,.05f,Leather);
        Beam(m,0,.84f,.835f,1.44f,.195f,.011f,Cloth);
        foreach(int s in new[]{-1,1})
        {
            Beam(m,0,.84f+s*.111f,.834f,1.54f,.018f,.022f,Brass);
            Stud(m,P(s*.711f,.84f,.832f),.016f,Gold);
        }
        // A numbered lintel and well-worn keyhole.
        Beam(m,0,2.294f,.799f,.39f,.191f,.061f,Brass);
        Beam(m,0,2.294f,.828f,.35f,.164f,.019f,Night);
        for(int i=0;i<=index;i++)Beam(m,.064f*(i-index*.5f),2.294f,.839f,.022f,.116f,.012f,Gold);
        Beam(m,.96f,1.106f,.8f,.218f,.244f,.07f,Brass);
        Bar(m,P(.96f,1.137f,.833f),P(.96f,1.137f,.841f),.034f,Night,10);
        Beam(m,.96f,1.091f,.84f,.028f,.079f,.013f,Night);
        // Each prisoner has made a different count in the back boards.
        for(int i=0;i<4+index*3;i++)
        {
            var at=P(-.94f+(i/5)*.279f+(i%5)*.047f,1.671f-.006f*(i%3),-.644f);
            if(i%5==4)Bar(m,at-P(.214f,-.014f,0),at+P(.014f,.118f,0),.007f,Bone,4);
            else Bar(m,at,at+P(.018f,.128f+.009f*(i%3),0),.005f,Ash,4);
        }
        for(int i=0;i<52;i++)
        {
            float a=i*2.4f+index;
            V at=P(.695f+.299f*Sin(a),.108f+.001f*(i%5),-.17f+.37f*Cos(i*1.17f));
            Bar(m,at,at+P(.27f*Sin(3*a),.014f,.251f*Cos(3*a)),.008f,i%3==0?Wood:0x957043,4);
        }
        var cup=P(-.829f,.1f,.24f);
        m.Tube(cup,cup+Y*.089f,.11f,.17f,Iron,10);
        Loop(m,cup+Y*.089f,X*.173f,Z*.173f,.013f,Steel,10);
        Bar(m,cup+Y*.088f,cup+Y*.091f,.155f,Night,10);
    }

    static void Vacant(Part m,int index)
    {
        var cuff=P(-.289f,.17f,.288f);
        Chain(m,P(-.687f,.841f,.725f),cuff,.07f,.081f);
        Loop(m,cuff,X*.13f,Z*.108f,.029f,Rust,12);
        if(index==1)return;
        var skull=P(.344f,.244f,.207f);
        m.Orb(skull,P(.134f,.142f,.139f),Bone,8,5);
        Beam(m,skull.X,.162f,.287f,.151f,.111f,.118f,Bone);
        foreach(int s in new[]{-1,1})
        {
            m.Orb(skull+P(.054f*s,-.019f,.113f),P(.042f,.048f,.026f),Night,6,4);
            var a=P(.069f,.137f,.526f+s*.095f);
            var b=P(.463f,.137f,.526f-s*.095f);
            Bar(m,a,b,.019f,Bone,5);
            Stud(m,a,.032f,Bone);
            Stud(m,b,.032f,Bone);
        }
    }
}

// Keep the fighter's original equipment and face. Exposed eyes can blink;
// helmets, blindfolds and hollow eye sockets stay intact.
public partial class Gladiator
{
    MeshInstance3D prisonLids;
    internal void FitCellLids(RoyalCraft craft)
    {
        if(prisonLids!=null){prisonLids.Visible=false;prisonLids.QueueFree();prisonLids=null;}
        if(look==null || look.Gear is LookGear.Blind or LookGear.Helm)return;
        (float x,float y,float z,float size)=look.Face switch
        {
            LookFace.Human or LookFace.Orc when look.Fem=>(48,6,151,22),
            LookFace.Human=>(54,22,154,19),
            LookFace.Orc or LookFace.Troll=>(62,28,177,20),
            LookFace.Goblin=>(62,30,170,24),
            LookFace.Wolf=>(70,26,167,20),
            _=>(0,0,0,0)
        };
        if(painted!=null) (x,y,z,size)=SculptedEyes(look);
        if(size==0)return;
        var lid=new MeshPart();
        foreach(int sign in new[]{-1,1})
        {
            var eye=P(sign*x,0,0)*.001f;
            lid.Orb(eye,P(size*1.55f,size*1.08f,6)*.001f,skin,7,4);
            RoyalCraft.Bar(lid,eye+P(-size,.4f,6)*.001f,eye+P(size,.4f,6)*.001f,.0025f,Black,4);
        }
        prisonLids=craft.Put(bones[Head],"Lids",lid,P(0,y,z)*.001f);
        prisonLids.Visible=false;
    }

    internal void FaceVisitor(float clock,float dt,float depth,float turn,float pitch,float interest)
    {
        GripBars(clock*.8f,dt,depth);
        var head=bones[Head].Position;
        float breath=Sin(clock*2.4f+kind*2.7f);
        float nod=Sin(PI*interest)*.084f;
        float tilt=(.047f+.035f*interest)*Sin(clock*.894f);
        Set(Head,head,Yaw(turn)*Pitch(pitch+nod+.016f*breath)*Roll(tilt));
        if(prisonLids!=null)
        {
            float blink=Max(0,1-Abs(clock%4.43f-.31f)*10);
            prisonLids.Visible=blink>.04f;
            if(prisonLids.Visible)prisonLids.Scale=P(1,blink,1);
        }
        if(interest<=0)return;
        // The left hand slides up its bar as the prisoner acknowledges you.
        var shoulder=bones[Chest].Transform.Orthonormalized()*new V(.296f*bulk,.477f,.012f);
        var grip=new V(.482f,1.373f+.108f*interest,depth)/Scale.X;
        Grasp(1,grip,Basis.Identity,shoulder,new V(.58f,-.94f,-.5f),bones[Chest].Transform.Basis.Orthonormalized(),true);
        (painted ?? finish).SetShaderParameter("reaction",new V(0,.28f*interest,0));
    }
}

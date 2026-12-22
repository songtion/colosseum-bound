using Godot;
using V=Godot.Vector3;
using C=RoyalCraft;

// Keep the very same face, outfit and build, but remove the weapons carried
// in the arena. Pose the hands against the bars using the rig's two-link IK.
public partial class Gladiator
{
    internal void DisarmInCellar(bool dead)
    {
        if(painted!=null){ UnarmSculpted(dead); if(dead) RestOnBier(); return; }
        for(int k=0;k<2;k++)
        {
            int side=k*2-1;
            var m=new MeshPart();
            m.Orb(new V(.034f*side,0,0),new V(.055f,.086f,.061f),skin,8,5);
            for(int i=0;i<4;i++)
            {
                var a=new V(side*.044f,.057f-.036f*i,.022f);
                var b=a+new V(-.017f*side,0,.053f);
                var c=b+new V(-.065f*side,-.005f,.006f);
                m.Tube(a,b,.022f,.019f,skin,6);
                m.Tube(b,c,.019f,.016f,skin,6);
                m.Tube(c,c+new V(-.007f*side,-.008f,-.044f),.016f,.013f,skin,6);
                if(i==2)C.Bar(m,b,b+new V(-.017f*side,0,.002f),.021f,C.Gold);
            }
            m.Tube(new V(.019f*side,-.04f,0),new V(-.048f*side,.053f,.018f),.029f,.022f,skin);
            if(!dead)
            {
                C.Bar(m,V.Forward*.157f,V.Forward*.068f,.083f,C.Iron,10);
                C.Bar(m,V.Forward*.083f,V.Forward*.068f,.087f,C.Brass,10);
                C.Loop(m,new V(.052f*side,-.072f,-.117f),V.Up*.061f,V.Right*.032f,.011f,C.Steel,8);
            }
            bones[Fist+k*SideStride].Mesh=m.Bake();
        }
        if(dead)RestOnBier();
    }
    // The arena death pose is the end of a fall. On the bier the back, arms
    // and heels should actually rest on the cloth rather than hang in the air.
    void RestOnBier()
    {
        V hips=new(0,.93f,0);
        Set(Chest,hips,Basis.Identity);
        Set(Hips,hips,Basis.Identity);
        Set(Apron,hips,Basis.Identity);
        Set(Head,hips+new V(0,.777f,.016f),Yaw(-.57f)*Pitch(.084f));
        bones[Cape].Visible=false; // The loose train is tucked under the body.
        for(int i=0;i<2;i++)
        {
            int s=i*2-1,part=i*SideStride;
            var ankle=new V(s*.211f,.091f,-.068f);
            var wrist=new V(s*.328f,.696f,-.086f);
            Limb(Thigh+part,hips+new V(s*.134f*bulk,-.019f,0),ankle,new V(.2f*s,0,1),.411f);
            Set(Boot+part,ankle,Yaw(s*.327f)*Pitch(.123f));
            Limb(Arm+part,hips+new V(s*.296f*bulk,.477f,.012f),wrist,new V(.67f*s,0,-.186f),.364f);
            Set(Fist+part,wrist,Yaw(.654f*s));
        }
        rig.Transform=new Transform3D(Pitch(-Mathf.Pi/2),new V(0,.185f,.93f));
        Rotation=V.Up*(Mathf.Pi/2);
    }
    internal void GripBars(float clock,float dt,float depth)
    {
        Pose(clock,dt,0,0,0,0,0,0,0,false,false);
        var chest=bones[Chest].Transform.Orthonormalized();
        for(int k=0;k<2;k++)
        {
            int s=k*2-1;
            V shoulder=chest*new V(s*.296f*bulk,.477f,.012f);
            V grip=new V(.482f*s,1.283f+s*.09f,depth)/Scale.X;
            Limb(Arm+k*SideStride,shoulder,grip,new V(s*.58f,-.94f,-.5f),.38f);
            Set(Fist+k*SideStride,grip,Basis.Identity);
        }
    }
}

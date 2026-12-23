using Godot;
using static System.MathF;
using V=Godot.Vector3;

public partial class Cellar
{
    MeshInstance3D keeper, eyes, cleaver;
    readonly MeshInstance3D[] uppers=new MeshInstance3D[2],lowers=new MeshInstance3D[2],hands=new MeshInstance3D[2];
    readonly V[] shoulders=new V[2],elbows=new V[2],wrists=new V[2];
    static Transform3D At(Basis r,V from,V to)=>new(r,to-r*from);
    // Swing the existing idle sleeve around its joint, scaling only along its length.
    static Transform3D Limb(V a,V b,V p,V q)
    {
        V d=(b-a).Normalized();
        V u=d.Cross(X).Normalized();
        Basis rest=new(u,d.Cross(u),d);
        Basis rotated=new Basis(new Quaternion(d,(q-p).Normalized()))*rest;
        rotated.Z*=(q-p).Length()/(b-a).Length();
        return At(rotated*rest.Transposed(),a,p);
    }
    void ForgeCleaver()
    {
        // Bake at the hand's resting point so the same textured material is candlelit.
        V grip=wrists[0];
        Frame(grip.X,grip.Z);
        origin.Y=grip.Y;
        Rod(-Y*.26f,Y*.288f,.061f,0x4e3021,Wood,8);
        Rod(-Y*.31f,-Y*.24f,.09f,Brass,Iron,8);
        Rod(Y*.165f,Y*.257f,.105f,Steel,Iron,8);
        Rod(Y*.22f,Y*.254f,.11f,Brass,Iron,8);
        // Four curled fingers and a crossing thumb close over the haft.
        for(int i=0;i<4;i++)
        {
            V joint=P(-.048f,.09f-i*.059f,.031f);
            V knuckle=joint+P(.057f,.012f,.058f);
            V nail=knuckle+P(.08f,0,-.026f);
            Rod(joint-X*.04f-Z*.075f,joint,.04f,0x997058,Stone);
            Rod(joint,knuckle,.033f,0xd0ac85,Stone);
            Rod(knuckle,nail,.031f,0xbb936e,Stone);
            Rod(nail,nail+P(.009f,-.011f,-.065f),.028f,Black,Iron,5,.004f);
        }
        Rod(P(-.038f,-.119f,-.069f),P(.072f,.059f,-.046f),.047f,0x996753,Stone);
        // Bevelled steel plate, a notched edge, rivets and dried rust.
        (float h,float w)[] cuts={ (.23f,.057f),(.315f,.359f),(.394f,.399f),(.63f,.429f),(.663f,.397f),(.68f,.43f),(.937f,.436f),(1.051f,.392f),(1.142f,.30f) };
        for(int face=-1;face<=1;face+=2)
        {
            float z=face*.047f;
            for(int i=1;i<cuts.Length;i++)
            {
                var (a,w)=cuts[i-1]; var (b,v)=cuts[i];
                V p=P(-.071f,a,z),q=P(-.071f,b,z);
                V left=P(w-.084f,a,z),right=P(v-.084f,b,z);
                V e=P(w,a,0),f=P(v,b,0);
                Face(p,q,right,left,0x89817a,Iron);
                Face(left,right,f,e,0xe7dfc4,Iron);
                Face(p,q,q-Z*z,p-Z*z,0x30282a,Iron);
                if(i==2 || i==6)Face(left,right,q.Lerp(right,.68f),left,0x6a1d11,Iron);
                if(i==cuts.Length-1)Face(q,right,f,q-Z*z,Steel);
            }
            for(int j=0;j<3;j++)
            {
                V p=P(-.018f,.36f+j*.32f,z);
                Rod(p,p+Z*face*.03f,.026f,Brass,Iron,6,.021f);
            }
            Ring(P(.175f,.984f,z*1.08f),.067f,.033f,Black,Iron,9);
        }
        Box(-.075f,.694f,0,.06f,.907f,.117f,0x443935);
        Frame();
        cleaver=Commit("Forfeit",shader); DressCleaver();
    }

    // The timeline is sampled in absolute seconds, including at low frame rates.
    public void Execution(Camera3D camera,float t)
    {
        if(cleaver==null)ForgeCleaver();
        float Ease(float start,float end)=>Mathf.SmoothStep(start,end,t);
        float rise=Ease(.23f,1.27f), reach=Ease(.22f,.88f), lift=Ease(.91f,1.94f);
        float swing=Ease(2.161f,2.551f), recoil=Ease(2.42f,2.68f), fall=Ease(2.46f,3.37f);
        float lunge=Ease(2.04f,2.43f);
        float stiffen=Ease(1.74f,2.13f);
        var tilt=new Basis(X,.245f*lunge-.085f*rise)*new Basis(Y,-.18f*rise+.27f*lunge);
        V pivot=P(0,1,-4.71f);
        V move=P(.093f*rise-.12f*lunge,.415f*rise-.118f*lunge,.056f*rise+.223f*lunge);
        keeper.Transform=eyes.Transform=At(tilt,pivot,pivot+move);
        // Pull the right hand behind the desk before the cleaver emerges from below.
        var right=wrists[0].Lerp(P(-.983f,.77f,-4.69f),reach);
        right+=Y*(.30f*Sin(reach*PI));
        right=right.Lerp(P(-1.037f,2.277f,-3.81f),lift);
        right+=P(.059f,.054f,-.04f)*stiffen;
        right=right.Lerp(P(.021f,1.618f,-3.298f),swing);
        var left=wrists[1]+P(.14f,0,.096f)*rise;
        var bladeRotation=new Basis(Z,1.73f*(1-lift)+.398f*lift-.62f*swing)
            *new Basis(X,-.315f*lift+2.6f*swing)
            *new Basis(Y,-.3f+.22f*swing);
        hands[0].Visible=t<.86f;
        cleaver.Visible=!hands[0].Visible;
        for(int i=0;i<2;i++)
        {
            V shoulder=keeper.Transform*shoulders[i],wrist=i==0?right:left;
            V elbow=i==0 ? elbows[i].Lerp(P(-1.062f,1.373f,-4.835f),reach)
                .Lerp(P(-1.214f,1.948f,-4.399f),lift).Lerp(P(-.537f,1.711f,-3.88f),swing)
                : elbows[i]+P(.082f,.198f,.042f)*rise;
            if(i==0 && cleaver.Visible) wrist=Grasp(0,bladeRotation,right,elbow);
            uppers[i].Transform=Limb(shoulders[i],elbows[i],shoulder,elbow);
            lowers[i].Transform=Limb(elbows[i],wrists[i],elbow,wrist);
            hands[i].Position=wrist-wrists[i];
        }
        cleaver.Transform=At(bladeRotation,wrists[0],right);

        float push=Ease(0,1.93f);
        float shock=Max(t-2.42f,0);
        V cam=P(.036f*Sin(push*PI),1.563f+.053f*rise,-1.994f-.365f*push);
        cam+=P(.42f*fall,-1.362f*fall+.074f*recoil,.493f*recoil+.738f*fall);
        float jolt=Sin(shock*37)*Exp(-shock*6);
        cam.Y+=.063f*jolt;
        camera.GlobalPosition=ToGlobal(cam);
        camera.Fov=59+10*rise+9*recoil;
        camera.LookAt(ToGlobal(P(-.215f*lift+.217f*swing,1.78f+.584f*rise-.191f*swing+.61f*recoil-1.27f*fall,-4.256f)));
        camera.RotateObjectLocal(Z,.048f*rise-.072f*swing+.19f*jolt-1.34f*fall);
    }
}

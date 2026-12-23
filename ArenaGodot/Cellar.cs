using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using V2=Godot.Vector2;

/// <summary>Walkable undercroft. The vault, furniture and figures are solid geometry.
/// World-space lighting and grain share a deterministic noise texture.</summary>
public partial class Cellar : Node3D
{
    const int Stone=0, Wood=1, Iron=2, Cloth=3, Ink=4, Flame=5, Shine=6, Paving=7, Portcullis=8;
    ShaderMaterial shader;
    Tween gate;
    public void OpenGate(float duration=.7f)
    {
        if(!IsInsideTree() || shader==null || gate!=null) return;
        gate=CreateTween();
        gate.TweenMethod(Callable.From<float>(amount=>shader.SetShaderParameter("gate",amount)),0f,1f,Max(.02f,duration))
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
    }
    const uint Black=0x1a151a, Rust=0x915c40, Brass=0xc5944e, Steel=0x656469, Brick=0x82766a, Bone=0xc5ac81;
    readonly Random rng = new(784);
    readonly List<V> pts=new(), normals=new();
    readonly List<Color> colors=new();
    readonly List<V2> uv=new();
    readonly List<int> ids=new();
    readonly List<V> lights=new();
    readonly List<(V foot,float tall)> fires=new();
    V origin=V.Zero;
    Basis basis=Basis.Identity;
    static readonly V X=V.Right,Y=V.Up,Z=V.Back;
    static V P(float x,float y,float z)=>new(x,y,z);
    float R(float lo,float hi)=>lo+(hi-lo)*rng.NextSingle();
    static V Polar(float a)=>P(Cos(a),Sin(a),0);
    void Frame(float x=0,float z=0,float angle=0){origin=P(x,0,z);basis=new Basis(Y,angle);}
    V World(V p)=>origin+basis*p;
    void Face(V a,V b,V c,V d,uint rgb,int kind=Stone,float depth=1)
    {
        int n=pts.Count;
        V normal=basis*((b-a).Cross(d-a)).Normalized();
        Color col=new Color((rgb<<8)|255);
        col*=depth;
        void Vertex(V p)
        {
            pts.Add(World(p));normals.Add(normal);colors.Add(col);uv.Add(new(kind,0));
        }
        Vertex(a);Vertex(b);Vertex(c);Vertex(d);
        if(c==d && normal==V.Zero) for(int i=n;i<n+4;i++) normals[i]=basis*((b-a).Cross(c-a)).Normalized();
        ids.Add(n);ids.Add(n+1);ids.Add(n+2);
        ids.Add(n);ids.Add(n+2);ids.Add(n+3);
    }
    void Box(float x,float y,float z,float w,float h,float d,uint c,int mat=Iron,float k=1)
    {
        var p=P(x-w*.5f,y-h*.5f,z-d*.5f);
        if(Min(w,Min(h,d))>.03f && mat is not (Ink or Paving)){ Hewn(P(x,y,z),P(w,h,d)*.5f,c,mat,k); return; }
        var a=p+X*w;var b=a+Z*d;var t=p+Z*d;var hY=Y*h;
        Face(p,a,b,t,c,mat,.61f*k);
        Face(p+hY,a+hY,b+hY,t+hY,c,mat,k);
        Face(p,a,a+hY,p+hY,c,mat,k);
        Face(t,b,b+hY,t+hY,c,mat,k);
        Face(p,t,t+hY,p+hY,c,mat,k*.9f);
        Face(a,b,b+hY,a+hY,c,mat,k*.9f);
    }
    // A box with worn edges: six inset faces, twelve chamfers, eight corners.
    void Hewn(V m,V h,uint c,int mat,float k)
    {
        float b=Min(Min(h.X,Min(h.Y,h.Z))*.3f,mat==Stone?.032f:.014f); V Q(int sx,int sy,int sz,int axis){ V p=P(sx*h.X,sy*h.Y,sz*h.Z); for(int a=0;a<3;a++) if(a!=axis) p[a]-=Sign(p[a])*b; return m+p; }
        void Out(V a,V b1,V c1,V d,float s){ if((b1-a).Cross(d-a).Dot((a+c1)*.5f-m)<0)(b1,d)=(d,b1); Face(a,b1,c1,d,c,mat,s*k); }
        foreach(int q in new[]{-1,1})
        {
            Out(Q(q,-1,-1,0),Q(q,1,-1,0),Q(q,1,1,0),Q(q,-1,1,0),.92f); Out(Q(-1,q,-1,1),Q(1,q,-1,1),Q(1,q,1,1),Q(-1,q,1,1),q<0?.61f:1); Out(Q(-1,-1,q,2),Q(1,-1,q,2),Q(1,1,q,2),Q(-1,1,q,2),1);
            foreach(int w in new[]{-1,1})
            {
                Out(Q(q,w,-1,0),Q(q,w,1,0),Q(q,w,1,1),Q(q,w,-1,1),w>0?1.3f:.7f); Out(Q(q,-1,w,0),Q(q,1,w,0),Q(q,1,w,2),Q(q,-1,w,2),1.16f); Out(Q(-1,q,w,1),Q(1,q,w,1),Q(1,q,w,2),Q(-1,q,w,2),q>0?1.3f:.7f);
                foreach(int z in new[]{-1,1}) Out(Q(q,w,z,0),Q(q,w,z,1),Q(q,w,z,2),Q(q,w,z,2),1.1f);
            }
        }
    }
    void Rod(V a,V b,float radius,uint rgb,int mat=Iron,int n=7,float top=-1)
    {
        if(top<0)top=radius;
        if(HeroModels.Enabled && n>4){ SmoothRod(a,b,radius,top,rgb,mat); return; }
        if(n>4 && Max(radius,top)>.02f) n=Max(radius,top)>.12f?Math.Max(n,20):Max(radius,top)>.05f?Math.Max(n,14):Math.Max(n,9);
        var dir=(b-a).Normalized();
        var u=dir.Cross(Abs(dir.Y)<.97f?Y:Z).Normalized();var v=dir.Cross(u);
        V At(int i)=>u*Cos(i*Tau/n)+v*Sin(i*Tau/n);
        V h=u;
        for(int i=1;i<=n;i++)
        {
            V k=At(i);
            Face(a+radius*h,a+radius*k,b+top*k,b+top*h,rgb,mat);
            if(radius>.026f)Face(a,a+h*radius,a+k*radius,a+k*radius,rgb,mat);
            if(top>.026f)Face(b,b+h*top,b+k*top,b+k*top,rgb,mat);
            h=k;
        }
    }
    void Ring(V p,float r,float thickness,uint c,int mat=Iron,int n=24,float arc=Tau)
    {
        if(HeroModels.Enabled && arc==Tau){ Bead(p,r,thickness,c,mat,n); return; }
        for(int i=0;i<n;i++)
        {
            V a=Polar(arc*i/n),b=Polar(arc*(i+1)/n);
            Face(p+a*r,p+b*r,p+b*(r-thickness),p+a*(r-thickness),c,mat);
        }
    }
    void Link(V center,float r,float h,float rot)
    {
        V v=P(Cos(rot),0,Sin(rot));
        if(HeroModels.Enabled){ Hoop(center,v,Y,r*.84f,h*.84f,r*.15f,0x79604f,Iron,44,10); return; }
        V A(float rad)=>v*r*Cos(rad)+Y*h*Sin(rad);
        for(int i=0;i<8;i++)
        {
            V p=A(i*Tau/8),q=A((i+1)*Tau/8);
            Face(center+p,center+q,center+q*.60f,center+p*.6f,i%3==0?Rust:Steel,Iron);
        }
    }
    void Chain(V a,V b,float sag=0)
    {
        int links=(int)((a.DistanceTo(b)+sag)/.117f);
        for(int i=0;i<links;i++)
        {
            float u=(i+.5f)/links;
            V p=a.Lerp(b,u)-Y*(Sin(PI*u)*sag);
            V up=(b-a-Y*(PI*Cos(PI*u)*sag)).Normalized();
            V side=up.Cross(Abs(up.Z)<.89f?Z:X).Normalized().Rotated(up,i%2==0?.26f:1.05f);
            if(HeroModels.Enabled){ Hoop(p,side.Rotated(up,i%2==0?0:.62f),up,.030f,.070f,.0125f,i%5==2?0x7d6450u:0x66594eu,Iron,14,7,2.6f); continue; }
            V Vect(float t)=>side*.048f*Cos(t)+up*.094f*Sin(t);
            for(int j=0;j<8;j++)
            {
                V e=Vect(j*Tau/8),f=Vect((j+1)*Tau/8);
                uint metal=j==2?0xa78969u:0x62574du;
                if(!HeroModels.Enabled){ Face(p+e,p+f,p+f*.56f,p+e*.56f,metal,Iron); continue; }
                // Forged links have a front, a back and an edge.
                V o=side.Cross(up).Normalized()*.012f;
                Face(p+e*.94f+o,p+f*.94f+o,p+f*.62f+o,p+e*.62f+o,metal,Iron,1.1f); Face(p+e*.94f-o,p+f*.94f-o,p+f*.62f-o,p+e*.62f-o,metal,Iron,.8f);
                Face(p+e*.94f+o,p+f*.94f+o,p+f*1.02f,p+e*1.02f,metal,Iron,1.35f); Face(p+e*.94f-o,p+f*.94f-o,p+f*1.02f,p+e*1.02f,metal,Iron,.75f);
                Face(p+e*.62f+o,p+f*.62f+o,p+f*.54f,p+e*.54f,metal,Iron,.55f); Face(p+e*.62f-o,p+f*.62f-o,p+f*.54f,p+e*.54f,metal,Iron,.5f);
            }
        }
    }
    void Cable(V a,V b,float sag,float width,uint col)
    {
        if(HeroModels.Enabled)
        {
            var path=new V[33]; for(int i=0;i<33;i++){ float u=i/32f; path[i]=a.Lerp(b,u)-Y*(Sin(u*PI)*sag); }
            Tube(path,_=>width,col,Iron,8); return;
        }
        var last=a;
        for(int i=1;i<=16;i++)
        {
            float u=i/16f;
            var next=a.Lerp(b,u)-Y*Sin(u*PI)*sag;
            Rod(last,next,width,col,Iron,5);
            last=next;
        }
    }
    void Candle(float x, float y, float z, float h,float w=.045f)
    {
        V foot=P(x,y,z),tip=foot+Y*h;
        if(HeroModels.Enabled)
        {
            Wax(foot,tip,w); for(int i=0;i<4;i++) Drip(tip,w,i,Min(R(.04f,.15f),h*.8f)); Wick(tip,w);
            fires.Add((World(tip+Y*.018f),.17f)); lights.Add(World(tip+Y*.07f)); return;
        }
        Rod(foot,foot+Y*.01f,w*1.63f,Bone,Stone,9);
        Rod(foot,tip,w,0xe0c298,Stone,9);
        for(int i=0;i<4;i++)
        {
            V g=tip+P(Cos(i*1.5f),0,Sin(i*1.5f))*w;
            Rod(g-Y*R(.04f,.15f),g,.012f,0xe5cfaf,Stone,5);
        }
        Rod(tip,tip+Y*.055f,.007f,Black);
        if(HeroModels.Enabled) fires.Add((World(tip+Y*.018f),.17f));
        else
        {
            Rod(tip+Y*.024f,tip+Y*.149f,.029f,0xff942e,Flame,6,.001f);
            Rod(tip+Y*.016f,tip+Y*.097f,.03f,0xfff7a3,Flame,6,.017f);
        }
        lights.Add(World(tip+Y*.07f));
    }
    void Wall()
    {
        for(int i=0;i<15;i++)
        {
            float x=-6;
            while(x<5.998f)
            {
                float dx=Min(6-x,R(.55f,1.21f));
                if(x+dx>5.68f)dx=6-x;
                Box(x+.5f*dx,.17f+i*.34f,-6.075f,dx-.018f,.322f,R(.16f,.24f),Brick,Stone,R(.58f,.96f));
                x+=dx;
            }
        }
        Box(0,2.5f,-6.21f,12,5,.13f,Black);
        for(int i=-1;i<=1;i+=2)
        {
            Box(i*5.68f,2.5f,-5.75f,.55f,5,.50f,0x464244,Stone);
            Box(i*5.68f,.38f,-5.68f,.7f,.76f,.75f,Brick,Stone);
        }
        Box(0,.22f,-5.9f,12,.42f,.27f,0x68625b,Stone);
        Box(0,3.73f,-5.82f,12,.28f,.31f,0x504a42,Stone);
        for(int side=-1;side<=1;side+=2)
        {
            float x=3.94f*side;
            Box(x,1.93f,-5.91f,2.16f,2.68f,.09f,0x0b0c10,Ink);
            for(int i=-5;i<=5;i++)
            {
                float u=x+i*.198f;
                Rod(P(u,.59f,-5.81f),P(u,3.31f,-5.81f),.039f,Steel);
            }
            for(int i=0;i<3;i++)
                Box(x,.59f+1.34f*i,-5.776f,2.26f,.1f,.12f,Steel);
            Box(x,.54f,-5.76f,2.46f,.16f,.46f,Brick,Stone);
            Rod(P(2.51f*side,.1f,-5.71f),P(2.51f*side,5,-5.71f),.118f,Rust);
            for(int i=0;i<4;i++)
                Rod(P(2.51f*side,i*1.4f,-5.71f),P(2.51f*side,i*1.4f+.095f,-5.71f),.155f,Steel);
        }
    }
    void Architecture()
    {
        Box(0,-.08f,0,12.2f,.12f,12.2f,Black);
        for(int x=-6;x<6;x++)for(int z=-6;z<6;z++)
           Box(x+.5f,-.037f,z+.5f,.985f,.075f,.985f,0x686662,Paving,R(.75f,1.05f));
        Box(0,5,0,13,.32f,13,0x3f3736,Stone);
        for(int i=-2;i<=2;i++)
        {
            float z=2.3f*i;
            Box(0,4.52f,z,12,.44f,.23f,Steel);
            Box(0,4.29f,z,12,.06f,.34f,Steel);
        }
        for(int i=0;i<4;i++)
        {
            float x=-3.8f+i*1.4f;
            Rod(P(x,4.12f,-6),P(x,4.12f,6),.107f,Rust);
            for(int k=-2;k<=2;k++)Rod(P(x,4.12f,k*2.3f-.11f),P(x,4.12f,k*2.3f+.11f),.14f,Steel);
        }
        for(int side=0;side<3;side++)
        {
            Frame(0,0,side*(PI/2));Wall();
            for(int i=0;i<3;i++)Cable(P(-6,4.13f,-5.03f+i*.1f),P(6,4.22f,-4.8f),R(.42f,.84f),R(.018f,.04f),Black);
            for(int i=-1;i<=1;i+=2)
            {
                float x=i*R(2.26f,3.52f);
                Chain(P(x,4.48f,-4.84f),P(x,1.9f,-4.84f));
                Link(P(x,1.79f,-4.84f),.127f,.14f,.44f);
                Chain(P(i*5.7f,3.85f,-5.34f),P(i*1.97f,4.3f,-5.26f),1.4f);
            }
        }
        Frame();
        for(int i=0;i<100;i++)
        {
            float x=R(-5.88f,5.68f),z=R(-5.6f,5.69f);
            if(rng.NextSingle()<.7f && Max(Abs(x),Abs(z))<4)x=Sign(x)*R(4,5.74f);
            float w=R(.016f,.188f);
            var a=P(x,.003f,z);
            if(i%3!=0)
            {
                Box(x,.13f*w,z,w,.2f*w,w*.73f,Brick,Stone,R(.5f,.85f));
                continue;
            }
            V b=P(w,0,w*.32f),c=P(-w*.34f,0,w*1.3f);
            Face(a,a+b,a+b+c+Y*.008f,a+c,Bone,Stone,R(.44f,.78f));
        }
        for(int i=-1;i<=1;i+=2)
        {
            float x=i*2.15f;
            for(int j=-2;j<3;j++)
            {
                Box(x,.002f,j*2,.32f,.012f,1.97f,Black,Ink);
                for(int k=0;k<16;k++)
                    Box(x,.018f,j*2-.923f+k*.123f,.314f,.021f,.051f,Steel);
            }
        }
        // A rusted drain and chained sewer hatch in the return wall.
        Frame(0,0,PI);
        Box(0,1.35f,-5.755f,3.54f,2.72f,.22f,0x352d27);
        for(int j=-4;j<=4;j++)Box(j*.37f,1.36f,-5.6f,.338f,2.66f,.136f,0x715035,Wood);
        for(int j=0;j<3;j++)Box(0,.27f+j*1.09f,-5.5f,3.44f,.16f,.08f,Steel);
        Chain(P(-1.78f,2.42f,-5.44f),P(1.8f,.62f,-5.44f),.37f);
        Chain(P(1.78f,2.42f,-5.42f),P(-1.8f,.62f,-5.42f),.39f);
        Frame();
    }

    // Angular folds on the hood follow the collector's breathing in the vertex shader.
    void DebtKeeper()
    {
        Frame(0,-4.76f);
        const uint Fabric=0x352329;
        void Robe(V a,V b,V c,V d,int i) => Face(a,b,c,d,Fabric,Cloth,i%3==0?.72f:1f);
        V[] levels={P(0,.36f,0), P(0,1.06f,0),P(0,1.58f,.07f),P(0,1.84f,.12f),P(.02f,2.03f,.19f),P(.03f,2.52f,.13f),P(.02f,2.68f,.07f),P(-.09f,2.77f,.02f)};
        float[] rx={.8f,.7f,.92f,.72f,.43f,.37f,.244f,.01f};
        float[] rz={.37f,.37f,.4f,.46f,.4f,.37f,.26f,.04f};
        V Fold(int i,int j)
        {
            float a=i*Tau/24;
            return levels[j]+P(rx[j]*Cos(a),0,rz[j]*Sin(a))*(i%2==0?1:.89f);
        }
        for(int i=0;i<24;i++)
        for(int j=0;j<levels.Length-1;j++)Robe(Fold(i,j),Fold(i+1,j),Fold(i+1,j+1),Fold(i,j+1),i);
        V Rim(int i,float r,float z)
        {
            V d=Polar(Tau*i/18);
            return P(d.X*.39f*r*(1-.35f*d.Y),2.17f+d.Y*.48f*r+Max(0,d.Y-.62f)*.22f,z+.065f*d.Y+.035f*d.X);
        }
        for(int i=0;i<18;i++)
        {
            Robe(Rim(i,1.03f,.452f),Rim(i+1,1.03f,.452f),Rim(i+1,.87f,.704f),Rim(i,.87f,.704f),i);
            Face(Rim(i,.87f,.704f),Rim(i+1,.87f,.704f),Rim(i+1,.812f,.715f),Rim(i,.812f,.715f),0x917250,Cloth);
            Face(Rim(i,.812f,.714f),Rim(i+1,.812f,.714f),P(0,2.13f,.618f),P(0,2.13f,.618f),0x020103,Ink);
        }
        for(int side=-1;side<=1;side+=2)
        {
            int s=side;
            for(int j=0;j<6;j++)
            {
                float root=(.36f+j*.014f)*s;
                V a=P(root,2.26f-j*.074f,.5f-j*.01f);
                V b=P(root+s*(.211f-j*.012f),1.952f-j*.059f,.25f+j*.04f);
                V c=P(root+s*(.487f+j*.017f),1.61f-j*.033f,.31f+j*.045f);
                V d=P(root+s*(.535f+j*.018f),1.39f-j*.049f,.52f+j*.031f);
                V fall=P(.01f*s,-.10f,.012f);
                Face(a,b,b+fall,a+fall,0x6f3924,Cloth,j%2==0?.56f:1f);
                Face(b,c,c+fall,b+fall,0x72281a,Cloth,j%2==0?.64f:1f);
                Face(c,d,c+fall*1.8f,c+fall*1.8f,0x71271f,Cloth,j%2==0?.82f:1f);
            }
            Box(s*.118f,2.184f,.713f,.053f,.033f,.02f,0xa50000,Shine);
            Box(s*.118f,2.185f,.727f,.023f,.034f,.005f,0xff4422,Shine);
            for(int i=0;i<2;i++)
                Cable(P(0,1.41f-.12f*i,.48f),P(s*.564f,1.84f,.37f),.048f,.012f,Brass);
            for(int j=0;j<13;j++)
            {
                float u=j/12f;
                V p=P(.564f*s*u,1.28f+.56f*u-.05f*Sin(u*PI),.482f-.112f*u);
                Rod(p-Y*.022f,p+Y*.022f,.024f,Brass,Iron,6);
            }
        }
        Ring(P(0,1.4f,.49f),.105f,.038f,Brass);
        Rod(P(0,1.4f,.487f),P(0,1.4f,.50f),.048f,0x980905,Shine);
        keeper=Commit("Collector",shader);
        for(int s=-1;s<=1;s+=2)
        {
            int n=s<0?0:1;
            V shoulder=P(s*.57f,1.61f,.15f),elbow=P(s*.9f,1.28f,.58f),wrist=P(s*.67f,1.202f,1.048f);
            // His left hand lies on the lid of the pawn chest instead of passing through it.
            if(HeroModels.Enabled && s>0){ elbow=P(.93f,1.41f,.50f);wrist=P(.80f,1.414f,.968f); }
            shoulders[n]=World(shoulder); elbows[n]=World(elbow); wrists[n]=World(wrist);
            Rod(shoulder,elbow,.355f,Fabric,Cloth,10,.23f);
            uppers[n]=Commit($"Sleeve{n}",shader);
            Rod(elbow,wrist,.255f,Fabric,Cloth,12,.173f);
            Rod(wrist-Z*.048f,wrist,.184f,Brass,Iron,12,.18f);
            lowers[n]=Commit($"Cuff{n}",shader);
            V palm=wrist-X*s*.039f+Z*.13f-Y*.018f;
            Rod(wrist,palm,.079f,0x937364,Stone,7,.118f);
            // Knuckles and finger joints wrap the near edge of the ledger.
            for(int i=-2;i<=2;i++)
            {
                V a=palm+X*.047f*i;
                V b=a+P(i*.026f,.009f,.102f);
                V c=b+P(i*.018f,-.056f,.156f-.03f*Abs(i));
                V d=c+P(i*.005f,-.056f,.055f);
                Rod(a,b,.03f,0x947360,Stone,6,.026f);
                Rod(b,c,.025f,0xb29275,Stone,6,.022f);
                Rod(c,d,.024f,0xb29275,Stone,6,.011f);
                Rod(d,d+P(0,-.021f,.018f),.015f,Black,Iron,5,.002f);
            }
            hands[n]=Commit($"Claws{n}",shader);
        }
        DressKeeper();
        Frame();
    }
    void Desk()
    {
        Frame();
        // Rusty balance seal and halo of iron spikes behind the hood.
        V seal=P(0,2.17f,-5.69f);
        Rod(seal-Z*.23f,seal,.1f+1.42f,0x401816,Wood,36);
        for(int j=0;j<4;j++)Ring(seal+Z*.041f,1.52f-j*.114f,j%2==0?.05f:.033f,j%2==0?0xb62d11u:Brass,j%2==0?Shine:Iron,48);
        for(int i=0;i<28;i++)
        {
            V ray=Polar(i*Tau/28f);
            Rod(seal+Z*.085f+ray*.696f,seal+Z*.085f+ray*1.398f,.014f,0xb34a21,Shine,5,.034f);
            Rod(seal+Z*.076f+ray*1.49f,seal+Z*.076f+ray*(i%2==0?1.92f:1.78f),.086f,Steel,Iron,5,.001f);
        }
        for(int i=-1;i<=1;i+=2)
        {
            if(!HeroModels.Enabled)Box(1.64f*i,.46f,-3.87f,.22f,.94f,1.09f,0x634330,Wood);
            for(int j=0;j<3 && !HeroModels.Enabled;j++)
            {
                float y=1.165f+j*.094f;
                Box(i*1.44f,y,-4.15f,.45f,.078f,.36f,0x572424,Wood);
                Box(i*1.44f,y,-4.128f,.41f,.051f,.37f,0xe1c79e,Stone);
            }
            Candle(i*1.49f,1.395f,-4.17f,.32f);
            Candle(i*1.58f,1.09f,-3.55f,.47f,.058f);
            Candle(i*1.73f,1.09f,-3.59f,.26f);
            Candle(i*1.33f,1.09f,-3.48f,.19f);
            for(int j=0;j<10;j++)
            {
                float x=i*(.997f+R(0,.29f)),z=R(-4.2f,-3.29f);
                int h=rng.Next(1,10);
                if(HeroModels.Enabled)continue;
                for(int a=0;a<h;a++)
                {
                    V p=P(x,1.09f+a*.021f,z);
                    Rod(p,p+Y*.018f,.053f,Brass,Iron,10);
                }
            }
            for(int j=0;j<12;j++)
            {
                V p=P(i*R(.16f,1.76f),1.092f,R(-3.52f,-3.25f));
                if(HeroModels.Enabled)continue;
                Rod(p,p+Y*.014f,.037f,0xffc460,Iron,9);
            }
            if(!HeroModels.Enabled)Box(1.734f*i,.533f,-3.212f,.092f,.99f,.034f,0x7e6443);
            for(int j=0;j<7 && !HeroModels.Enabled;j++)
            {
                V nail=P(i*1.733f,.12f+j*.142f,-3.17f);
                Rod(nail-Z*.03f,nail,.022f,Brass,Iron,7);
            }
            if(!HeroModels.Enabled)Box(i*.86f,.5f,-3.31f,.072f,.58f,.12f,Steel);
            if(!HeroModels.Enabled)Chain(P(i*1.734f,.925f,-3.186f),P(i*.47f,.93f,-3.19f),.25f);
            for(int j=0;j<4;j++)
                Candle(i*R(1.8f,2.25f),0,-3.16f+R(-.13f,.27f),R(.22f,.5f),.078f);
        }
        if(HeroModels.Enabled)
        {
            Put(LenderDesk.Desk(),P(0,0,-3.81f));Put(LenderDesk.Ledger(),P(LedgerAt.X,1.0945f,LedgerAt.Z));Put(LenderDesk.Notes(),P(BundleAt.X,1.0945f,BundleAt.Z));
            Put(LenderDesk.Inkwell(),P(.64f,1.090f,-4.07f),.25f);Put(Treasure.Chest(),P(ChestAt.X,1.09f,ChestAt.Z));
            return;
        }
        for(int j=0;j<5;j++)
            Box(0,.994f,-3.32f-j*.247f,3.8f,.19f,.241f,0x785035,Wood,R(.87f,1));
        for(int j=0;j<19;j++)
            Box((j-9)*.19f,.48f,-3.4f,.185f,.83f,.108f,0x674530,Wood,R(.69f,1));
        for(int i=-1;i<=1;i+=2)
        {
            Box(i*1.73f,.55f,-3.3f,.133f,.94f,.164f,Steel);
            Box(0,.49f+.35f*i,-3.31f,3.58f,.12f,.13f,0x412820,Wood);
        }
        Rod(P(0,.51f,-3.27f),P(0,.51f,-3.222f),.356f,Steel,Iron,24);
        Ring(P(0,.51f,-3.214f),.31f,.028f,Brass);
        Ring(P(0,.63f,-3.208f),.13f,.027f,0xc25028,Shine);
        Ring(P(0,.39f,-3.208f),.13f,.027f,0xc25028,Shine);
        DeskSet();
    }

    // The working things on the desk, modelled: the open ledger (its pages are
    // written by the game on top), a tied bundle of renewal notes, a pawn chest
    // whose lid is a separate hinged part, an inkwell with a quill and a blotter.
    public const float LedgerTop=1.166f, BundleTop=1.162f, ChestTop=1.352f;
    public static readonly V LedgerAt=P(0,0,-3.74f), BundleAt=P(-.8f,0,-3.7f), ChestAt=P(.8f,0,-3.7f);
    void DeskSet()
    {
        // Leather blotter under everything.
        Box(0,1.092f,-3.62f,1.9f,.006f,.92f,0x2b1d17,Cloth);
        // Ledger: leather boards, two thick page blocks and a sunk spine.
        V l=LedgerAt;
        Box(l.X,1.105f,l.Z,.95f,.026f,.73f,0x5a1d19,Wood);
        Box(l.X,1.105f,l.Z-.366f,.95f,.03f,.012f,0x3c120f,Wood);
        for(int i=-1;i<=1;i+=2)
        {
            Box(l.X+i*.222f,1.14f,l.Z,.436f,.048f,.664f,0xdcc9a2,Stone);
            // Page edges: thin darker lines on the outer side.
            for(int j=0;j<4;j++)Box(l.X+i*.441f,1.124f+j*.011f,l.Z,.004f,.003f,.66f,0x9c8763,Stone);
            Box(l.X+i*.46f,1.112f,l.Z-.3f,.03f,.02f,.06f,Brass);
            Box(l.X+i*.46f,1.112f,l.Z+.3f,.03f,.02f,.06f,Brass);
        }
        Box(l.X,1.15f,l.Z,.014f,.036f,.664f,0x2a0f0c,Wood);
        Box(l.X+.06f,1.108f,l.Z+.38f,.035f,.004f,.12f,0x9a1010,Cloth);
        // Inkwell and quill beside the ledger.
        V ink=P(.62f,1.092f,-4.05f);
        Rod(ink,ink+Y*.075f,.05f,0x101418,Iron,10);
        Rod(ink+Y*.075f,ink+Y*.095f,.022f,Brass,Iron,8);
        Rod(ink+Y*.09f,ink+P(.16f,.34f,.1f),.008f,0xe8e0d0,Stone,5);
        for(int k=0;k<6;k++){V q=ink+P(.16f,.34f,.1f)*(.45f+k*.09f);Rod(q,q+P(.05f,-.02f,.03f),.012f,0xf2ece0,Stone,4);}
        // The bundle of notes: five sheets, red twine crossed, a wax seal.
        V b=BundleAt;
        for(int i=0;i<5;i++)
            Box(b.X+R(-.012f,.012f),1.097f+i*.012f,b.Z+R(-.01f,.01f),.3f,.01f,.21f,i%2==0?0xe5d6b2u:0xd5c49cu,Stone);
        Box(b.X,1.157f,b.Z,.312f,.008f,.022f,0x8e1414,Cloth);
        Box(b.X,1.157f,b.Z,.022f,.008f,.222f,0x8e1414,Cloth);
        Rod(P(b.X,1.158f,b.Z),P(b.X,1.168f,b.Z),.035f,0xa01818,Shine,12);
        // The pawn chest body; the lid is built apart so it can open.
        V c=ChestAt;
        Box(c.X,1.19f,c.Z,.36f,.2f,.26f,0x4a2c1c,Wood);
        Box(c.X,1.287f,c.Z,.33f,.004f,.23f,0x0e0908,Wood);
        for(int i=-1;i<=1;i+=2)Box(c.X+i*.12f,1.19f,c.Z,.03f,.205f,.265f,Steel);
        Box(c.X,1.24f,c.Z+.133f,.07f,.08f,.012f,Brass);
        Box(c.X,1.23f,c.Z+.14f,.018f,.03f,.004f,Black);
        Box(c.X,1.096f,c.Z,.38f,.012f,.28f,0x2b1810,Wood);
    }
    public MeshInstance3D PawnLid;
    void ChestLid()
    {
        V c=ChestAt;
        if(HeroModels.Enabled){PawnLid=Put(Treasure.ChestLid(),P(c.X,1.29f,c.Z-.13f));return;}
        Frame();
        // Local to the hinge on the chest's back edge; +Z runs to the front.
        Box(0,.025f,.13f,.37f,.05f,.27f,0x5a3420,Wood);
        Box(0,.055f,.13f,.3f,.012f,.2f,0x4a2c1c,Wood);
        for(int i=-1;i<=1;i+=2)Box(i*.12f,.027f,.13f,.032f,.056f,.275f,Steel);
        Box(0,.0f,.268f,.07f,.05f,.012f,Brass);
        PawnLid=Commit("Pawn lid",shader);
        PawnLid.Position=P(c.X,1.29f,c.Z-.13f);
    }
    public void ShowHands(bool on)
    {
        foreach(var h in hands)if(h!=null)h.Visible=on;
        foreach(var h in lowers)if(h!=null)h.Visible=on;
    }

    void Vendor()
    {
        if(HeroModels.Enabled){SlotIdol();return;}
        Frame(-5.25f,-.8f,PI*.5f);
        Box(0,1.357f,0,2.28f,2.66f,1.357f,0xa12c27);
        Box(0,1.357f,.698f,2.11f,2.46f,.061f,0x350e12);
        for(int i=-1;i<=1;i+=2)
        {
            Box(i*1.073f,1.356f,.706f,.055f,2.58f,.06f,Brass);
            Box(i*1.15f,1.354f,0,.066f,2.48f,1.13f,0x781512);
            for(int j=0;j<10;j++)
                Box(i*1.19f,.354f+j*.082f,0,.019f,.04f,.86f,0x221a19);
        }
        Box(0,2.37f,.749f,1.89f,.392f,.05f,0xd33019,Shine);
        for(int i=-1;i<=1;i+=2)
            for(int j=0;j<3;j++) Box(i*.62f,2.37f+j*.066f-.07f,.786f,.42f-.04f*Abs(j-1),.025f,.011f,0xffcd57,Shine);
        Ring(P(0,2.37f,.79f),.16f,.048f,0xffce70,Shine);
        for(int i=-1;i<=1;i+=2)Rod(P(-.32f,2.37f+i*.15f,.784f),P(.32f,2.37f-i*.15f,.784f),.034f,Black,Ink);
        Box(-.194f,1.386f,.744f,1.47f,1.41f,.022f,Black,Ink);
        for(int j=0;j<3;j++)
        {
            float y=.7f+j*.469f;
            Box(-.194f,y,.8f,1.47f,.078f,.116f,Steel);
            // Cards and gifts three abreast, black-market bottles two.
            int cols=j==0?2:3;
            for(int i=0;i<cols;i++)
            {
                float x=-.929f+1.47f/cols*(i+.5f);
                V p=P(x,y+.046f,.796f);
                uint glow=j==0?0xcd250fu:j==1?0x5c9585u:0xb68623u;
                if(j==0)
                {
                    Rod(p,p+Y*.159f,.084f,glow,Shine,8);
                    Rod(p+Y*.159f,p+Y*.21f,.084f,glow,Shine,8,.035f);
                    Rod(p+Y*.21f,p+Y*.28f,.036f,Brass);
                    Box(x,y+.136f,.885f,.075f,.028f,.01f,Bone);
                    Box(x,y+.136f,.892f,.029f,.087f,.01f,Bone);
                    Box(x-.044f,y+.157f,.874f,.01f,.094f,.008f,0xff7b51,Shine);
                }
                else
                {
                    Box(x,y+.22f,.787f,.184f,.288f,.035f,glow,Shine);
                    Box(x,y+.22f,.814f,.163f,.267f,.035f,Black);
                    Ring(P(x,y+.218f,.839f),.069f,.02f,glow,Shine,5+i);
                    Box(x,y+.099f,.839f,.136f,.017f,.02f,Brass);
                }
            }
        }
        Box(.763f,1.58f,.77f,.34f,.9f,.08f,0xb66c3f);
        for(int i=0;i<11;i++)
        {
            float x=-1.07f+i*.214f;
            Rod(P(x,2.638f,.673f),P(x,2.638f,.72f),.017f,Steel);
            Rod(P(x,.151f,.673f),P(x,.151f,.72f),.019f,Steel);
            Box(x*.793f,.384f,.862f,.037f,.19f,.016f,Steel);
        }
        Box(.763f,1.83f,.824f,.051f,.24f,.042f,Black,Ink);
        for(int i=0;i<3;i++)Box(.763f,1.55f-.15f*i,.83f,.231f,.07f,.049f,i==1?0xffbb55u:0xd02014u,Shine);
        Box(0,.38f,.777f,1.867f,.33f,.087f,Steel);
        Box(0,.38f,.827f,1.76f,.204f,.057f,Black,Ink);
        Rod(P(.76f,.86f,.819f),P(.76f,1.12f,1.026f),.032f,Brass);
        Rod(P(.64f,1.12f,1.026f),P(.88f,1.12f,1.026f),.054f,0xd62915);
        for(int i=0;i<3;i++)Cable(P(0,4.49f,.45f),P(-.45f+i*.37f,2.63f,-.1f),R(.1f,.31f),.04f,Black);
        Frame();
    }
    void ExitStairs()
    {
        Frame(6,-.8f,-PI*.5f);
        // Tunnel axis local -Z, facing the room.
        Box(-3.27f,2.51f,-.13f,3.85f,5.04f,.21f,Brick,Stone);
        // The two doors on this wall share masonry, not a backdrop.
        // Local x 2.90..5.20 is the prison passage at world z 2.10..4.40.
        Box(2.12f,2.51f,-.13f,1.56f,5.04f,.21f,Brick,Stone);
        Box(6,2.51f,-.13f,1.6f,5.04f,.21f,Brick,Stone);
        Box(4.05f,4.01f,-.13f,2.30f,2.04f,.21f,Brick,Stone);
        Box(0,4.38f,-.13f,2.71f,1.38f,.213f,Brick,Stone);
        for(int i=-1;i<=1;i+=2)
        {
            Box(i*1.484f,2.41f,-.936f,.234f,4.81f,1.883f,Brick,Stone);
            for(int j=0;j<7;j++)Box(i*1.52f,.17f+j*.325f,.123f,.365f,.307f,.54f,Brick,Stone,R(.74f,1));
            Box(i*1.57f,2.26f,.13f,.56f,.14f,.59f,0xa89378,Stone);
            Rod(P(i*1.9f,.1f,.12f),P(i*1.9f,4.78f,.12f),.085f,Rust);
            Candle(i*1.634f,0,.489f,.7f,.107f);
            Candle(i*1.45f,0,.512f,.48f,.074f);
        }
        for(int i=0;i<16;i++)
        {
            V c=P(0,2.31f,.34f);
            V a=Polar(i*PI/16+.008f),b=Polar((i+1)*PI/16-.008f);
            if(HeroModels.Enabled)
            {
                // Solid stones over a dark backing, so no light leaks between them.
                Wedge(c+a*1.36f,c+b*1.36f,c+b*1.74f,c+a*1.74f,.36f,Brick,R(.7f,1.03f));
                for(int q=0;q<4;q++)
                {
                    V d=Polar((i+q*.25f)*PI/16),e=Polar((i+q*.25f+.25f)*PI/16);
                    V Edge(V o)=>c-Z*.29f+o*Min(1.86f/Max(Abs(o.X),.001f),2f/Max(o.Y,.001f));
                    Face(c-Z*.29f+d*1.38f,c-Z*.29f+e*1.38f,Edge(e),Edge(d),Brick,Stone,.5f); Face(c+d*1.375f-Z*.03f,c+e*1.375f-Z*.03f,c+e*1.375f-Z*1.15f,c+d*1.375f-Z*1.15f,Brick,Stone,.6f);
                }
                continue;
            }
            Face(c+a*1.36f,c+b*1.36f,c+b*1.74f,c+a*1.74f,Brick,Stone,R(.7f,1.03f));
            Face(c+a*1.36f,c+b*1.36f,c+b*1.36f-Z*1.15f,c+a*1.36f-Z*1.15f,Brick,Stone);
            Face(c+a*1.705f-Z*.39f,c+b*1.705f-Z*.39f,P(b.X*1.76f,4.19f,-.05f),P(a.X*1.76f,4.19f,-.05f),Brick,Stone);
        }
        for(int i=-6;i<=6;i++)
        {
            float x=i*.199f;
            Rod(P(x,.07f,.1f),P(x,2.31f+Sqrt(1.83f-x*x),.1f),.043f,Steel,Portcullis);
            Rod(P(x,.242f,.1f),P(x,.036f,.1f),.071f,Steel,Portcullis,5,.001f);
            for(int j=0;j<3;j++)Rod(P(x,.19f+j*1.03f,.16f),P(x,.19f+j*1.03f,.205f),.031f,Rust,Portcullis);
        }
        for(int i=0;i<3;i++)Box(0,.19f+i*1.03f,.128f,2.701f,.102f,.085f,Steel,Portcullis);
        // Stop the illuminated stairwell at the dividing wall. The old
        // staircase extended several metres into the north row of cells.
        Box(0,4.51f,-.92f,3.28f,.19f,1.88f,Steel,Stone);
        for(int i=0;i<5;i++)Box(0,i*.18f,-.167f-i*.364f,2.75f,.22f,.36f,Brick,Stone);
        Box(0,2.5f,-1.809f,2.77f,5,.134f,0xfc7924,Shine);
        Frame();
    }
    void Lamp(float x,float z,float y)
    {
        V root=P(x,y,z);
        if(HeroModels.Enabled){ HangingLamp(root,4.9f); lights.Add(root-Y*.105f); return; }
        Rod(root,root+Y*(4.9f-y),.018f,Steel);
        Rod(root,root+Y*.275f,.437f,0x392a22,Iron,16,.094f);
        Rod(root-Y*.04f,root,.409f,0xffbf73,Shine,16);
        Rod(root-Y*.118f,root,.081f,0xffdd8f,Shine);
        lights.Add(root-Y*.105f);
    }
    MeshInstance3D Commit(string name,ShaderMaterial mat)
    {
        if(name=="Fire glow" && fires.Count>0){ AddChild(HeroFlames.Make(fires)); fires.Clear(); }
        var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=pts.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=ids.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        var part=new MeshInstance3D {Name=name,Mesh=mesh,MaterialOverride=mat,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        AddChild(part);
        pts.Clear();normals.Clear();colors.Clear();uv.Clear();ids.Clear();
        return part;
    }
    public override void _Ready()
    {
        Architecture();
        Desk();
        Vendor();
        ExitStairs();
        Lamp(0,-3.39f,3.162f);
        Lamp(.5f,3.37f,3.446f);
        var noise=new byte[256*256*3];
        rng.NextBytes(noise);
        using var image=Image.CreateFromData(256,256,false,Image.Format.Rgb8,noise);
        shader=new ShaderMaterial{Shader=GD.Load<Shader>("res://CellarArt/Vault.gdshader")};
        var grain=ImageTexture.CreateFromImage(image);
        shader.SetShaderParameter("grain",grain);
        Commit("Debt hall",shader);
        ChestLid();CommitMoney();
        DebtKeeper();
        PrisonWing(grain);
        var heat=new ShaderMaterial{Shader=GD.Load<Shader>("res://CellarArt/Heat.gdshader")};
        foreach(var l in lights)
        {
            bool eye=l.Y>2f && l.Y<2.4f;
            float size=eye?.12f:l.Y>2.5f?.744f:.317f;
            int idx=pts.Count;
            Face(l-X*size-Y*size,l+X*size-Y*size,l+X*size+Y*size,l-X*size+Y*size,eye?0xff1303u:0xff7824u);
            for(int j=0;j<4;j++)uv[idx+j]=new(j==0||j==3?-1:1,j<2?-1:1);
        }
        Commit("Fire glow",heat);
        for(int s=-1;s<=1;s+=2)
        {
            V p=P(s*.118f,2.18f,-4.023f);
            int idx=pts.Count;
            Face(p-X*.12f-Y*.12f,p+X*.12f-Y*.12f,p+X*.12f+Y*.12f,p-X*.12f+Y*.12f,0xff1303);
            for(int j=0;j<4;j++)uv[idx+j]=new(j==0||j==3?-1:1,j<2?-1:1);
        }
        eyes=Commit("Collector gaze",heat);
        pts.TrimExcess();normals.TrimExcess();colors.TrimExcess();uv.TrimExcess();ids.TrimExcess();
    }
}

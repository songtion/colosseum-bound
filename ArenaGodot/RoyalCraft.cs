using Godot;
using static System.MathF;
using V = Godot.Vector3;
using Part = Gladiator.MeshPart;

// Separate moving parts, but a single draw call for all fixed details on a part.
// Use the actors' metal, wear, skin and self-lit vertex flags in both locations.
internal sealed class RoyalCraft
{
    public const uint Night=0x100e16, Cloth=0x261723, Silk=0x501525, Wine=0x842633,
        Stone=0x514a47, Wood=0x653927, Leather=0x39211c, Bone=0xe1c598,
        Iron=0x02342e34, Steel=0x02686264, Silver=0x02c0b4a1, Brass=0x02ae6b31,
        Gold=0x02edb85e, Pale=0x02ffe2a4, Coal=0x01140806, Hot=0x01ff9532, Ember=0x01ffd685;
    public static readonly V X=V.Right,Y=V.Up,Z=V.Back;
    public static V P(float x,float y,float z)=>new(x,y,z);
    public static V Circle(float a)=>X*Cos(a)+Y*Sin(a);
    readonly ShaderMaterial metal=Gladiator.PartFinish();

    public static Node3D Group(Node3D parent,string name,V at=default)
    {
        var node=new Node3D{Name=name,Position=at};
        parent.AddChild(node);
        return node;
    }
    public MeshInstance3D Put(Node3D parent,string name,Part part,V at=default)
    {
        var mesh=new MeshInstance3D{Name=name,Position=at,Mesh=part.Bake(),MaterialOverride=metal,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(mesh);
        if(part.Fires.Count>0) mesh.AddChild(HeroFlames.Make(part.Fires));
        return mesh;
    }
    public static void Bar(Part m,V a,V b,float r,uint tint,int n=7)=>m.Tube(a,b,r,r,tint,n);
    public static void Stud(Part m,V p,float r,uint tint)=>m.Orb(p,V.One*r,tint,6,3);
    public static void Beam(Part m,float x,float y,float z,float w,float h,float d,uint tint)
        =>m.Box(P(x,y,z),P(w,h,d),tint);
    public static void Loop(Part m,V p,V axis1,V axis2,float radius,uint tint,int sides=16)
    {
        if(HeroModels.Enabled){ m.Hoop(p,axis1,axis2,radius,tint,sides); return; }
        V prev=p+axis1;
        for(int i=1;i<=sides;i++)
        {
            float a=Tau*i/sides;
            V next=p+axis1*Cos(a)+axis2*Sin(a);
            Bar(m,prev,next,radius,tint,5);
            prev=next;
        }
    }
    public static void Chain(Part m,V a,V b,float dip,float size=.072f)
    {
        int count=System.Math.Max(2,(int)((a.DistanceTo(b)+dip)/(size*1.28f)));
        V At(float t)=>a.Lerp(b,t)-Y*(dip*Sin(PI*t));
        for(int i=0;i<count;i++)
        {
            V v=At((i+1f)/count)-At((float)i/count),axis=v.Normalized();
            V u=axis.Cross(Abs(axis.Z)<.93f?Z:X).Rotated(axis,i%2==0?.12f:1.54f).Normalized();
            if(HeroModels.Enabled){ m.Hoop(At((i+.5f)/count),v*.79f,u*size*.47f,size*.145f,i%4==0?Brass:Steel,8,2.6f); continue; }
            Loop(m,At((i+.5f)/count),v*.81f,u*size*.55f,size*.153f,i%4==0?Brass:Steel,8);
        }
    }
    public static void Diamond(Part m,V center,float width,float height,uint color)
    {
        V tip=center+Z*(width*.46f);
        for(int i=0;i<4;i++)
        {
            V A(int k)=>center+P(width*Cos(k*PI/2),height*Sin(k*PI/2),0);
            m.Tri(A(i),A(i+1),tip,color);
        }
    }
    public static void Seal(Part m,V p,float r)
    {
        Bar(m,p-Z*.025f,p,r,Iron,16);
        Loop(m,p,.91f*r*X,.91f*r*Y,.067f*r,Gold);
        for(int i=0;i<12;i++)
        {
            V a=Circle(i*Tau/12),b=Circle((i+.5f)*Tau/12);
            m.Tri(p+a*r*.7f,p+b*r*1.15f,p+Circle((i+1)*Tau/12)*r*.7f,Brass);
        }
        Bar(m,p,p+Z*.015f,r*.74f,Wine,12);
        Beam(m,p.X,p.Y,p.Z+.024f,r*.18f,r*1.04f,.022f,Gold);
        foreach(int s in new[]{-1,1})Beam(m,p.X,p.Y+s*r*.48f,p.Z+.024f,r*.56f,r*.105f,.022f,Pale);
    }
    public static void Candle(Part m,V at,float h)
    {
        Bar(m,at,at+Y*.024f,.091f,Brass,10);
        var t=at+Y*h;
        m.Tube(at,t,.051f,.045f,Bone);
        for(int i=0;i<4;i++)
        {
            V edge=t+P(Cos(i*1.61f),0,Sin(i*1.61f))*.046f;
            m.Tube(edge,edge-Y*(.06f+.024f*i),.014f,.006f,Bone,5);
        }
        Bar(m,t,t+Y*.04f,.006f,Night);
    }
    public static void Fire(Part p,V at,float size)
    {
        var waist=at+Y*(size*.27f);
        if(HeroModels.Enabled){ p.Fires.Add((at,size*1.12f)); return; }
        p.Tube(at,waist,.03f*size,.20f*size,Hot,7);
        p.Tube(waist,at+P(.08f,1,0)*size,.2f*size,0,Hot,7);
        p.Tube(at+Z*(size*.13f),at+P(-.09f,.57f,.16f)*size,.13f*size,0,Ember,6);
    }
    // A soft pool on the floor or a billboard around a wick. The vault uses
    // its own baked light shader, so a regular omni light would not reach it.
    readonly GradientTexture2D fade=new(){
        Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new(.5f,.5f),FillTo=new(.5f,0),
        Width=96,Height=96,
        Gradient=new Gradient{Offsets=new[]{0f,.2f,.55f,1f},
            Colors=new[]{Colors.White,new Color(1,1,1,.58f),new Color(1,1,1,.14f),new Color(1,1,1,0)}}
    };
    public void Glow(Node3D parent,V at,float size,bool floor=false)
    {
        var mesh=new MeshInstance3D{Name=floor?"ReflectedLight":"Candlelight",
            Mesh=new QuadMesh{Size=new(size,size)}, Position=at,
            Rotation=new(floor?-PI/2:0,0,0),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride=new StandardMaterial3D{
                ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode=BaseMaterial3D.BlendModeEnum.Add,
                BillboardMode=floor?BaseMaterial3D.BillboardModeEnum.Disabled:BaseMaterial3D.BillboardModeEnum.Enabled,
                AlbedoTexture=fade,AlbedoColor=new Color(1,.45f,.13f,floor?.46f:.34f),
                NoDepthTest=false
            }};
        parent.AddChild(mesh);
    }
    public static Label3D Inscription(Node3D parent,Font font,string words,V pos,float size)
    {
        var label=new Label3D{Position=pos,Text=words,Font=font,FontSize=52,OutlineSize=6,
            PixelSize=size/52,Modulate=new Color("ffe3af"),OutlineModulate=new Color("241408")};
        parent.AddChild(label);
        return label;
    }
}

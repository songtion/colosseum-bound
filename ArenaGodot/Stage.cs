using System;
using System.Collections.Generic;
using Godot;
using static System.MathF;
using V2 = Godot.Vector2;
using V3 = Godot.Vector3;

/// <summary>Static batched masonry and a freestanding platform above a chasm.</summary>
public partial class Stage : Node3D
{
    const float Wall = 10.85f;
    const float Step = Tau / 18;
    static readonly float HalfBay = Wall * Tan(Step/2);
    // Move the exterior galleries with the platform, preserving a conspicuous
    // empty channel between the playable rim and the barred gates.
    static readonly V3 GalleryScale=new((Battle.ArenaBounds.X+3.62f)/Wall,1.2f,
        (Battle.ArenaBounds.Y+5.9f)/Wall);
    readonly Random _random = new(20261217);

    // All solid geometry is generated in local bay space (+Z towards the sand).
    // Quads keep their own colors, avoiding a separate material per stone.
    sealed class Batch
    {
        readonly List<V3> _points = new();
        readonly List<V2> _uv = new();
        readonly List<Color> _colors = new();
        readonly List<int> _triangles = new();
        public Transform3D Local = Transform3D.Identity;
        public float CrowdPhase;

        void Point(V3 p, Color c, V2 uv)
        {
            _points.Add(Local * p);
            _colors.Add(c);
            _uv.Add(new V2(uv.X+CrowdPhase,uv.Y));
        }

        public void Quad(V3 a, V3 b, V3 c, V3 d, Color color, V2 uv0 = default, V2 uv1 = default)
        {
            int n = _points.Count;
            Point(a,color,uv0);
            Point(b,color,new V2(uv1.X,uv0.Y));
            Point(c,color,uv1);
            Point(d,color,new V2(uv0.X,uv1.Y));
            _triangles.Add(n);   _triangles.Add(n+1); _triangles.Add(n+2);
            _triangles.Add(n);   _triangles.Add(n+2); _triangles.Add(n+3);
        }

        public void Front(float x, float y, float z, float w, float h, Color tint)
        {
            Quad(new(x-w/2,y,z),new(x+w/2,y,z),new(x+w/2,y+h,z),new(x-w/2,y+h,z),tint);
        }

        // Box defined by front center, bottom height and depth into the wall.
        public void Box(float x, float y, float z, float w, float h, float depth, Color color)
        {
            if(HeroModels.Enabled && Min(w,Min(h,depth))>.05f && CrowdPhase==0){ Hewn(new(x,y+h/2,z-depth/2),new V3(w,h,depth)*.5f,color); return; }
            V3 a = new(x-w/2,y,z), b = new(x+w/2,y,z);
            V3 c = b+V3.Up*h, d = a+V3.Up*h;
            V3 e = V3.Forward*depth;
            Quad(a,b,c,d,color);
            Quad(a,d,d+e,a+e,Shade(color,.66f));
            Quad(b,c,c+e,b+e,Shade(color,.79f));
            Quad(d,c,c+e,d+e,Shade(color,1.34f));
            Quad(a,b,b+e,a+e,Shade(color,.56f));
        }

        // A dressed block: softened edges catch the light, the unseen back is left out.
        void Hewn(V3 m,V3 h,Color color)
        {
            float b=Min(Min(h.X,Min(h.Y,h.Z))*.34f,.034f);
            V3 Q(int sx,int sy,int sz,int axis){ var p=new V3(sx*h.X,sy*h.Y,sz*h.Z); for(int a=0;a<3;a++) if(a!=axis) p[a]-=Sign(p[a])*b; return m+p; }
            Color side=Shade(color,.76f),top=Shade(color,1.3f),low=Shade(color,.56f),edge=Shade(color,1.32f),dark=Shade(color,.7f);
            Quad(Q(-1,-1,1,2),Q(1,-1,1,2),Q(1,1,1,2),Q(-1,1,1,2),color);
            foreach(int q in new[]{-1,1})
            {
                Quad(Q(q,-1,-1,0),Q(q,1,-1,0),Q(q,1,1,0),Q(q,-1,1,0),side);
                Quad(Q(-1,q,-1,1),Q(1,q,-1,1),Q(1,q,1,1),Q(-1,q,1,1),q>0?top:low);
                Quad(Q(q,-1,1,0),Q(q,1,1,0),Q(q,1,1,2),Q(q,-1,1,2),edge);
                Quad(Q(-1,q,1,1),Q(1,q,1,1),Q(1,q,1,2),Q(-1,q,1,2),q>0?edge:dark);
                foreach(int w in new[]{-1,1})
                {
                    Quad(Q(q,w,-1,0),Q(q,w,1,0),Q(q,w,1,1),Q(q,w,-1,1),w>0?edge:dark);
                    Quad(Q(q,w,1,0),Q(q,w,1,1),Q(q,w,1,2),Q(q,w,1,2),w>0?edge:dark);
                }
            }
        }
        /// <summary>Rings (height, radius x, radius z) about a point; only the front `open` turn is built.</summary>
        public void Turned(V3 at,(float y,float x,float z)[] rows,int n,Color c,float open=1,Func<float,float> flute=null,Func<int,float,Color> paint=null)
        {
            V3 On(int r,int i){ float a=PI/2+(i/(float)n-.5f)*Tau*open,k=flute?.Invoke(a)??1; return at+new V3(Cos(a)*rows[r].x*k,rows[r].y,Sin(a)*rows[r].z*k); }
            for(int r=0;r<rows.Length-1;r++) for(int i=0;i<n;i++) Quad(On(r,i),On(r,i+1),On(r+1,i+1),On(r+1,i),paint?.Invoke(r,(i+.5f)/n)??c);
        }

        public MeshInstance3D Draw(Stage stage, string name, Material material)
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colors.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _triangles.ToArray();
            var geometry = new ArrayMesh();
            geometry.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            return stage.Place(name, geometry, material, V3.Zero);
        }
    }

    static Color Tint(uint rgb) => new((rgb << 8) | 255u);
    static Color Shade(Color c, float k) => new(c.R*k,c.G*k,c.B*k);
    float Roll(float min, float max) => min + _random.NextSingle()*(max-min);
    Color Vary(uint rgb, float spread=.15f) => Shade(Tint(rgb),Roll(1-spread,1+spread));

    MeshInstance3D Place(string name, Mesh mesh, Material material, V3 center)
    {
        var m=new MeshInstance3D {
            Name=name, Mesh=mesh, MaterialOverride=material, Position=center,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(m);
        return m;
    }
    // Each portcullis is its own mesh so it can be winched up; Door is the
    // threshold point in front of it on the gallery floor.
    public readonly List<(MeshInstance3D Bars,V3 Door,Node3D Bridge,V3 Landing)> Gates=new();
    readonly List<(Batch Bars,V3 Door)> gateBars=new();
    ShaderMaterial masonry;
    StandardMaterial3D timber;
    // A plank drawbridge hinged at the gate's threshold, pointing at the
    // platform's centre and reaching a little past its rim. Rotation.X of the
    // returned hinge: 0 lies flat, -PI/2 stands up against the gate.
    (Node3D Hinge,V3 Landing) Drawbridge(V3 door,int index)
    {
        timber??=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
        var flat=new V2(door.X,door.Z);
        var dir=-flat.Normalized();
        // March inwards until the platform ellipse is reached.
        float reach=0;
        var bounds=new V2(Battle.ArenaBounds.X,Battle.ArenaBounds.Y);
        while(reach<40 && ((flat+dir*reach)/bounds).LengthSquared()>1)reach+=.05f;
        float length=reach+.55f;
        var landing=flat+dir*(reach+.35f);
        var hinge=new Node3D{Name="Drawbridge"+index,Position=new V3(door.X,.0f,door.Z),
            Rotation=new V3(-PI/2,Atan2(dir.X,dir.Y),0),Visible=false};
        AddChild(hinge);
        var st=new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var carved=HeroModels.Enabled?new Sculpt{Rays=16}:null;
        void Box(V3 c,V3 size,Color col)
        {
            if(carved!=null)
            {
                bool nail=size.Z<.1f; uint hex=(uint)(Math.Clamp(col.R*1.15f,0,1)*255)<<16|(uint)(Math.Clamp(col.G*1.15f,0,1)*255)<<8|(uint)(Math.Clamp(col.B*1.15f,0,1)*255);
                carved.Block(size,new Sculpt.Mat(hex,nail?.9f:0,nail?.5f:.1f,0,nail?0:3),c,null,Min(size.X,Min(size.Y,size.Z))*.22f); return;
            }
            var h=size/2;
            V3 P(int i)=>c+new V3((i&1)!=0?h.X:-h.X,(i&4)!=0?h.Y:-h.Y,(i&2)!=0?h.Z:-h.Z);
            int[][] quads={new[]{0,1,3,2},new[]{4,6,7,5},new[]{0,4,5,1},new[]{2,3,7,6},new[]{0,2,6,4},new[]{1,5,7,3}};
            float[] shade={.5f,1.12f,.7f,.9f,.62f,.78f};
            for(int f=0;f<6;f++)
                foreach(int k in new[]{0,1,2,0,2,3}){st.SetColor(Shade(col,shade[f]));st.AddVertex(P(quads[f][k]));}
        }
        const float width=1.45f;
        int planks=(int)(length/.24f);
        for(int i=0;i<planks;i++)
        {
            float z=(i+.5f)*length/planks;
            Box(new V3(Roll(-.03f,.03f),-.05f,z),new V3(width+Roll(-.06f,.06f),.1f,length/planks-.03f),Vary(0x7a4f2c,.22f));
        }
        foreach(int side in new[]{-1,1})
        {
            Box(new V3(side*width*.42f,-.13f,length/2),new V3(.14f,.12f,length),Tint(0x3e2616));
            Box(new V3(side*width*.52f,.02f,length/2),new V3(.07f,.09f,length),Tint(0x2c1a10));
            for(float z=.3f;z<length;z+=1.1f)Box(new V3(side*width*.43f,.005f,z),new V3(.06f,.02f,.06f),Tint(0x9a8a78));
        }
        // Iron chains run from the far corners back up to the gate arch.
        hinge.AddChild(new MeshInstance3D{Mesh=carved!=null?carved.Finish():st.Commit(),MaterialOverride=carved!=null?HeroModels.Finish():timber,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        return (hinge,new V3(landing.X,0,landing.Y));
    }
    public void SetCrowd(float frenzy)=>masonry?.SetShaderParameter("frenzy",frenzy);

    public override void _Ready()
    {
        // One tiny deterministic grain map drives the worn stone and flames.
        byte[] pixels = new byte[256*256*3];
        _random.NextBytes(pixels);
        var grain = ImageTexture.CreateFromImage(Image.CreateFromData(256,256,false,Image.Format.Rgb8,pixels));
        ShaderMaterial Surface(string name)
        {
            var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://StageArt/{name}.gdshader") };
            m.SetShaderParameter("grain",grain);
            if (name=="Masonry") m.SetShaderParameter("bay_angle",Step);
            if (name is "Abyss" or "Sandstone")
                m.SetShaderParameter("extent",new V2(Battle.ArenaBounds.X,Battle.ArenaBounds.Y));
            return m;
        }
        var masonry = Surface("Masonry");
        masonry.SetShaderParameter("gallery_scale",GalleryScale);
        var wall = new Batch();
        var audience = new Batch();
        var fire = new Batch();
        var rock = new Batch();
        var masonryScale=Basis.FromScale(GalleryScale);
        // At the near corners continue the arcade past the camera's widest
        // tracking angle. No near-side surfaces cross in front of the fighters.
        const int lastBay=8;
        for (int i=-lastBay; i<=lastBay; i++)
        {
            var basis = new Basis(V3.Up,-Step*i);
            V3 anchor=-basis.Z*Wall;
            if (Math.Abs(i)>4)
            {
                int side=Math.Sign(i);
                basis=new Basis(V3.Up,-side*PI/2);
                anchor=new(side*Wall/Cos(Step/2),0,(2*Math.Abs(i)-9)*HalfBay);
            }
            var bay = new Transform3D(masonryScale*basis,masonryScale*anchor);
            wall.Local = audience.Local = fire.Local = rock.Local = bay;
            var bars = new Batch { Local = bay };
            Gate(wall,bars);
            gateBars.Add((bars,bay*new V3(0,0,.25f)));
            // Buttresses descend into the pit below each portcullis.
            wall.Box(0,-.134f,.32f,HalfBay*2,.134f,.94f,Tint(0x39211c));
            rock.Box(0,-4.2f,.23f,HalfBay*2.04f,4.09f,.52f,Tint(0x181213));
            for(int stone=-3;stone<=3;stone++)
                rock.Box(stone*HalfBay*.286f,-4.2f,.26f+.064f*Cos(17*stone),HalfBay*.274f,4.052f,.147f,Tint(0x3f3231));
            Links(rock,u=>new V3(1.55f-.17f*Sin(6*u),-.1f-u*3.2f,.57f+.33f*u),18,.94f);
            if (i%3==1) Links(rock,u=>new V3(-1.41f+.48f*u,-.083f-u*3.44f,.51f),25,.81f);
            Shackles(wall,i);
            Stands(audience);
            if (i==lastBay) continue;
            var jamb = bay.TranslatedLocal(V3.Right*HalfBay);
            wall.Local = fire.Local = jamb;
            Pillar(wall);
            if ((Math.Abs(i+.5f)%2)<1)
            {
                Brazier(wall,fire,.78f,.72f,.61f);
            }
            else Banner(wall);
        }
        fire.Local = new Transform3D(Basis.FromScale(new V3(GalleryScale.X/1.23f,GalleryScale.Y,GalleryScale.Z)),V3.Zero);
        Shaft(fire,-7.8f,1.9f);
        Shaft(fire,-6.7f,.34f);
        Shaft(fire,5.7f,1.7f);
        Shaft(fire,4.4f,.6f);
        var abyss=Surface("Abyss");
        rock.Draw(this,"OuterRocks",abyss);
        Platform(new Batch(),Surface("Sandstone"),abyss);
        wall.Draw(this,"Arcade",masonry);
        this.masonry=masonry;
        for(int g=0;g<gateBars.Count;g++)
        {
            var door=gateBars[g].Door;
            var (bridge,landing)=Drawbridge(door,g);
            Gates.Add((gateBars[g].Bars.Draw(this,"Portcullis"+g,masonry),door,bridge,landing));
        }
        gateBars.Clear();
        if(HeroModels.Enabled) Keystones();
        audience.Draw(this,"Gallery",masonry);
        fire.Draw(this,"Firelight",Surface("Fire"));
    }

    static void Links(Batch b, Func<float,V3> path, int count, float size)
    {
        for (int k=0;k<=count;k++)
        {
            float t=(float)k/count;
            V3 p=path(t), up=(path(t+.01f)-p).Normalized();
            V3 right=up.Cross(V3.Back).Normalized().Rotated(up,k%2==0?.23f:1.08f);
            V3 Link(float a,float scale) => p+size*scale*(right*.087f*Cos(a)+up*.156f*Sin(a));
            for(int i=0;i<10;i++)
            {
                float a=i*Tau/10, v=(i+1)*Tau/10;
                Color iron=i==8 ?Tint(0xb9783b):Tint(0x0b0707);
                b.Quad(Link(a,.43f),Link(v,.43f),Link(v,1),Link(a,1),iron);
            }
        }
    }

    void Platform(Batch cliffs,Material surface,Material abyss)
    {
        var table = new Batch();
        cliffs.Local=Transform3D.Identity;
        // Every top vertex lies on the simulation ellipse. The exposed columns
        // chip and shear away only below the point where a fighter falls.
        const int count=256;
        V3 Rim(int i,float radius,float y)
        {
            float t=Tau*i/count;
            return new(Cos(t)*Battle.ArenaBounds.X*radius,y,Sin(t)*Battle.ArenaBounds.Y*radius);
        }
        V3 last=Rim(0,1,0),bevel=Rim(0,.995f,-.086f),rock=Rim(0,.984f,-.46f);
        for(int i=1;i<=count;i++)
        {
            V3 cur=Rim(i,1,0);
            V3 next=i==count ? Rim(0,.995f,-.086f) : Rim(i,Roll(.989f,.999f),Roll(-.14f,-.044f));
            V3 deep=i==count ? Rim(0,.984f,-.46f) : Rim(i,Roll(.958f,.995f),Roll(-.64f,-.235f));
            if(i%2==0) table.Quad(V3.Zero,Rim(i-2,1,0),last,cur,Colors.White);
            cliffs.Quad(last,cur,next,bevel,Vary(0x696662,.37f));
            cliffs.Quad(bevel,next,deep,rock,Vary(0x3d3a37,.51f));
            cliffs.Quad(rock,deep,Rim(i,.885f,-4.1f),Rim(i-1,.885f,-4.1f),Vary(0x343031,.58f));
            last=cur;bevel=next;rock=deep;
        }
        cliffs.Quad(new(-40,-3.97f,-35),new(40,-3.97f,-35),new(40,-3.97f,25),new(-40,-3.97f,25),
            Colors.Black,new V2(2,0),new V2(2,0));
        royalFloor=table.Draw(this,"FightingPlatform",surface);
        royalCliffs=cliffs.Draw(this,"CliffFace",abyss);
    }

    // Horned stone heads over every gate, carved from the arena's own beasts.
    void Keystones()
    {
        int bull=Array.FindIndex(FighterLooks.All,l=>l.Face==LookFace.Bull),skull=Array.FindIndex(FighterLooks.All,l=>l.Face==LookFace.Skull && l.Gear==LookGear.Crown);
        var stone=HeroModels.Finish(); stone.SetShaderParameter("stone",1f); stone.SetShaderParameter("tone_skin",new V3(.55f,.52f,.5f));
        for(int i=-6;i<=6;i++)
        {
            var basis=new Basis(V3.Up,-Step*i); var anchor=-basis.Z*Wall;
            if(Math.Abs(i)>4){ int side=Math.Sign(i); basis=new Basis(V3.Up,-side*PI/2); anchor=new(side*Wall/Cos(Step/2),0,(2*Math.Abs(i)-9)*HalfBay); }
            var at=(anchor+basis*new V3(0,2.17f,.2f))*GalleryScale;
            AddChild(new MeshInstance3D{Name="Keystone"+i,Mesh=HeroModels.Parts("head-look-"+(i%2==0?bull:skull))["Head"],MaterialOverride=stone,
                Transform=new Transform3D(basis*new Basis(V3.Right,.24f)*Basis.FromScale(V3.One*(i%2==0?1.35f:1.7f)),at),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
    }

    static void Shackles(Batch b, int bay)
    {
        if (Math.Abs(bay)>4) return;
        float sag = (bay%2==0) ? .39f : .63f;
        Links(b,u=>new((2*u-1)*1.72f,2.63f-4*sag*u*(1-u),.34f),26,.7f);
        if(bay==0) return;
        // Oxidized butcher's hooks, each cast in two faces to show a glint of steel.
        int facing=bay>0 ? -1 : 1;
        float x=(bay%2==0 ? 1.23f : .94f)*facing;
        float y=1.04f+.61f*Cos(4.15f*bay);
        const float z=.48f;
        Links(b,u=>new(x,y+.42f+2.3f*u,z),16,.73f);
        for(int k=0;k<16;k++)
        {
            V3 Hook(float t, float edge)
            {
                float angle=t*.84f*PI;
                float thickness=.055f*edge*(1-Pow(t,4));
                return new(x+facing*(.144f-(.144f+thickness)*Cos(angle)),y+.4f-(.329f+thickness)*Sin(angle),z+.047f*Abs(edge));
            }
            float l=k/16f, r=(k+1)/16f;
            b.Quad(Hook(l,1),Hook(r,1),Hook(r,0),Hook(l,0),Tint(0x1b0f0c));
            b.Quad(Hook(l,0),Hook(r,0),Hook(r,-1),Hook(l,-1),Tint(0x98634c));
        }
    }

    static void Spike(Batch b, float x, float y, float z, float height)
    {
        V3 tip=new(x,y+height,z);
        V3 a=new(x-.064f,y,z), mid=new(x,y,z+.048f), end=new(x+.064f,y,z);
        b.Quad(a,mid,tip,tip,Tint(0x1c130f));
        b.Quad(mid,end,tip,tip,Tint(0x955f42));
    }

    void Gate(Batch b,Batch bars)
    {
        const float spring = 1.11f, aperture = .76f, outer = 1.045f;
        b.Front(0,0,-.5f,HalfBay*2.35f,2.55f,Tint(0x120e1b));
        // Inset gates with bronze-tipped iron bars.
        b.Quad(new(-aperture,0,-.41f),new(aperture,0,-.41f),new(aperture,2,-.41f),new(-aperture,2,-.41f),
            Tint(0x0f0a17),new V2(0,2),new V2(1,3));
        for (int bar=-3; bar<=3; bar++)
        {
            float x=bar*.217f;
            float h=spring+Sqrt(aperture*aperture-x*x);
            bars.Box(x,.03f,-.135f,.06f,h,.061f,Tint(0x321f24));
            bars.Front(x-.026f,.055f,-.132f,.014f,h-.055f,Tint(0x9d4928));
            bars.Front(x-.026f,.025f,-.13f,.022f,.38f,Tint(0xbb5426));
            Spike(b,x,2.45f,.14f,.116f+.121f*(bar%2==0?1:0));
        }
        foreach (float y in new[]{.35f,.92f,1.41f})
        {
            bars.Box(0,y,-.113f,1.48f,.072f,.032f,Tint(0x32212b));
            for (int i=-3;i<=3;i++) bars.Front(i*.217f,y+.024f,-.102f,.033f,.033f,Tint(0xba784a));
        }
        // Staggered blocks leave a shaped opening for the arch.
        for (int row=0;row<8;row++)
        {
            float y = row*.28f;
            float min = y<spring ? aperture+.05f : Sqrt(Max(0,.89f*.89f-(y-spring)*(y-spring)));
            foreach (int side in new[]{-1,1})
            {
                float cursor = min;
                while (cursor < HalfBay-.01f)
                {
                    float next = Min(cursor+Roll(.42f,.8f),HalfBay);
                    if (HalfBay-next<.22f) next=HalfBay;
                    float width=next-cursor-.013f;
                    float front=Roll(.015f,.048f);
                    float center=side*(cursor+next)/2;
                    Color slab = Vary(0x654653,.22f);
                    b.Box(center,y,front,width,.267f,.32f,slab);
                    b.Front(center,y+.24f,front+.004f,width,.022f,Shade(slab,1.19f));
                    cursor=next;
                }
            }
        }
        for (int side=-1; side<=1; side+=2)
        {
            for (int row=0;row<4;row++)
            {
                float x=side*(aperture+outer)/2;
                float height=spring/4;
                b.Box(x,row*height,.108f,outer-aperture,height-.012f,.51f,Vary(0x885d54));
            }
            b.Box(side*.9f,1.034f,.141f,.39f,.1f,.39f,Tint(0xae7a60));
            b.Box(side*(aperture+HalfBay)*.5f,.01f,.18f,HalfBay-aperture,.125f,.33f,Tint(0x63403d));
        }
        // Individual stone voussoirs, inset soffit and projecting keystone.
        for (int i=0;i<13;i++)
        {
            float u=PI*i/13+.008f, v=PI*(i+1)/13-.008f;
            bool keystone=i==6;
            float front=keystone?.157f:.115f;
            float ro=keystone?outer+.051f:outer;
            float ri=keystone?aperture-.07f:aperture;
            V3 Arc(float theta, float r) => new(r*Cos(theta),spring+r*Sin(theta),front);
            V3 a=Arc(u,ri), d=Arc(v,ri);
            Color shade = keystone?Tint(0xc48860):Vary(0x97655b,.21f);
            b.Quad(a,Arc(u,ro),Arc(v,ro),d,shade);
            b.Quad(a,d,d+V3.Forward*.56f,a+V3.Forward*.56f,Shade(shade,.46f));
            b.Quad(a,Arc(u,ri+.033f),Arc(v,ri+.033f),d,Shade(shade,1.25f));
        }
        b.Box(0,2.21f,.13f,HalfBay*2,.104f,.61f,Tint(0x432733));
        for(int i=-2;i<=2;i++)
        {
            float width=2*HalfBay/5;
            b.Box(i*width,2.312f,.18f,width-.012f,.148f,.68f,Vary(0x966858));
        }
    }

    void Pillar(Batch b)
    {
        b.Box(0,0,.375f,.67f,.31f,.74f,Tint(0x644344));
        b.Box(0,.32f,.311f,.55f,.091f,.61f,Tint(0x916351));
        if(HeroModels.Enabled)
        {
            // Round fluted shaft on a moulded base, swelling a little like the old temples.
            b.Box(0,.416f,.08f,.42f,1.72f,.5f,Tint(0x5d3e40));
            float Flute(float a)=>1-.085f*Pow(Abs(Sin(a*9)),.7f);
            b.Turned(new(0,0,.06f),new[]{(.41f,.27f,.27f),(.45f,.30f,.30f),(.49f,.27f,.27f),(.51f,.245f,.245f)},24,Tint(0x916351),.62f);
            for(int i=0;i<4;i++)
            {
                float y=.51f+.385f*i,r=.24f-.012f*i;
                b.Turned(new(Roll(-.006f,.006f),0,.06f),new[]{(y+.004f,r-.018f,r-.018f),(y+.018f,r,r),(y+.367f,r-.01f,r-.01f),(y+.381f,r-.026f,r-.026f)},54,Vary(0x8a5a5a,.12f),.62f,Flute);
            }
            b.Turned(new(0,0,.06f),new[]{(2.04f,.215f,.215f),(2.06f,.25f,.25f),(2.09f,.23f,.23f),(2.14f,.31f,.31f)},24,Tint(0x9c6a57),.62f);
        }
        else for (int i=0;i<5;i++)
            b.Box(0,.416f+.344f*i,.25f,.448f,.334f,.66f,Vary(0x815355));
        b.Box(0,2.132f,.312f,.56f,.14f,.6f,Tint(0x9c6a57));
        b.Box(0,2.277f,.367f,.717f,.259f,.69f,Tint(0x774c4c));
    }

    void Banner(Batch b)
    {
        const float w=.48f;
        b.Box(0,2.43f,.491f,w*2+.26f,.065f,.083f,Tint(0x653225));
        foreach(int side in new[]{-1,1})
            b.Box(side*.603f,2.411f,.517f,.103f,.114f,.107f,Tint(0xd8a055));
        // Narrow strips of burned cloth around a single staring eye.
        V3 Silk(float x, float y) => new(x,y,.493f+.031f*Sin(18*x+1.1f*y));
        Color paint = Tint(0xdacaa7);
        for(int i=-12;i<12;i++)
        {
            float l=i*w/12, r=(i+1)*w/12;
            float y=Roll(.17f,.7f)+.9f*Abs(l), z=Roll(.21f,.65f)+.86f*Abs(r);
            float fold=.81f+.08f*Cos(l*19)+.06f*Sin(37*l);
            Color color=Shade(Tint(0xa60916),fold);
            b.Quad(Silk(l,y),Silk(r,z),Silk(r,2.49f),Silk(l,2.49f),color);
            if(HeroModels.Enabled)
            {
                // Gold hem down both edges and under the rod.
                Color gold=Shade(Tint(0xd09a44),fold*1.1f);
                b.Quad(Silk(l,2.40f)+V3.Back*.006f,Silk(r,2.40f)+V3.Back*.006f,Silk(r,2.45f)+V3.Back*.006f,Silk(l,2.45f)+V3.Back*.006f,gold);
                if(i is -12 or 11) b.Quad(Silk(l,y+.02f)+V3.Back*.006f,Silk(r,z+.02f)+V3.Back*.006f,Silk(r,2.49f)+V3.Back*.006f,Silk(l,2.49f)+V3.Back*.006f,gold);
            }
            b.Quad(Silk(l,y-.032f),Silk(r,z-.032f),Silk(r,z),Silk(l,y),Tint(0x2f0808));
        }
        V3 Mark(float x,float y) => new(x,1.52f+y,.54f);
        for(int side=-1;side<=1;side+=2)
        {
            b.Quad(Mark(-.37f,0),Mark(0,side*.225f),Mark(.37f,0),Mark(0,side*.135f),paint);
            b.Front(.161f*side,1.1f,.539f,.038f,.245f,paint);
            b.Front(.161f*side,1.738f,.539f,.038f,.193f,paint);
        }
        b.Front(0,.895f,.54f,.046f,.36f,paint);
        b.Front(0,1.785f,.54f,.046f,.36f,paint);
        b.Quad(Mark(-.069f,0),Mark(0,.155f),Mark(.069f,0),Mark(0,-.155f),Tint(0x080401));
    }

    // Rings of standing spectators behind the arcade.
    void Stands(Batch b)
    {
        uint[] robes={0x33344b,0x482634,0x43324b,0x432e48,0x402638,0x26243e,0x251e31,0x512635};
        uint[] masks={0x241f1a,0x877e6d,0x403b38,0x5c6151,0x725451};
        for (int row=0;row<4;row++)
        {
            float y=2.24f+row*.51f, z=-.81f-row*.69f;
            float half=(Wall-z)*Tan(Step/2);
            b.CrowdPhase=0;
            b.Box(0,0,z+.1f,half*2, y,1,Tint(0x281925));
            for(int seat=0;seat<8;seat++)
            {
                b.CrowdPhase=Roll(2,16);
                float x=half*(seat-3.5f)/4+Roll(-.07f,.07f);
                float h=Roll(.32f,.58f), f=z+Roll(-.07f,.066f);
                Color coat=Tint(robes[_random.Next(robes.Length)]);
                Color face=Tint(masks[_random.Next(masks.Length)]);
                Color hood=Shade(coat,Roll(.54f,1.35f));
                if(HeroModels.Enabled){ Spectator(b,new(x,y,f-.1f),h,coat,hood,face); continue; }
                b.Box(x,y,f,.35f,h,.21f,coat);
                b.Box(x,y+h-.03f,f,.216f,.295f,.204f,hood);
                b.Box(x,y+h+.25f,f-.021f,.171f,.037f,.161f,hood);
                b.Quad(new(x-.052f,y+h-.03f,f+.014f),new(x+.052f,y+h-.03f,f+.014f),
                    new(x+.092f,y+h+.203f,f+.014f),new(x-.092f,y+h+.203f,f+.014f),face);
                b.Front(x,y+h+.071f,f+.019f,.18f,.077f,Tint(0x040202));
                if (_random.NextSingle() < .52f)
                {
                    Color eyes=Vary(0xf03909,.42f);
                    foreach(int side in new[]{-1,1})
                    {
                        float l=x+side*.052f, v=y+h+.106f;
                        b.Quad(new(l-.021f,v-.016f,f+.022f),new(l+.021f,v-.016f,f+.022f),
                            new(l+.021f,v+.016f,f+.022f),new(l-.021f,v+.016f,f+.022f),
                            eyes,new V2(0,-2),new V2(0,-2));
                    }
                }
                b.Front(x,y+h-.08f,f+.014f,.2f,.061f,Shade(coat,1.71f));
                int arm=Roll(0,1)>.5f?1:-1;
                float lift=Roll(-.15f,.25f);
                b.Box(x+arm*.165f,y+h-.166f,f+.064f,.076f,.18f+lift,.082f,coat);
                b.Box(x+arm*.165f,y+h+.013f+lift,f+.082f,.075f,.071f,.09f,face);
            }
        }
        b.CrowdPhase=0;
        b.Front(0,.0f,-4.4f,HalfBay*3,16,Tint(0x191427));
    }

    // One hooded onlooker: draped robe, cowl, carved mask, and an arm that waves or grips.
    void Spectator(Batch b,V3 at,float h,Color coat,Color hood,Color face)
    {
        float wide=Roll(.9f,1.15f),lean=Roll(-.03f,.03f); V3 neck=at+new V3(lean,h,0);
        b.Turned(at,new[]{(0f,.21f*wide,.14f),(h*.55f,.185f*wide,.125f),(h*.86f,.175f*wide,.11f),(h+.02f,.085f,.075f)},9,coat,.7f,a=>1+.09f*Sin(a*7+h*30),(r,t)=>Shade(coat,.75f+.5f*Abs(Sin(t*14+h*20))+(r==2?.3f:0)));
        // Cowl: open at the front, the rim lit by the arena.
        V3 Rim(float a,float k,float z)=>neck+new V3(Sin(a)*.118f*k,.125f-Cos(a)*.15f*k,z);
        for(int i=0;i<10;i++)
        {
            float u=i*Tau/10,v=(i+1)*Tau/10; Color c=Shade(hood,.75f+.45f*(1-Cos((u+v)/2))*.5f);
            b.Quad(Rim(u,1,.055f),Rim(v,1,.055f),Rim(v,1.12f,-.02f),Rim(u,1.12f,-.02f),c);
            b.Quad(Rim(u,1.12f,-.02f),Rim(v,1.12f,-.02f),Rim(v,.6f,-.12f),Rim(u,.6f,-.12f),Shade(c,.8f));
            b.Quad(Rim(u,.80f,.035f),Rim(v,.80f,.035f),Rim(v,1,.055f),Rim(u,1,.055f),Shade(hood,1.6f));
            b.Quad(neck+new V3(0,.12f,-.01f),neck+new V3(0,.12f,-.01f),Rim(v,.8f,.03f),Rim(u,.8f,.03f),Tint(0x050303));
        }
        // Mask: brow, cheeks and chin round a ridge of nose.
        V3 M(float x,float y,float z)=>neck+new V3(x,y,z); V3 nose=M(0,.085f,.085f),brow=M(0,.165f,.062f),chin=M(0,.005f,.052f);
        foreach(int s in new[]{-1,1})
        {
            V3 temple=M(s*.07f,.165f,.035f),cheek=M(s*.066f,.075f,.038f),jaw=M(s*.034f,.012f,.044f);
            b.Quad(brow,temple,cheek,nose,Shade(face,s<0?1.25f:.9f)); b.Quad(nose,cheek,jaw,chin,Shade(face,s<0?1:.72f));
            b.Quad(M(s*.018f,.112f,.078f),M(s*.058f,.128f,.055f),M(s*.058f,.108f,.054f),M(s*.022f,.098f,.079f),Tint(0x040202));
        }
        if(_random.NextSingle()<.52f)
        {
            Color eyes=Vary(0xf03909,.42f);
            foreach(int s in new[]{-1,1}) b.Quad(M(s*.026f,.111f,.081f),M(s*.052f,.121f,.063f),M(s*.052f,.110f,.063f),M(s*.028f,.101f,.081f),eyes,new V2(0,-2),new V2(0,-2));
        }
        int arm=Roll(0,1)>.5f?1:-1; float lift=Roll(-.1f,.34f); V3 sh=at+new V3(arm*.15f*wide,h-.06f,.03f),hand=sh+new V3(arm*Roll(.02f,.1f),lift,.13f);
        V3 d=(hand-sh).Normalized(),e=d.Cross(V3.Back).Normalized(),g=d.Cross(e); V3 Arm(V3 c,float r,int i)=>c+(e*Cos(i*Tau/5)+g*Sin(i*Tau/5))*r;
        for(int i=0;i<5;i++){ b.Quad(Arm(sh,.045f,i),Arm(sh,.045f,i+1),Arm(hand,.058f,i+1),Arm(hand,.058f,i),Shade(coat,.8f+.12f*i)); b.Quad(Arm(hand,.028f,i),Arm(hand,.028f,i+1),Arm(hand+d*.09f,.03f,i+1),Arm(hand+d*.09f,.03f,i),Shade(face,.8f+.1f*i)); b.Quad(Arm(hand+d*.09f,.03f,i),Arm(hand+d*.09f,.03f,i+1),hand+d*.11f,hand+d*.11f,face); }
    }

    void Brazier(Batch b, Batch flame, float y, float z, float size)
    {
        Color iron=Tint(0x301e23), brass=Tint(0xb15d22);
        b.Box(0,0,z*.76f,.35f,y,.45f,Tint(0x65403b));
        b.Box(0,y-.061f,z+.18f,.49f,.118f,.58f,iron);
        V3 Rim(float t, float r, float h) => new(r*Cos(t)*size,y+h*size,z+r*Sin(t)*size);
        int round=HeroModels.Enabled?24:12;
        for (int k=0;k<round;k++)
        {
            float u=k*Tau/round, v=(k+1)*Tau/round;
            b.Quad(Rim(u,.22f,.08f),Rim(v,.22f,.08f),Rim(v,.54f,.52f),Rim(u,.54f,.52f),iron);
            b.Quad(Rim(u,.54f,.52f),Rim(v,.54f,.52f),Rim(v,.54f,.573f),Rim(u,.54f,.573f),brass);
            b.Quad(Rim(u,.54f,.574f),Rim(v,.54f,.574f),Rim(v,0,.61f),Rim(u,0,.61f),Tint(0xff9c1f));
            b.Quad(Rim(u,.34f,.22f),Rim(u+.126f,.34f,.22f),Rim(u+.126f,.54f,.5f),Rim(u,.54f,.5f),brass);
        }
        // Eye-facing plane for the animated fire, bright core and falling light.
        V3 p=b.Local*new V3(0,y+.57f*size,z);
        flame.Local=Transform3D.Identity;
        V3 Point(float x,float v) => p+size*GalleryScale.Y*new V3(x,v,0);
        flame.Quad(Point(-1.85f,-1.36f),Point(1.85f,-1.36f),Point(1.85f,2.04f),Point(-1.85f,2.04f),
            new Color(Roll(0,1),0,0),new V2(-1.85f,-1.36f),new V2(1.85f,2.04f));
    }

    static void Shaft(Batch fx, float x, float width)
    {
        fx.Quad(new(x-width,0,-7),new(x+width,0,-7),new(x+width+2.1f,7,-7),new(x-width+2.1f,7,-7),
            Colors.Blue,new V2(-1,0),new V2(1,1));
    }
}

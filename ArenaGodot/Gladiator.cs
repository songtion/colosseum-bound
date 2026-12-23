using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V = Godot.Vector3;
using V2 = Godot.Vector2;

// Rigid articulated meshes. Each bone has one draw, including its clothing,
// ornaments and weapons. All coordinates are metres, +Z is the fighter's front.
public partial class Gladiator : Node3D
{
    // 0x04 in the high byte marks clean skin: the shader leaves out grime.
    const uint Smooth = 0x04000000;
    const uint Iron = 0x02000000, Brass = Iron | 0xb88043, Leather=0x452720;
    const uint Strap=0x693c29, Black=0x231a18, Linen=0xb29471;
    static readonly uint[] Sashes = {0x713551,0xcdac84,0x317276,0x67652e,0xa52d22,0x304569,0x812819,0x59324b};
    static readonly uint[] Skin = {0x3c3641,0xc98762,0xc8bfa6,0x8b9141,0xbf5e2b,0xc3b698,0x819157,0x89808d};

    public sealed partial class MeshPart
    {
        /// <summary>Painted flames that belong to this part (foot, height).</summary>
        internal readonly List<(V foot,float tall)> Fires=new();
        readonly List<V> points=new();
        readonly List<Color> colors=new();
        readonly List<V2> uv=new();
        readonly List<int> indices=new();
        void Add(V pos, uint color)
        {
            points.Add(pos);
            colors.Add(new Color((color<<8)|255u));
            uv.Add(new V2((color>>24)&1,(color & Iron)!=0 ? 1f : (color & Smooth)!=0 ? -.032f : .032f));
        }

        public void Tri(V a,V b,V c,uint color)
        {
            Shape(s=>s.Emit(new[]{a,b,c},new(){new[]{0,1,2}},Paint(color)));
            Raw(a,b,c,color);
        }
        void Raw(V a,V b,V c,uint color)
        {
            int i=points.Count;
            Add(a,color); Add(b,color); Add(c,color);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        }
        public void Quad(V a,V b,V c,V d,uint color)
        {
            Shape(s=>s.Emit(new[]{a,b,c,d},new(){new[]{0,1,2,3}},Paint(color)));
            Raw(a,b,c,d,color);
        }
        void Raw(V a,V b,V c,V d,uint color)
        {
            int i=points.Count;
            Add(a,color); Add(b,color); Add(c,color); Add(d,color);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        public void Box(V center,V size,uint color)
        {
            Shape(s=>Bevelled(s,center,size,color));
            V a=center-size*.5f,x=V.Right*size.X,y=V.Up*size.Y,z=V.Back*size.Z;
            Raw(a,a+x,a+x+y,a+y,color);
            Raw(a+z,a+x+z,a+x+y+z,a+y+z,color);
            Raw(a,a+z,a+y+z,a+y,color);
            Raw(a+x,a+x+z,a+x+y+z,a+x+y,color);
            Raw(a,a+x,a+x+z,a+z,color);
            Raw(a+y,a+y+x,a+y+x+z,a+y+z,color);
        }
        // Append a pair of elliptical loops, handling either pointed end.
        void Sweep(V a,V b,V ax,V az,V bx,V bz,uint color,int sides,bool cap)
        {
            if(cap) Shape(k=>Pipe(k,a,b,ax,az,bx,bz,color,sides));
            V s=a+ax,t=b+bx;
            bool lo=ax.LengthSquared()>.00000001f,hi=bx.LengthSquared()>.00000001f;
            for (int i=1;i<=sides;i++)
            {
                float angle=Tau*i/sides;
                float u=Cos(angle), v=Sin(angle);
                V p=a+ax*u+az*v,q=b+bx*u+bz*v;
                if(!lo) Raw(a,t,q,color);
                else if(!hi) Raw(b,s,p,color);
                else Raw(s,p,q,t,color);
                if(cap && lo) Raw(a,p,s,color);
                if(cap && hi) Raw(b,t,q,color);
                s=p; t=q;
            }
        }
        public void Ring(V bottom,V top,V2 low,V2 high,uint color,int sides=8)
            => Sweep(bottom,top,V.Right*low.X,V.Back*low.Y,V.Right*high.X,V.Back*high.Y,color,sides,true);
        public void Tube(V start,V end,float r0,float r1,uint color,int sides=8)
        {
            V d=(end-start).Normalized();
            if (d==V.Zero) return;
            V x=d.Cross(Abs(d.Z)<.96f ? V.Back : V.Right).Normalized(), z=d.Cross(x);
            Sweep(start,end,x*r0,z*r0,x*r1,z*r1,color,sides,true);
        }
        public void Orb(V center,V radii,uint color,int sides=8,int rings=5)
        {
            Shape(s=>Ball(s,center,radii,color,sides,rings));
            V a=center-V.Up*radii.Y,x=V.Zero,z=V.Zero;
            for(int i=1;i<=rings;i++)
            {
                float angle=PI*i/rings;
                float r=i==rings?0:Sin(angle);
                V b=center-V.Up*(Cos(angle)*radii.Y),u=V.Right*(r*radii.X),v=V.Back*(r*radii.Z);
                Sweep(a,b,x,z,u,v,color,sides,false);
                a=b;x=u;z=v;
            }
        }
        internal ArrayMesh Bake()
        {
            if(points.Count==0) return null;
            if(HeroModels.Enabled) return Rich();
            var arrays=new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex]=points.ToArray();
            arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
            arrays[(int)Mesh.ArrayType.TexUV]=uv.ToArray();
            arrays[(int)Mesh.ArrayType.Index]=indices.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
            return mesh;
        }
        // A tiny support hull for the roll. This also includes tall helmets,
        // horns and the tips of the plumes, which differ between combatants.
        internal V[] Hull()
        {
            if(points.Count==0) return Array.Empty<V>();
            var result=new List<V>();
            for(int x=-1;x<=1;x++)
            for(int y=-1;y<=1;y++)
            for(int z=-1;z<=1;z++)
            {
                V axis=new(x,y,z);
                if(axis==V.Zero) continue;
                V endpoint=points[0];
                float farthest=endpoint.Dot(axis);
                foreach(var p in points)
                {
                    float projection=p.Dot(axis);
                    if(projection<=farthest) continue;
                    endpoint=p;
                    farthest=projection;
                }
                if(!result.Contains(endpoint)) result.Add(endpoint);
            }
            return result.ToArray();
        }
    }

    const int Chest=0,Hips=1,Head=2,Cape=3,Apron=4;
    const int Thigh=5,Shin=6,Boot=7,Arm=8,Forearm=9,Fist=10,SideStride=6,Count=17;
    readonly MeshInstance3D[] bones=new MeshInstance3D[Count];
    readonly V[][] envelope=new V[Count][];
    ShaderMaterial finish, painted;
    Node3D rig;
    int kind;
    bool human;
    uint cloth,skin,steel,trim;
    float bulk;
    LookDef look;
    bool plated, bare, ragged, shackled;
    bool Plated=>plated;
    bool Sneak=>kind is 0 or 3 or 4;
    bool TwoHands=>kind is 1 or 2 or 6;

    public void Build(Fighter f)
    {
        if(rig==null)
        {
            AddChild(rig=new Node3D {Name="Rig"});
            finish=PartFinish();
            string[] names={"Chest","Belt","Head","Cape","Tabard","RThigh","RShin","RBoot","RArm","RBracer","RFist",
                "LThigh","LShin","LBoot","LArm","LBracer","LFist"};
            for(int i=0;i<Count;i++)
                rig.AddChild(bones[i]=new MeshInstance3D {Name=names[i],MaterialOverride=finish,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        kind=f.Kind;
        human=f.Human;
        look=f.Look>=0?FighterLooks.All[f.Look]:null;
        cloth=look!=null && look.Cloth!=0?look.Cloth:Sashes[kind]; skin=look!=null?look.Skin|(look.Fem?Smooth:0):human?0xb78369:Skin[kind];
        var top=look?.Top ?? LookTop.Class;
        plated=kind is 1 or 2 or 5 && top==LookTop.Class;
        bare=(kind==6 && top==LookTop.Class) || top==LookTop.Bare;
        ragged=top is LookTop.Rags or LookTop.Sack;
        shackled=look?.Has(LookMark.Shackles)==true;
        steel=Iron | (kind switch {1=>0x986438u,2=>0x716354u,5=>0x66717au,6=>0x63402fu,_=>0x524947u});
        trim=kind is 1 or 7 ? 0x02dba961 : kind==5 ? 0x02a49d89 : Brass;
        bulk=kind switch {1=>human?1.12f:1.23f,6=>1.19f,2 or 7=>.91f,3=>.89f,_=>1};
        float height=kind switch {1 when !human=>.89f,6=>human?1.065f:1.15f,3 when !human=>.94f,_=>1};
        if(look!=null){ height*=look.Height; bulk*=look.Bulk; }
        Scale=new V(height,height,height);
        var pieces=new MeshPart[Count];
        for(int i=0;i<Count;i++) pieces[i]=new MeshPart();
        Body(pieces[Chest],pieces[Hips],pieces[Apron]);
        Limbs(pieces,0,-1);
        Limbs(pieces,SideStride,1);
        if(look!=null) LookArt.Head(pieces[Head],look);
        else GladiatorHeads.Build(pieces[Head],f);
        GladiatorGear.Build(pieces[Fist],pieces[Fist+SideStride],pieces[Cape],f);
        for(int i=0;i<Count;i++) { if(!HeroModels.Enabled) bones[i].Mesh=pieces[i].Bake(); bones[i].MaterialOverride=finish; }
        painted=null;
        Sculpted(f);
        foreach(int i in new[] {Head,Cape,Apron,Boot,Boot+SideStride,Fist,Fist+SideStride})
            envelope[i]=pieces[i].Hull();
        gait=kind;clip="";hung=false;jolt=joltV=whip=whipV=V.Zero;blows=kind;age=length=0;
        Pose(0,0,0,0,0,0,0,0,0,false,false);
    }

    void Body(MeshPart chest,MeshPart belt,MeshPart skirt)
    {
        // A rigid cuirass over the flexible waist. Mantles and the head move independently.
        float w=bulk*(look?.Fem==true?.9f:1);
        uint coat=look?.Top switch {
            LookTop.Bare=>skin, LookTop.Rags=>0x6f5f48u, LookTop.Sack=>0x8f7a50u,
            LookTop.Robe=>cloth, LookTop.Leather=>0x4a2e22u,
            _=>kind==6?skin:kind==7?cloth:Plated?steel:Leather };
        chest.Ring(new(0,-.035f,0),new(0,.21f,0),new(.206f*w,.144f),new(.214f*w,.144f),coat);
        chest.Ring(new(0,.19f,0),new(0,.465f,0),new(.21f*w,.144f),new(.298f*w,.187f),coat);
        chest.Ring(new(0,.455f,0),new(0,.59f,0),new(.296f*w,.185f),new(.154f,.123f),coat);
        bool slim=look?.Fem==true;
        chest.Tube(new(0,.54f,0),new(0,.72f,.024f),slim?.092f:.119f,slim?.072f:.089f,kind==5 && look==null?Black:skin);
        for(int i=0;i<3;i++)
        {
            float y=.10f+i*.065f;
            if(Plated)
            {
                chest.Ring(new(0,y,0),new(0,y+.073f,0),new(.239f*w,.176f),new(.22f*w,.154f),steel);
                chest.Ring(new(0,y,0),new(0,y+.013f,0),new(.24f*w,.18f),new(.24f*w,.18f),trim);
            }
            else if(bare)
                foreach (int s in new[]{-1,1}) chest.Orb(new(s*.063f,y+.048f,.121f),new(.061f,.057f,.046f),skin,6,4);
        }
        if (Plated)
        {
            // Folded breastplate ridge catches the warm side light.
            V crest=new(0,.431f,.241f);
            V top=new(0,.54f,.179f),point=new(0,.214f,.192f);
            foreach(int s in new[]{-1,1})
            {
                V side=new(s*.258f*w,.434f,.127f),bottom=new(s*.186f*w,.275f,.118f);
                chest.Tri(top,side,crest,steel);
                chest.Tri(crest,side,bottom,steel);
                chest.Tri(crest,bottom,point,steel);
                chest.Tube(side,top,.014f,.017f,trim,5);
                chest.Tube(point,bottom,.018f,.014f,trim,5);
            }
            chest.Tube(crest,point,.012f,.007f,trim,5);
        }
        else if(bare)
        {
            foreach(int s in new[]{-1,1}) chest.Orb(new(.12f*w*s,.415f,.117f),new(.164f,.115f,.086f),skin);
        }
        if(ragged) Rags(chest,coat,w);
        if(shackled)
        {
            // Iron slave collar with a ring for the chain.
            chest.Ring(new(0,.545f,.01f),new(0,.615f,.016f),new(.142f,.13f),new(.136f,.124f),0x02403a38,10);
            chest.Orb(new(0,.555f,.145f),new(.034f,.04f,.016f),0x025a524c,6,3);
        }
        // Leather baldric, inset brass buckle and chest rings.
        int slant=kind==6?-1:1;
        V upper=new(-slant*.225f*w,.581f,.128f), mid=new(0,.334f,Plated?.232f:.196f), lower=new(slant*.179f*w,.055f,.132f);
        void Band(V a,V b)
        {
            V e=new(.041f,.028f*slant,0);
            chest.Quad(a-e,b-e,b+e,a+e,Strap);
            chest.Tube(a-e,b-e,.009f,.009f,Black,5);
            chest.Tube(a+e,b+e,.009f,.009f,Black,5);
            for(int i=0;i<4;i++) chest.Orb(a.Lerp(b,(i+.5f)/4),new(.012f,.012f,.015f),trim,5,3);
        }
        if(!ragged)
        {
            Band(upper,mid); Band(mid,lower);
            chest.Orb(mid,new(.067f,.076f,.032f),trim,8,4);
            chest.Orb(mid+V.Back*.029f,new(.043f,.051f,.023f),kind==7?0x01c13005u:Black,6,4);
        }
        uint scarf=ragged?Shade(coat):cloth;
        chest.Ring(new(0,.519f,0),new(0,.593f,.019f),new(.232f*w,.171f),new(.183f,.151f),scarf,10);
        chest.Ring(new(0,.58f,0),new(0,.643f,.012f),new(.184f,.154f),new(.153f,.139f),Plated?trim:scarf);

        foreach(int s in new[]{-1,1})
        {
            V location=new(s*.297f*w,.477f,0);
            if(ragged) continue;
            if(Plated || (kind==6 && s==1) || kind==7)
            {
                float r=(kind==1?.177f:.15f)*w;
                chest.Orb(location+V.Up*.043f,new(r,.119f,r*1.04f),steel);
                for(int i=0;i<2;i++)
                {
                    V a=location+new V(s*(.015f+i*.015f),-.023f-i*.056f,0);
                    float size=r+.012f-i*.013f;
                    chest.Ring(a,a+V.Up*.081f,new(size,size),new(size*.87f,size*.9f),steel);
                    chest.Ring(a,a+V.Up*.016f,new(size+.005f,size+.005f),new(size,size),trim);
                }
                foreach(int j in new[]{-1,0,1})
                {
                    V bolt=location+new V(j*.55f,.13f,j==0?1:.85f)*r;
                    chest.Orb(bolt,new(.018f,.018f,.014f),trim,5,3);
                    if(kind is 1 or 6)
                    {
                        V basePoint=location+new V(s*.071f,.111f,j*.097f);
                        chest.Tube(basePoint,basePoint+new V(s*.068f,.137f-Abs(j)*.041f,j*.055f),.038f,0,trim,6);
                    }
                }
            }
            else if(kind!=6)
            {
                chest.Orb(location,new(.135f,.104f,.138f),cloth);
                chest.Orb(location+new V(-.039f*s,.049f,.106f),new(.04f,.045f,.034f),trim,7,4);
            }
        }

        belt.Ring(new(0,-.117f,0),new(0,.104f,0),new(.239f*w,.166f),new(.215f*w,.139f),Black);
        belt.Ring(new(0,.016f,0),new(0,.12f,0),new(.252f*w,.19f),new(.229f*w,.176f),Leather,12);
        for(int i=0;i<12;i++)
        {
            float x=Sin(i*Tau/12),z=Cos(i*Tau/12);
            V rivet=new(.251f*w*x,.074f,.186f*z);
            belt.Orb(rivet,new(.018f,.022f,.018f),trim,5,3);
            V a=new(x*.26f*w,.021f,z*.176f),b=new(x*.301f*w,-.159f-Abs(x)*.079f,z*.219f);
            V e=new(z*.061f*w,0,-x*.054f);
            belt.Quad(a-e,a+e,b+e,b-e,Plated?steel:Strap);
            belt.Tri(b-e,b+e,b-V.Up*.043f,Plated?trim:Leather);
        }
        belt.Box(new(0,.064f,.198f),new(.128f,.111f,.036f),trim);
        belt.Box(new(0,.064f,.218f),new(.083f,.069f,.016f),Black);
        belt.Box(new(.021f,.064f,.229f),new(.081f,.016f,.016f),trim);
        belt.Box(new(-.242f*w,.02f,.093f),new(.096f,.136f,.123f),Strap);
        belt.Box(new(-.246f*w,.068f,.097f),new(.108f,.055f,.134f),Leather);

        // Ragged fabric panels below the belt.
        int strips=kind==7?20:9;
        float length=kind switch {7=>.863f,1=>.58f,2=>.641f,6=>.416f,_=>.328f};
        for(int i=0;i<strips;i++)
        {
            float span=kind==7?Tau:1.51f;
            float a=(i/(float)strips-.5f)*span,b=a+span/strips;
            float len=length*(.78f+.166f*Sin(17*i+kind));
            V Hem(float angle,float t)
            {
                float flare=kind==7?.22f:.071f;
                return new(Sin(angle)*(.26f*w+t*flare),-t*len,Cos(angle)*(.222f+flare*t)+.015f*Sin(i*3f));
            }
            uint dye=look?.Top==LookTop.Sack?(i%3==1?0x7a6640u:0x8f7a50u):i%3==2 && i%2!=0?Leather:cloth;
            skirt.Quad(Hem(a,0),Hem(b,0),Hem(b,1),Hem(a,1),dye);
            skirt.Tri(Hem(a,1),Hem(b,1),Hem(a+.02f,1.144f),dye);
            if(i==0 || i==strips-1) skirt.Tube(Hem(a,0),Hem(a,1),.013f,.007f,Linen,4);
        }
    }

    static uint Shade(uint c)=>((c>>16&255)*4/5<<16)|((c>>8&255)*4/5<<8)|((c&255)*4/5);

    // A torn tunic or a sackcloth shirt: frayed hem, patches and coarse stitches.
    void Rags(MeshPart chest,uint coat,float w)
    {
        bool sack=look?.Top==LookTop.Sack;
        uint shade=sack?0x6b5a3au:0x4f4232u, patch=sack?0x7a6640u:0x8a7656u;
        for(int i=0;i<14;i++)
        {
            float a=i*Tau/14,b=(i+1)*Tau/14;
            float len=.07f+.06f*Abs(Sin(i*2.3f+kind));
            V At(float t,float y,float r)=>new(Sin(t)*.212f*w*r,y,Cos(t)*.15f*r);
            chest.Tri(At(a,-.03f,1.02f),At(b,-.03f,1.02f),At((a+b)*.5f+.05f,-.03f-len,1.06f),i%3==0?shade:coat);
        }
        // Patches and a tear on the front, a coarse seam down the side.
        chest.Quad(new(-.11f*w,.3f,.19f),new(-.02f*w,.31f,.205f),new(-.03f*w,.2f,.2f),new(-.12f*w,.19f,.185f),patch);
        chest.Tri(new(.08f*w,.16f,.192f),new(.15f*w,.12f,.18f),new(.1f*w,.05f,.19f),shade);
        for(int i=0;i<5;i++)
        {
            float y=.04f+i*.08f;
            chest.Tube(new(.2f*w,y,.07f),new(.215f*w,y+.03f,.06f),.006f,.006f,0x2a2018,4);
        }
        // Rope belt instead of a baldric.
        chest.Ring(new(0,-.02f,0),new(0,.02f,0),new(.222f*w,.158f),new(.22f*w,.156f),0xa08a5a,10);
        chest.Tube(new(.05f,0,.16f),new(.07f,-.15f,.17f),.012f,.01f,0xa08a5a,4);
        if(!sack)
        {
            // One bare shoulder: the rag hangs off a single strap.
            chest.Tube(new(-.12f*w,.58f,.1f),new(-.2f*w,.4f,.15f),.03f,.03f,coat,5);
        }
    }

    // Each segment is modeled along local -Y. Pose supplies joint positions.
    const float Segment=.4f;
    void Limbs(MeshPart[] pieces,int start,int side)
    {
        var thigh=pieces[start+Thigh];
        var shin=pieces[start+Shin];
        var boot=pieces[start+Boot];
        var arm=pieces[start+Arm];
        var wrist=pieces[start+Forearm];
        var hand=pieces[start+Fist];
        float w=bulk*(look?.Fem==true?.82f:1);
        V Down(float y)=>V.Down*y;
        uint pants=look==null?(kind is 3 or 6?skin:kind==7?cloth:Black)
            :look.Top==LookTop.Bare?0x3a2a20u:kind==7?cloth:ragged?0x4a3c2eu:0x2e2622u;
        thigh.Tube(V.Zero,Down(.395f),.134f*w,.094f*w,pants);
        thigh.Orb(Down(.177f),new(.12f*w,.199f,.136f*w),pants);
        thigh.Tube(Down(.226f),Down(.267f),.134f*w,.129f*w,Leather);
        thigh.Tube(Down(.267f),Down(.282f),.129f*w,.128f*w,trim);
        if(Plated)
        {
            thigh.Ring(Down(.236f),Down(.11f),new(.152f*w,.161f),new(.146f*w,.164f),steel);
            thigh.Ring(Down(.24f),Down(.219f),new(.155f*w,.17f),new(.156f*w,.168f),trim);
        }
        shin.Tube(V.Zero,Down(.4f),.097f*w,.068f*w,Plated?steel:Leather);
        shin.Orb(new(0,-.126f,-.02f),new(.104f*w,.182f,.103f*w),Plated?steel:pants);
        shin.Orb(new(0,-.018f,.049f),new(.111f*w,.114f,.101f),Plated?steel:Leather,7,4);
        shin.Orb(new(0,-.006f,.14f),new(.025f,.027f,.019f),trim,6,3);
        for(int i=0;i<3;i++)
        {
            float y=.123f+.111f*i,r=(.12f-i*.014f)*w;
            shin.Tube(Down(y),Down(y+.041f),r,r-.007f,i==1?Strap:steel);
            shin.Tube(Down(y),Down(y+.01f),r+.004f,r+.004f,trim);
        }
        // Low heel and tapered armored toe.
        boot.Ring(new(0,-.109f,.063f),new(0,-.073f,.063f),new(.112f*w,.196f),new(.11f*w,.197f),Black);
        boot.Ring(new(0,-.074f,.063f),new(0,.025f,0),new(.113f*w,.198f),new(.084f*w,.109f),Leather);
        boot.Orb(new(0,-.044f,.16f),new(.098f*w,.06f,.111f),Plated?steel:Strap,8,4);
        boot.Tube(new(-.1f*w,-.025f,.129f),new(.1f*w,-.025f,.129f),.017f,.017f,trim,5);

        uint sleeve=kind switch {7=>cloth,1 or 5=>steel,_=>skin};
        arm.Orb(V.Zero,new(.108f*w,.119f,.12f*w),sleeve);
        arm.Tube(V.Zero,Down(.399f),.086f*w,.068f*w,sleeve);
        arm.Orb(new(0,-.2f,.006f),new(.094f*w,.148f,.102f*w),sleeve);
        arm.Tube(Down(.27f),Down(.307f),.092f*w,.084f*w,Leather);
        arm.Tube(Down(.297f),Down(.31f),.088f*w,.088f*w,trim);
        wrist.Tube(V.Zero,Down(.34f),.076f*w,.062f*w,kind==5?Linen:skin);
        wrist.Orb(V.Zero,new(.086f*w,.083f,.091f),sleeve);
        wrist.Tube(Down(.072f),Down(.292f),.099f*w,.076f*w,Plated?steel:Leather);
        for(int i=0;i<3;i++)
        {
            float y=.064f+i*.107f, r=(.107f-i*.01f)*w;
            wrist.Tube(Down(y),Down(y+.025f),r,r,i==1?Strap:trim);
            wrist.Orb(new(side*r,-y,.003f),new(.018f,.02f,.021f),trim,5,3);
        }
        if(shackled)
        {
            // Iron manacle with a short broken chain.
            wrist.Tube(Down(.24f),Down(.31f),.094f*w,.09f*w,0x02403a38,8);
            for(int i=0;i<3;i++) wrist.Tube(new(side*.07f*w,-.3f-.045f*i,.02f),new(side*.075f*w,-.33f-.045f*i,.02f),.016f,.016f,0x025a524c,5);
        }
        if(kind==7 && look?.Top is null or LookTop.Class or LookTop.Robe)
        {
            wrist.Tube(V.Zero,Down(.259f),.126f,.178f,cloth);
            wrist.Tube(Down(.249f),Down(.273f),.18f,.19f,trim);
        }
        uint glove=Plated?steel:kind is 6 or 7?skin:Strap;
        hand.Orb(V.Zero,new(.085f*w,.102f*w,.075f*w),glove);
        hand.Orb(new(-side*.05f,.044f,.029f),new(.054f,.056f,.057f),glove,6,4);
        for(int j=0;j<4;j++)
        {
            float y=(j-1.5f)*.042f;
            hand.Tube(new(-.053f*w,y,.056f),new(.057f*w,y,.056f),.022f,.021f,glove,5);
        }
    }

    string clip="";
    float age,length,sign=1,gait;
    // Art clips are split at `strike`: the part before it follows the fighter's
    // windup, so a leap lands exactly when the simulation resolves the hit.
    // Art clips play three beats: a wind-back before `strike`, a held snap at
    // it, and a slower follow-through after it.
    float strike,turns,freeze;
    bool released,flowing;
    float nodShake;
    public bool Channelling=>clip is "whirl" or "flurry" or "jabs" or "kneel" && age<length;
    public void React(string key,float direction=1f,float hold=0,bool art=false)
    {
        if(clip=="roll" || (key=="stagger" && clip=="backstep")) return;
        if(key=="stagger") struck=true;
        length=key switch {
            "roll"=>.50f, "backstep"=>.36f, "parry"=>.28f, "guard"=>.38f,
            "stagger"=>.35f, "heavy"=>.66f, "thrust"=>.45f, "cast"=>.58f,
            "riposte"=>.38f, "spin"=>.62f,
            "leap"=>.95f, "flip"=>.85f, "dash"=>.7f, "bash"=>.62f, "blink"=>.62f, "roar"=>.9f,
            "launch"=>.8f, "kick"=>.8f, "throw"=>.7f, "stomp"=>.85f, "skycall"=>.95f, "backflip"=>.85f,
            "whirl"=>hold/.85f, "flurry" or "jabs"=>hold/.8f, "kneel"=>hold/.75f, _=>0 };
        strike=key switch {
            "leap" or "flip"=>.62f, "dash"=>.7f, "bash" or "kick" or "skycall"=>.6f, "blink" or "roar" or "launch"=>.5f,
            "throw" or "stomp"=>.55f, "backflip"=>.4f, "whirl"=>.15f, "flurry" or "jabs"=>.2f, "kneel"=>.25f,
            "heavy" or "cast"=>art?.56f:0, "thrust" or "riposte"=>art?.42f:0, "spin"=>art?.3f:0, _=>0 };
        released=false;
        freeze=0;
        flowing=key is "whirl" or "flurry" or "jabs" or "kneel";
        turns=Max(1,Round(hold*3));
        sign=direction<0?-1:1;
        clip=length>0?key:"";
        age=0;
    }

    static Basis Pitch(float x)=>new(V.Right,x);
    static Basis Yaw(float y)=>new(V.Up,y);
    static Basis Roll(float z)=>new(V.Back,z);
    static float Ease(float from,float to,float t)
    {
        float u=Math.Clamp((t-from)/(to-from),0,1);
        return u*u*(3-2*u);
    }
    // Position a hand from the grip axis and cutting-edge direction.
    static Basis Grip(V axis,V forward)
    {
        V up=axis.LengthSquared()<.0001f?V.Up:axis.Normalized();
        if(Abs(up.Dot(forward))>.98f) forward=V.Down;
        V x=up.Cross(forward).Normalized();
        return new Basis(x,up,x.Cross(up));
    }
    void Set(int index,V pos,Basis frame)
    {
        bones[index].Transform=new Transform3D(painted==null?frame:frame*Basis.FromScale(fit[index]),pos);
        if(painted!=null && index is Fist or Fist+SideStride) hands[index==Fist?0:1].Basis=Basis.Identity;
    }
    static Basis Stretch(Basis frame,float length)=>new(frame.X,frame.Y*length,frame.Z);

    // Analytic two-link IK with pole direction. A planted foot remains planted
    // while pelvis and spine turn independently during an attack.
    void Limb(int bone,V a,V b,V pole,float span)
    {
        V delta=b-a;
        float d=Max(.002f,delta.Length());
        V axis=delta/d;
        V bend=pole-axis*axis.Dot(pole);
        if(bend.LengthSquared()<.0001f) bend=axis.Cross(V.Right);
        V joint=(a+b)*.5f+bend.Normalized()*Sqrt(Max(.0004f,span*span-d*d*.25f));
        void SegmentTo(int index,V start,V end)
        {
            V y=(start-end).Normalized();
            V x=y.Cross(Abs(y.Z)>.985f?V.Right:V.Back).Normalized();
            Set(index,start,new Basis(x,y*(start.DistanceTo(end)/Segment),x.Cross(y)));
        }
        SegmentTo(bone,a,joint);
        SegmentTo(bone+1,joint,b);
    }

    public void Pose(float clock,float dt,float heading,float move,float windup,float swing,
        float hit,float evade,float death,bool hover,bool ultimate)
    {
        age+=dt;
        if(strike>0 && !released)
        {
            if(windup>0) age=strike*length*(1-windup);
            else { released=true; age=strike*length; freeze=flowing?0:.07f; }
        }
        else if(strike>0 && !flowing)
        {
            // Hold the moment of impact, then let the body settle slowly.
            if(freeze>0){ freeze-=dt; age-=dt; }
            else age-=dt*.28f;
        }
        if(age>=length || death>0) clip="";
        float t=clip.Length==0?0:age/length;
        float Pulse(float peak,float hold)=>Ease(0,peak,t)*(1-Ease(hold,1,t));
        float curl=clip=="roll"?Pulse(.24f,.75f):0;
        float somersault=clip=="roll"?Ease(.055f,.95f,t):0;
        float backstep=clip=="backstep"?Sin(t*PI):0;
        float parry=clip=="parry"?Pulse(.22f,.42f):0;
        float guard=clip=="guard"?Pulse(.22f,.6f):0;
        float stagger=clip=="stagger"?Pulse(.25f,.42f):0;
        float spin=clip=="spin"?Pulse(.21f,.74f):0;
        float spinAngle=clip=="spin"?sign*Tau*Ease(.02f,.94f,t):0;
        float raise=clip is "heavy" or "cast"?Pulse(.34f,.42f)*(1-Ease(.4f,.68f,t)):0;
        float cast=clip=="cast"?Pulse(.3f,.73f):0;
        float cut=clip is "heavy" or "cast"?Ease(.39f,.61f,t)*(1-Ease(.68f,1,t)):0;
        float thrust=clip is "thrust" or "riposte"?Ease(.14f,.47f,t)*(1-Ease(.62f,1,t)):0;
        float Span(float a,float b,float c,float d)=>Ease(a,b,t)*(1-Ease(c,d,t));
        float Arc(float from,float span)=>Sin(PI*Math.Clamp((t-from)/span,0,1));
        float hop=0,crouch=0,vanish=0,kick=0,knee=0,roar=0,sky=0,lunge=0,alt=0,rise=0,coil=0,fan=0,fanned=0,other=0,tuck=0;
        switch(clip)
        {
            case "leap":
                coil=Span(0,.14f,.16f,.3f); hop=1.9f*Arc(.18f,.46f); tuck=Span(.2f,.34f,.5f,.62f);
                raise=Span(.2f,.42f,.55f,.64f); cut=Span(.55f,.64f,.82f,1);
                crouch=.2f*coil+.24f*Span(.6f,.66f,.8f,1);
                break;
            case "flip":
                coil=Span(0,.12f,.14f,.24f); somersault=Ease(.2f,.62f,t); hop=.9f*Arc(.18f,.46f);
                curl=.6f*Span(.2f,.3f,.5f,.62f);
                raise=Span(.3f,.5f,.56f,.64f); cut=Span(.56f,.64f,.82f,1);
                crouch=.22f*Span(.6f,.66f,.8f,1);
                break;
            case "backflip":
                thrust=Span(.2f,.4f,.44f,.58f); somersault=-Ease(.4f,.92f,t); hop=.85f*Arc(.38f,.56f);
                curl=.55f*Span(.44f,.54f,.78f,.92f);
                break;
            case "dash": thrust=Span(.1f,.3f,.82f,1); lunge=Span(.1f,.3f,.7f,.88f); break;
            case "bash": guard=Span(.08f,.3f,.8f,1); lunge=Span(.1f,.3f,.62f,.8f); break;
            case "blink":
                coil=Span(0,.25f,.45f,.5f); vanish=Span(.3f,.5f,.5f,.64f);
                thrust=Span(.5f,.62f,.8f,1);
                break;
            case "whirl":
                spin=Span(.04f,.15f,.92f,1);
                spinAngle=sign*Tau*turns*Math.Clamp((t-.12f)/.86f,0,1);
                break;
            case "flurry": case "jabs":
                float beat=t>.2f?Sin(PI*(clip=="jabs"?4:5)*(t-.2f)/.8f):0;
                coil=Span(0,.12f,.15f,.2f); alt=beat;
                if(clip=="jabs"){ if(kind==4 && beat<0) other=-beat; else thrust=Abs(beat); lunge=.35f*Abs(beat); }
                else
                {
                    // Cuts from right to left and straight back again, the hips leading each one.
                    fanned=Span(.08f,.2f,.9f,1); fan=t<.2f?1:Cos(PI*5*(t-.2f)/.8f); alt=0; crouch=.07f*fanned; hop=.05f*Abs(beat);
                }
                break;
            case "roar": roar=Span(.15f,.45f,.75f,1); crouch=.14f*Span(0,.15f,.2f,.42f); break;
            case "launch":
                coil=Span(0,.3f,.4f,.5f); crouch=.26f*Span(0,.3f,.42f,.52f);
                rise=Span(.42f,.54f,.8f,1); hop=.42f*Arc(.46f,.4f); tuck=.45f*Span(.48f,.6f,.7f,.84f);
                break;
            case "kick": hop=.62f*Arc(.25f,.5f); kick=Span(.35f,.58f,.7f,.9f); break;
            case "throw":
                raise=Span(.1f,.4f,.47f,.58f); cut=Span(.47f,.58f,.8f,1); hop=.16f*Arc(.4f,.3f);
                break;
            case "stomp":
                knee=Span(.1f,.4f,.5f,.56f); sky=.5f*Span(.1f,.4f,.5f,.6f);
                crouch=.24f*Span(.5f,.57f,.8f,1);
                break;
            case "kneel": crouch=.36f*Span(.05f,.25f,.92f,1); thrust=Span(.1f,.25f,.92f,1); break;
            case "skycall": sky=Span(.1f,.4f,.58f,.7f); cut=Span(.58f,.7f,.85f,1); break;
        }
        float snap=0,settle=0;
        if(strike>0 && !flowing && clip!="")
        {
            float wind=Span(0,strike*.35f,strike*.5f,strike*.78f);
            if(clip is "thrust" or "riposte" or "dash" or "bash" or "kick" or "spin" or "roar" or "stomp") coil=Max(coil,.85f*wind);
            else { coil=Max(coil,.4f*wind); crouch+=.1f*wind; }
            snap=Span(strike-.03f,strike+.02f,strike+.07f,strike+.24f);
            settle=Span(strike+.1f,strike+.26f,.82f,1);
            crouch+=.07f*snap+.06f*settle;
        }
        float quick=clip==""?Ease(1,.78f,swing)*Ease(0,.68f,swing):0;
        if(roar>0) nodShake=.05f*roar*Sin(age*58); else nodShake=0;
        float swingStrike=Max(cut,quick);
        float attack=Max(thrust,swingStrike);
        float set=clip=="" && windup>0 ? .21f+.79f*Ease(1,.15f,windup):coil;
        float defend=Max(parry,guard);
        float flinch=Max(hit*.6f,stagger)*(1-curl);
        // Knees give first, then the body drops and settles with one short bounce.
        float drop=Math.Clamp((death-.1f)/.5f,0,1);
        float fall=death<=0?0:drop<1?drop*drop*(1.7f-.7f*drop):1-.07f*Sin(PI*Math.Clamp((death-.6f)/.24f,0,1));
        crouch+=.2f*Ease(0,.16f,death)*(1-drop);
        Direct(t,fall>0?0:windup,fall>0?0:swing);
        actWeight*=(1-curl)*(1-fall)*(1-flinch);
        float sidestep=clip==""?evade:0;
        float leap=.28f*backstep+.17f*spin+.1f*sidestep+hop;
        float sneak=kind==3?.35f:kind==0?.327f:kind==4?.184f:kind==6?.108f:.00f;
        float breath=Sin(clock*3+kind*2.7f);
        var walk=Walks[kind]; gait+=dt*(6+move*5)/Mathf.Lerp(1,walk.Step,move);
        float stride=move*(1-curl)*(1-attack)*(1-defend)*(1-fall);
        float sway=Sin(gait)*stride;
        float h=.939f-.22f*sneak+.015f*breath-(.050f+walk.Sink)*move-.052f*walk.Bounce*Abs(sway)
            -.09f*attack-.083f*defend-.046f*set-.065f*stagger-crouch;
        float rest=(1-stride)*(1-fall)*Sin(clock*.83f+kind*1.9f);
        V pelvis=new(.052f*walk.Roll*sway+.030f*rest-.085f*sign*sidestep,h+.018f*walk.Bounce*stride*Cos(2*gait),.269f*attack-.098f*set-.131f*flinch-.094f*backstep+.12f*snap);
        float twist=.125f+.07f*rest+.27f*walk.Twist*sway+.44f*attack-.61f*set-.4f*raise-.37f*defend+.31f*spin+.45f*alt-.5f*rise+.32f*snap-.62f*fan*fanned-.44f*other;
        float lean=.064f+sneak+walk.Lean*stride+.035f*walk.Bounce*stride*Cos(2*gait+.6f)+.27f*attack+.092f*defend-.222f*backstep-.51f*flinch-.34f*raise
            +.38f*lunge-.42f*roar-.62f*kick-.2f*sky-.3f*rise+.5f*crouch+.16f*snap+.07f*settle;
        lean=Mathf.Lerp(lean,1.36f,curl);
        float tilt=-.085f*walk.Roll*sway+.022f*rest+.19f*sidestep+.125f*sign*parry+.22f*stagger;
        float nod=0;
        if(actWeight>0)
        {
            float drive=Drive[kind]; pelvis=pelvis.Lerp(new V(0,.939f-.22f*sneak,0)+At(k=>k.Hip)*new V(drive,Mathf.Lerp(1,drive,.5f),drive),actWeight);
            twist=Mathf.Lerp(twist,At(k=>k.Twist)*drive,actWeight); lean=Mathf.Lerp(lean,At(k=>k.Lean)*Mathf.Lerp(1,drive,.6f)+.6f*sneak,actWeight);
            tilt=Mathf.Lerp(tilt,At(k=>k.Tilt)*drive*1.3f,actWeight); nod=At(k=>k.Nod)*actWeight;
        }
        // A blow runs through the whole body on top of whatever it is doing.
        Rattle(dt,hit,struck,actWeight>0 && actDown);
        float give=(1-curl)*(1-fall);
        pelvis+=new V(.10f*jolt.Z,-.10f*Abs(jolt.X)-.05f*Max(0,jolt.Y),-.16f*jolt.X)*give;
        lean+=(-.52f*jolt.X+.30f*jolt.Y)*give; twist+=.62f*jolt.Z*give; tilt+=-.34f*jolt.Z*give;
        Basis core=Roll(tilt)*Pitch(lean)*Yaw(twist);
        Basis waist=Yaw(twist*.38f-.30f*walk.Twist*sway)*Roll(.07f*walk.Roll*sway);
        V crown=pelvis+core*new V(0,.786f,.045f+.028f*sneak);
        Set(Chest,pelvis,core);
        Set(Hips,pelvis,waist);
        Set(Head,crown,Yaw(twist*.23f+.20f*rest-.10f*walk.Twist*sway+.55f*whip.Z*give)*Pitch(.021f+nod+lean*.33f-.62f*whip.X*give+.30f*whip.Y*give-.03f*walk.Bounce*stride*Cos(2*gait+.2f)+.97f*curl-.09f*raise-.12f*flinch-.45f*roar-.3f*sky+nodShake)*Roll(tilt*.45f-.38f*whip.Z*give));
        float flap=.03f+.047f*breath+.35f*stride+.53f*spin+.18f*attack;
        flap+=.3f*lean*(1-curl)*(1-fall)+.12f*fall;
        float hem=-.163f-.26f*attack-.14f*stride;
        Hang(dt,pelvis,flap,hem,twist+spin*.6f);
        Basis cloak=Yaw(drapeTurn)*Pitch(curl+fall>.3f?flap:drapeAngle);
        Set(Cape,pelvis+core*new V(0,.581f,-.174f),
            new Basis(cloak.X,cloak.Y*(1-.77f*curl-.48f*fall),cloak.Z*(1-.63f*curl)));
        Set(Apron,pelvis+new V(0,.024f,0),Stretch(waist*Pitch(curl+fall>.3f?hem:hemAngle),
            1-.77f*curl-.058f*defend));

        for(int side=-1;side<=1;side+=2)
        {
            int i=side==-1?0:SideStride;
            float stretch=side*Sin(gait)*.350f*walk.Step*stride;
            float up=Max(0,side*Cos(gait))*.194f*walk.Lift*stride;
            V foot=new(side*(.237f*bulk+.1f*sneak+.055f*defend),.11f+up,
                side*(.182f*(1-stride)-.102f*set-.083f*defend)+stretch);
            foot.Z+=side<0?.241f*attack:.129f*attack;
            foot+=side<0?new V(.1f,.82f,1.0f)*kick+new V(0,.56f,.2f)*knee:new V(0,.3f,-.34f)*kick;
            foot.Z+=side*-.3f*lunge;
            foot+=(side<0?new V(.02f,.20f,-.30f):new V(-.02f,.46f,.12f))*tuck;   // legs drawn up in the air, one ahead of the other
            if(side<0 && flinch>0) foot+=new V(-.05f,.10f*Sin(PI*Min(1,2.2f*t)),-.24f)*(clip=="stagger"?flinch:0);   // the back foot catches the weight
            foot+=new V(.09f*side*fall,.171f*backstep*(side<0?1:.2f),-.198f*spin*side);
            float heel=stride*(.62f*Max(0,side*Cos(gait))*Max(0,-side*Sin(gait))-.2f*Max(0,side*Sin(gait)));
            if(actWeight>0)
            {
                V planted=new V(side*(.237f*bulk+.1f*sneak),.11f,side*.182f)+At(k=>side<0?k.FootR:k.FootL)*new V(1,1.2f,Drive[kind]);
                foot=foot.Lerp(planted,actWeight); heel=Mathf.Lerp(heel,side<0?At(k=>k.Heel):0,actWeight);
            }
            foot.Y+=.1f*Max(0,heel);
            foot=foot.Lerp(pelvis+new V(side*.208f,-.301f,.034f),curl);
            Set(Boot+i,foot,Yaw(side*(.248f+.44f*fall))*Pitch(.08f*up+heel*(1-curl)+.37f*curl));
            V hip=pelvis+waist*new V(side*.137f*bulk,-.022f,0);
            Limb(Thigh+i,hip,foot,new V(.35f*side,0,1),.437f);
        }

        // Weapon arcs and hand constraints. Both hands follow the same rigid
        // shaft on long weapons rather than being posed independently.
        V right=new(-.427f*bulk,.09f+.034f*breath,.416f+.16f*sneak+.20f*walk.Arms*sway);
        V left=new(.424f*bulk,.092f+.037f*breath,.426f+.128f*sneak-.20f*walk.Arms*sway);
        float dip=stride*Cos(2*gait+.9f); right.Y+=.030f*walk.Bounce*dip+.05f*walk.Arms*Max(0,sway); left.Y+=.030f*walk.Bounce*dip+.05f*walk.Arms*Max(0,-sway);
        V blade=kind switch {
            0=>new(-.12f,.30f,1f), 1=>new(-.73f,.55f,-.499f),
            2=>new(-.75f,.51f,.63f), 3=>new(-.42f,.20f,.88f),
            4=>new(-.66f,.34f,.42f), 5=>new(.10f,.42f,.90f),
            6=>new(-.921f,.282f,.238f), _=>new(-.105f,1,.086f)};
        V second=kind==4?new(.50f,.46f,.66f):V.Up;
        if(TwoHands) right=new(-.228f,.25f+.022f*breath,.456f+.053f*sway);
        if(kind==1) right=new(-.37f,.29f+.017f*breath,.36f+.046f*sway);
        if(kind==5) left=new(.319f,.32f,.574f);
        if(kind==7) left=new(.434f,.368f,.563f);
        right+=set*new V(-.138f,.124f,-.329f);
        blade=blade.Lerp(new V(-.79f,.5f,-.35f),set);
        right=right.Lerp(new(-.214f,.979f,.121f),raise);
        blade=blade.Lerp(new V(-.26f,.535f,-.82f),raise);
        right=right.Lerp(new V(.098f,.18f,.85f),swingStrike);
        blade=blade.Lerp(new V(.16f,-.38f,1),swingStrike);
        left=left.Lerp(new V(.627f,.244f,-.069f),attack);
        second=second.Lerp(new V(.089f,.108f,.98f),swingStrike);
        right=right.Lerp(new V(-.061f,.418f,1.03f),thrust);
        blade=blade.Lerp(new V(0,.048f,1),thrust);
        right=right.Lerp(new(-.531f,.702f,.384f),cast);
        blade=blade.Lerp(new V(-.25f,1,.184f),cast);
        left=left.Lerp(new(.158f,.493f,.722f),cast);
        right=right.Lerp(new(-.74f,.52f,.02f),roar);
        blade=blade.Lerp(new V(-.62f,.76f,.2f),roar);
        left=left.Lerp(new(.74f,.52f,.02f),roar);
        right=right.Lerp(new(-.26f,1.02f,.14f),sky);
        blade=blade.Lerp(new V(-.1f,1,.1f),sky);
        left=left.Lerp(new(.3f,1,.14f),sky);
        right=right.Lerp(new(-.1f,1.02f,.42f),rise);
        blade=blade.Lerp(new V(.05f,.92f,.4f),rise);
        right=right.Lerp(new(-.52f,.3f,-.22f),kick);
        left=left.Lerp(new(.52f,.32f,-.2f),kick);
        right=right.Lerp(new V(-.65f,.346f,.474f),spin);
        blade=blade.Lerp(new V(-1,.051f,.27f),spin);
        left=left.Lerp(new V(.739f,.426f,.362f),spin);
        second=second.Lerp(new V(.991f,.012f,.32f),spin);
        right=right.Lerp(new(-.211f+.15f*sign*parry,.394f,.61f),defend);
        blade=blade.Lerp(new V(.72f,.63f,.047f),defend);
        left=left.Lerp(new(.107f,.476f,.681f),defend);
        second=second.Lerp(new V(-.586f,.81f,.08f),kind==4?defend:0);
        if(other>0){ left=left.Lerp(new V(.061f,.418f,1.03f),other); second=second.Lerp(new V(0,.048f,1),other); }
        if(fanned>0)
        {
            right=right.Lerp(new V(-.06f-.44f*fan,.36f+.20f*fan,.60f+.16f*(1-fan*fan)),fanned); blade=blade.Lerp(new V(-.95f*fan,.20f+.35f*fan,.80f-.45f*Abs(fan)),fanned);
            if(kind==4){ left=left.Lerp(new V(.10f+.40f*fan,.36f-.20f*fan,.52f+.14f*(1-fan*fan)),fanned); second=second.Lerp(new V(.95f*fan,.20f-.35f*fan,.80f-.45f*Abs(fan)),fanned); }
            else left=left.Lerp(new V(.50f,.34f+.08f*fan,.10f+.16f*fan),kind==5?.35f*fanned:fanned);
        }
        V edge=V.Back,edge2=V.Back;
        if(actWeight>0)
        {
            float wide=TwoHands?1:Max(1,bulk);
            right=right.Lerp(At(k=>k.Hand)*new V(wide,1,1),actWeight); blade=blade.Normalized().Lerp(At(k=>k.Axis).Normalized(),actWeight);
            edge=edge.Lerp(At(k=>k.Edge),actWeight);
            if(!TwoHands)
            {
                // Shields stay up; empty hands and second blades follow the act.
                float free=kind==5?.45f:1; left=left.Lerp(At(k=>k.Off)*new V(wide,1,1),actWeight*free);
                if(kind==4){ second=second.Normalized().Lerp(At(k=>k.OffAxis).Normalized(),actWeight); edge2=edge2.Lerp(At(k=>k.Edge)*new V(-1,1,1),actWeight); }
            }
        }
        right+=flinch*new V(-.19f,-.023f,-.31f);
        left+=flinch*new V(.12f,.112f,-.29f);
        // Hands trail the body they hang from; the weapon drags behind them.
        if(actWeight<1){ float loose=(1-actWeight)*(1-attack); blade=blade.Normalized()+new V(.10f*walk.Arms*sway,.10f*walk.Bounce*dip,0)*loose; second=second.Normalized()+new V(.10f*walk.Arms*sway,.10f*walk.Bounce*dip,0)*loose; }
        right+=(new V(-.12f,.10f,-.16f)*Max(0,whip.X)+new V(.10f*whip.Z,-.06f*Max(0,whip.Y),.05f*whip.Y))*give; left+=(new V(.14f,.16f,-.12f)*Max(0,whip.X)+new V(.10f*whip.Z,-.06f*Max(0,whip.Y),.05f*whip.Y))*give;
        blade+=new V(.30f*whip.Z,.45f*whip.X,-.10f*Abs(whip.X))*give; second+=new V(.30f*whip.Z,.45f*whip.X,-.10f*Abs(whip.X))*give;
        right=right.Lerp(new(-.34f,-.20f,.36f),curl);
        left=left.Lerp(new(.34f,-.20f,.36f),curl);
        blade=blade.Lerp(new V(-.55f,.35f,.75f),curl);
        second=second.Lerp(new V(.55f,.35f,.75f),curl);
        right=right.Lerp(new(-.655f,.021f,-.089f),fall);
        left=left.Lerp(new(.628f,.072f,.119f),fall);
        blade=blade.Lerp(V.Left,fall);
        second=second.Lerp(V.Right,fall);
        Basis main=Grip(blade,edge.LengthSquared()<.01f?V.Back:edge.Normalized());
        Basis off=kind==5?Roll(curl*1.49f)*Yaw(.284f-.79f*sign*parry)*Pitch(-.144f):Grip(second,edge2.LengthSquared()<.01f?V.Back:edge2.Normalized());
        if(TwoHands)
        {
            left=right-main.Y*(kind==2?.41f:.32f);
            off=main;
        }
        for(int side=-1;side<=1;side+=2)
        {
            V wrist=pelvis+(side<0?right:left);
            // Shoulders ride up with raised arms.
            float reach=Math.Clamp((side<0?right:left).Y-.45f,0,.5f)*(1-curl)*(1-fall);
            V shoulder=pelvis+core*new V(side*(.296f-.05f*reach)*bulk*Broad,.477f+.12f*reach,.012f);
            if(side<0) main=Grasp(side,wrist,main,shoulder,new V(side*.53f,-.74f,-.53f),core);
            else
            {
                if(TwoHands){ wrist=pelvis+right-main.Y*(kind==2?.41f:.32f); off=main; }
                Grasp(side,wrist,off,shoulder,new V(side*.53f,-.74f,-.53f),core,TwoHands || kind==5);
            }
        }

        // Whole-body movement about the tucked centre of mass. The clip does
        // not apply horizontal travel: the simulation owns the ground position.
        Basis rot=Yaw(spinAngle)*Pitch(Tau*somersault-1.52f*fall)*Roll(.26f*fall);
        if(vanish>0) rot=rot.Scaled(V.One*Max(.03f,1-vanish));
        V pivot=pelvis+new V(0,.123f,.267f)*curl;
        V centre=pivot;
        centre.Y=Mathf.Lerp(centre.Y,.608f,curl)+leap;
        centre.Y=Mathf.Lerp(centre.Y,.242f,fall);
        V shift=centre-rot*pivot;
        if(curl>0 || fall>0)
        {
            float headFloor=(rot*crown+shift).Y;
            shift.Y+=Max(0,.31f-headFloor);
            if(curl>0)
            {
                float floor=0;
                for(int i=0;i<Count;i++)
                {
                    if(envelope[i]==null) continue;
                    var pose=painted==null?bones[i].Transform:bones[i].Transform.Orthonormalized();
                    float margin=i==Head?.031f:0;
                    foreach(V vertex in envelope[i])
                        floor=Min(floor,(rot*(pose*vertex)+shift).Y-margin);
                }
                shift.Y-=floor;
            }
        }
        rig.Transform=new Transform3D(rot,shift);
        Rotation=new V(0,heading,0);
        (painted ?? finish).SetShaderParameter("reaction",new V(Math.Clamp(hit,0,1),hover?1:0,ultimate?1:0));
    }
}

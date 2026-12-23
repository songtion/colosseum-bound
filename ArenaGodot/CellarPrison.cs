using Godot;
using static System.MathF;
using V=Godot.Vector3;

// A continuous, walkable east wing. Keep its mesh out of the exit shader,
// which floods all geometry beyond the old portcullis with orange light.
public partial class Cellar
{
    const float JailAxis=3.25f,ArchHalf=1.15f;
    const uint Slate=0x625e60, Soot=0x332e30, Gilt=0xdbab61;
    const int Moon=9;
    ShaderMaterial prisonStone;
    MeshInstance3D prisonInterior,prisonGlow;
    Label3D prisonSign,returnSign;

    // A separate cut at the door keeps the unlit arch in the hall. Neither
    // the far room nor the arrows, flames or light sprites draw through a lock.
    internal void SetPrisonOpen(bool open)
    {
        prisonInterior.Visible=prisonGlow.Visible=returnSign.Visible=open;
        prisonSign.Modulate=new Color(open?"ffe3af":"af9679");
        prisonStone.SetShaderParameter("admitted",open);
    }
    void PrisonWing(Texture2D grain)
    {
        prisonStone=new ShaderMaterial {Shader=new Shader{Code=PrisonShader}};
        prisonStone.SetShaderParameter("grain",grain);
        Frame(6,JailAxis,-PI/2);
        prisonSign=JailArch("검투사 감옥",false);
        var arch=Commit("Prison arch",prisonStone); if(fires.Count>0){ arch.AddChild(HeroFlames.Make(fires)); fires.Clear(); }
        for(int s=-1;s<=1;s+=2)JailFlame(s*1.434f);
        Frame();
        // Passage and tiled floor share the old hall's walking height.
        Box(7.05f,-.078f,JailAxis,2.17f,.119f,2.48f,Black);
        for(int i=0;i<4;i++)for(int j=-1;j<=1;j++)
            Box(6.265f+i*.5f,-.035f,JailAxis+j*.768f,.489f,.07f,.754f,Slate,Paving,R(.85f,1.15f));
        Box(12,-.075f,JailAxis,8.35f,.12f,8.78f,Black);
        for(int i=0;i<10;i++)for(int j=0;j<10;j++)
            Box(8.4f+i*.8f,-.035f,-.575f+j*.85f,.787f,.071f,.836f,Slate,Paving,R(.79f,1.17f));
        Box(12,4.96f,JailAxis,8.41f,.245f,8.89f,Soot,Stone);
        Box(7.01f,3.213f,JailAxis,2.19f,.407f,2.45f,Slate,Stone);
        for(int s=-1;s<=1;s+=2)
        {
            Box(7,1.552f,JailAxis+s*1.243f,2.04f,3.104f,.184f,Black);
            for(int row=0;row<10;row++)
            for(int j=0;j<4;j++)
                Box(6.25f+j*.50f,.161f+row*.315f,JailAxis+s*1.226f,.486f,.302f,.164f,Brick,Stone,R(.6f,.94f));
        }
        Frame(8,JailAxis,PI/2);
        PrisonStones(-4.25f,-ArchHalf);
        PrisonStones(ArchHalf,4.25f);
        Box(0,3.958f,-.109f,2.3f,1.94f,.23f,Slate,Stone);
        returnSign=JailArch("지하실",true);

        Frame(16,JailAxis,-PI/2);
        PrisonStones(-4.25f,4.25f);
        PrisonWindow(0,3.632f,1.57f);
        for(int s=-1;s<=1;s+=2)
        {
            JailTorch(s*1.647f);
            PrisonWindow(2.967f*s,3.473f,1.12f);
            Chain(P(s*1.71f,4.43f,.31f),P(s*3.79f,3.25f,.272f),1.232f);
            for(int k=0;k<3;k++)
            {
                var p=P(s*(2.39f+k*.58f),2.43f-k*.36f,.213f);
                Rod(p-Z*.16f,p,.072f,Rust);
                Chain(p,p-Y*.858f,.025f);
                Link(p-Y*.964f,.12f,.157f,.27f);
            }
        }
        for(int s=-1;s<=1;s+=2)
        {
            Frame(12,JailAxis+s*4.25f,s<0?0:PI);
            PrisonStones(-4,4);
            for(int k=-1;k<=1;k++)PrisonWindow(k*2.667f,3.466f,1.155f);
            Chain(P(-3.79f,4.17f,.42f),P(-1.31f,4.55f,.41f),.785f);
            Chain(P(1.2f,4.29f,.43f),P(3.72f,4.3f,.43f),.791f);
        }
        Frame();
        PrisonRoof();
        PrisonFloor();
        prisonInterior=Commit("Prison gallery",prisonStone);
        if(fires.Count>0){ prisonInterior.AddChild(HeroFlames.Make(fires)); fires.Clear(); }
        // The light sprites in the hall face +Z. These sconces face the
        // east-west aisle, so they have a separate vertical plane.
        foreach(float px in new[]{5.483f,8.517f,15.483f})
        foreach(int side in new[]{-1,1})
        {
            V centre=P(px,1.934f,JailAxis+side*(px>12?1.647f:1.434f));
            int a=pts.Count;
            V d=Z*.635f,h=Y*.817f;
            Face(centre-d-h,centre+d-h,centre+d+h,centre-d+h,0xff7f2e);
            for(int j=0;j<4;j++)uv[a+j]=new(j==0||j==3?-1:1,j<2?-1:1);
        }
        prisonGlow=Commit("Prison sconces",new ShaderMaterial{Shader=GD.Load<Shader>("res://CellarArt/Heat.gdshader")});
        SetPrisonOpen(false);
    }

    void PrisonStones(float left,float right)
    {
        var centre=(left+right)*.5f;
        Box(centre,2.417f,-.142f,right-left,4.86f,.116f,Black);
        for(int j=0;j<14;j++)
        {
            float x=left;
            while(x<right-.001f)
            {
                float dx=R(.544f,1.131f);
                if(x+dx+.31f>right)dx=right-x;
                Box(x+dx*.5f,.174f+j*.346f,-.074f,dx-.015f,.334f,R(.18f,.23f),Brick,Stone,R(.52f,.91f));
                x+=dx;
            }
        }
        Box(centre,.134f,.042f,right-left,.268f,.171f,Slate,Stone);
        Box(centre,2.719f,.05f,right-left,.147f,.194f,Soot,Stone);
        Box(centre,2.838f,.05f,right-left,.088f,.209f,Slate,Stone);
        Box(centre,4.302f,.05f,right-left,.226f,.211f,Soot,Stone);
    }
    Label3D JailArch(string title,bool lit)
    {
        const float crown=2.185f;
        // The clear bore is 2.30 m across. Only the teeth of a retracted
        // gate hang below the soffit, safely above eye level.
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*(ArchHalf+.218f);
            for(int j=0;j<7;j++)Box(x,.153f+j*.311f,.117f,.427f,.302f,.417f,Brick,Stone,R(.62f,.94f));
            Box(x,.214f,.143f,.431f,.39f,.471f,Slate,Stone);
            Box(x,2.173f,.159f,.482f,.152f,.53f,Slate,Stone);
            Box(s*1.183f,1.129f,.336f,.058f,2.24f,.045f,Steel);
            for(int j=0;j<5;j++)
                Rod(P(s*1.183f,.182f+j*.445f,.354f),P(s*1.183f,.182f+j*.445f,.387f),.04f,Rust);
            JailTorch(s*1.434f,lit);
            Chain(P(s*.929f,4.765f,.333f),P(s*.929f,3.584f,.333f));
            Chain(P(s*1.756f,4.233f,.194f),P(s*1.636f,2.369f,.226f),.136f);
        }
        V Arc(float angle,float radius,float z)
            =>P((ArchHalf+radius)*Cos(angle),crown+(.80f+radius)*Sin(angle),z);
        for(int k=0;k<19;k++)
        {
            float a=PI*k/19,b=PI*(k+1)/19;
            float front=k==9?.399f:.321f;
            float height=k==9?.447f:.344f;
            V p=Arc(a,0,front),q=Arc(b,0,front);
            if(HeroModels.Enabled)Wedge(p+(q-p)*.012f,q-(q-p)*.012f,Arc(b,height,front),Arc(a,height,front),front-.056f,k==9?Gilt:Brick,R(.7f,1.02f));
            else Face(p,q,Arc(b,height,front),Arc(a,height,front),k==9?Gilt:Brick,Stone,R(.7f,1.02f));
            Face(p,q,Arc(b,0,-1),Arc(a,0,-1),Slate,Stone,R(.57f,.83f));
            Face(p,Arc(a,height,front),Arc(a,height,.054f),Arc(a,0,.054f),Soot);
            Face(Arc(a,0,.056f),Arc(b,0,.056f),P(q.X,3.51f,.056f),P(p.X,3.51f,.056f),Soot);
            if(!HeroModels.Enabled)Rod(p,Arc(a,height,front),.008f,Black);
        }
        for(int i=-5;i<=5;i++)
        {
            float x=i*.202f, top=crown+.8f*Sqrt(1-x*x/(ArchHalf*ArchHalf));
            Rod(P(x,top-.151f,.01f),P(x,top+.042f,.01f),.032f,Steel);
            Rod(P(x,top-.151f,.01f),P(x,top-.282f,.01f),.058f,Brass,Iron,5,0);
        }
        // The sign faces the approaching player on both sides of the arch.
        Box(0,3.434f,.301f,2.585f,.55f,.105f,Black);
        for(int j=-1;j<=1;j++)Box(0,3.434f+j*.156f,.372f,2.44f,.15f,.068f,0x693223,Wood);
        for(int s=-1;s<=1;s+=2)
        {
            Box(0,3.434f+s*.245f,.402f,2.582f,.043f,.095f,Brass);
            Box(s*1.169f,3.434f,.423f,.066f,.559f,.065f,Steel);
            foreach(int j in new[]{-1,1})Rod(P(s*1.169f,3.434f+j*.182f,.427f),P(s*1.169f,3.434f+j*.182f,.481f),.029f,Gilt);
            Ring(P(s*.928f,3.434f,.421f),.112f,.023f,Brass,Iron,12);
            for(int j=-1;j<=1;j++)Box(s*.928f+j*.046f,3.435f,.424f,.012f,.144f,.016f,Gilt);
        }
        var sign=RoyalCraft.Inscription(this,UiForge.Letters(),title,World(P(0,3.434f,.437f)),.249f);
        sign.Basis=basis;
        return sign;
    }
    void JailTorch(float x,bool lit=true)
    {
        Box(x,1.411f,.326f,.168f,.541f,.124f,Soot);
        Rod(P(x,1.237f,.313f),P(x,1.555f,.512f),.042f,Steel);
        Rod(P(x,1.337f,.405f),P(x,1.745f,.517f),.041f,0x845330,Wood,8,.064f);
        Rod(P(x,1.527f,.517f),P(x,1.776f,.517f),.051f,Steel,Iron,8,.149f);
        Rod(P(x,1.715f,.517f),P(x,1.762f,.517f),.161f,Brass);
        if(lit)JailFlame(x);
    }
    void JailFlame(float x)
    {
        if(HeroModels.Enabled){ fires.Add((World(P(x,1.75f,.517f)),.62f)); return; }
        for(int i=-2;i<=2;i++)
        {
            V b=P(x+i*.041f,1.763f,.517f);
            Rod(b,b+P(.048f,.439f-.089f*Abs(i),.012f),.049f,0xff6119,Flame,6,0);
            Rod(b+Z*.036f,b+P(-.019f,.306f-.059f*Abs(i),.067f),.034f,0xffdc77,Flame,6,0);
        }
    }
    void PrisonWindow(float x,float y,float width)
    {
        Box(x,y,.069f,width+.205f,1.182f,.107f,Soot,Stone);
        Box(x,y,.131f,width,.991f,.033f,0x78939d,Moon);
        for(int i=-3;i<=3;i++)
        {
            var bar=P(x+i*width*.139f,y,.178f);
            Rod(bar-Y*.541f,bar+Y*.541f,.033f,Steel);
        }
        foreach(int s in new[]{-1,1})
        {
            Box(x,y+s*.538f,.163f,width+.265f,.134f,.256f,Slate,Stone);
            Box(x+s*width*.502f,y,.146f,.132f,1.083f,.189f,Slate,Stone);
            Box(x,y+s*.265f,.177f,width,.051f,.067f,Steel);
        }
    }

    void PrisonRoof()
    {
        // A shallow barrel vault broken by iron ribs and two hanging chains.
        for(int k=0;k<4;k++)
        {
            Frame(8.198f+k*2.518f,JailAxis,-PI/2);
            V Arch(float a,float deep)=>P(4.163f*Cos(a),3.01f+1.704f*Sin(a),deep);
            for(int j=0;j<22;j++)
            {
                float a=PI*j/22,b=PI*(j+1)/22;
                V p=Arch(a,0),q=Arch(b,0);
                if(k<3)Face(p,q,Arch(b,-2.524f),Arch(a,-2.524f),Slate,Stone,R(.49f,.71f));
                if(HeroModels.Enabled)continue;
                Rod(p,q,.119f,Steel);
                Rod(p-Y*.078f,q-Y*.078f,.036f,Rust);
            }
            if(HeroModels.Enabled)
            {
                var rib=new V[61]; for(int j=0;j<61;j++)rib[j]=Arch(PI*j/60,0);
                Tube(rib,_=>.119f,Steel,Iron,18); for(int j=0;j<61;j++)rib[j]-=Y*.078f; Tube(rib,_=>.052f,Rust,Iron,10);
            }
            foreach(int s in new[]{-1,1})
            {
                Box(s*4.139f,1.548f,0,.188f,3.111f,.212f,Slate,Stone);
                Box(s*4.139f,3.012f,0,.318f,.308f,.361f,Soot,Stone);
            }
        }
        Frame();
        foreach(int s in new[]{-1,1})
        {
            float z=JailAxis+1.616f*s;
            Rod(P(8,4.379f,z),P(16,4.379f,z),.094f,Rust);
            for(int k=0;k<3;k++)
            {
                float x=8.214f+2.51f*k;
                Chain(P(x,4.245f,z),P(x+2.51f,4.245f,z),.733f);
                if(k==1)
                {
                    Chain(P(x+1.22f,3.54f,z),P(x+1.22f,2.9f,z));
                    Link(P(x+1.22f,2.814f,z),.089f,.129f,.64f);
                }
            }
        }
    }
    void PrisonFloor()
    {
        // Drainage channels along the sides leave the door to the cells clear.
        for(int s=-1;s<=1;s+=2)
        {
            var z=JailAxis+1.638f*s;
            Box(11.868f,.002f,z,7.43f,.012f,.257f,Black,Ink);
            for(int i=0;i<55;i++)Box(8.231f+i*.133f,.019f,z,.051f,.027f,.25f,Steel);
            for(int i=0;i<10;i++)
            {
                float x=5.423f+i*.814f;
                Box(x,.009f,JailAxis+.793f*s,.751f,.015f,.037f,Rust);
                Rod(P(x,.003f,JailAxis+.793f*s),P(x,.026f,JailAxis+.793f*s),.048f,Brass);
            }
        }
        // Painted route from the old floor into the passage.
        for(int k=0;k<3;k++)
        for(int j=0;j<2;j++)
        {
            var a=P(4.28f+k*2.224f+j*.217f,.021f,JailAxis);
            foreach(int s in new[]{-1,1})
            {
                var b=a-X*.196f+Z*(s*.228f);
                Face(a,b,b+X*.074f,a+X*.074f,j==0?0xb37334u:0xf0b24eu,Shine);
            }
        }
        // An inlaid eye repeats the mark on the arena floor.
        var c=P(11.266f,.009f,JailAxis);
        V Oval(float a)=>Z*Cos(a)+X*Sin(a);
        for(int j=0;j<32;j++)
        {
            float a=j*Tau/32,b=a+Tau/32;
            V p=Oval(a),q=Oval(b);
            Face(c+p*.937f,c+q*.937f,c+q*.887f,c+p*.887f,0x823931,Wood);
            Face(c+p*.227f,c+q*.227f,c+q*.143f,c+p*.143f,Gilt);
            if(j%2==0)Rod(c+p*.706f,c+p*.831f,.011f,Brass);
        }
        for(int side=-1;side<=1;side+=2)
        {
            V Arc(float t)=>c+Z*t*.734f+X*(side*(1-t*t)*.32f);
            if(HeroModels.Enabled){ var lid=new V[33]; for(int j=0;j<33;j++)lid[j]=Arc(j/16f-1); Tube(lid,_=>.022f,Rust,Iron,8); }
            else for(int j=-8;j<8;j++)Rod(Arc(j*.125f),Arc((j+1)*.125f),.022f,Rust);
        }
        for(int j=0;j<82;j++)
        {
            float x=R(8.26f,15.78f),z=JailAxis+(j%2==0?1:-1)*R(1.786f,4.064f);
            float d=R(.016f,.09f);
            var v=P(x,.006f,z);
            if(j%3==0)Box(x,d*.25f,z,d,d*.55f,d*1.27f,Slate,Stone);
            else Rod(v,v+P(d*2.87f,.006f,R(-.08f,.17f)),.009f,0xc49a5d,Wood,4,.002f);
        }
    }
    // World-space torchlight, wet stone and cool strips of light filtered by
    // the high bars. Only the entrance arch is visible before the first renewal.
    const string PrisonShader="""
        shader_type spatial;
        render_mode unshaded, cull_disabled, fog_disabled;
        #include "res://CellarArt/Surface.gdshaderinc"
        uniform sampler2D grain:repeat_enable,filter_linear;
        uniform bool admitted=false;
        varying vec3 place;
        varying vec3 normal;
        void vertex(){
            if(UV.x==5.){
                VERTEX.z+=.021*sin(TIME*14. + VERTEX.y*20. + VERTEX.x);
                VERTEX.y+=.025*sin(TIME*19. + VERTEX.z*17.);
            }
            place=VERTEX;
            normal=NORMAL;
        }
        vec3 wick(vec3 d,vec3 n,vec3 eye,vec3 ink,float gloss){
            float d2=max(dot(d,d),.002);
            vec3 ray=d*inversesqrt(d2);
            float spec=pow(max(dot(n,normalize(eye+ray)),0.),35.);
            float amount=.14+.91*max(0.,dot(n,ray));
            return (ink*amount+gloss*spec*.22)/(1.+1.07*d2);
        }
        void fragment(){
            vec3 eye=normalize(CAMERA_POSITION_WORLD-place);
            vec3 n=dot(normal,eye)<0.?-normal:normal;
            vec3 a=abs(n);
            vec2 surface=a.y>max(a.x,a.z)?place.xz:(a.x>a.z?place.zy:place.xy);
            vec3 ink=COLOR.rgb;
            float type=round(UV.x);
            float gloss=.042;
            float z=place.z-3.25;
            float f=.99+.08*sin(TIME*11.6+place.z)+.045*cos(TIME*7.7+place.x);
            vec3 fine,rock; float h;
            cellar_paint(type,surface,place,a.x>a.z?7.:0.,false,ink,gloss,h,fine,rock);
            if(a.y<.67)cellar_streaks(type,surface,ink);
            if(type<4. || type==7.)n=prelief(n,dFdx(place),dFdy(place),h,1.);
            vec3 halfp=vec3(place.xy,abs(z));
            vec3 halfn=vec3(n.xy,n.z*sign(z));
            vec3 halfeye=vec3(eye.xy,eye.z*sign(z));
            vec3 light=ink*mix(vec3(.15,.14,.20),vec3(.19,.24,.33),n.y*.5+.5)*1.12;
            vec3 fire=vec3(1.,.445,.175)*3.71*f;
            light+=fire*wick(vec3(5.467,1.954,1.434)-halfp,halfn,halfeye,ink,gloss);
            light+=fire*wick(vec3(8.533,1.954,1.434)-halfp,halfn,halfeye,ink,gloss);
            light+=fire*wick(vec3(15.453,1.954,1.647)-halfp,halfn,halfeye,ink,gloss);
            light+=wick(vec3(11.4,3.963,3.954)-halfp,halfn,halfeye,ink,gloss)*vec3(.28,.54,.77)*2.73;
            light+=wick(vec3(10.87,3.698,3.25)-place,n,eye,ink,gloss)*vec3(.422,.594,.818)*1.67;
            if(type==7.){
                float bars=smoothstep(.21,.32,abs(fract((place.x+z*.55)*2.87)-.5));
                float sky=bars*exp(-abs(place.x-11.3+z*.55)*.966);
                float pools=exp(-abs(abs(z)-1.4)*2.)*(exp(-abs(place.x-7.1)*.45)+exp(-abs(place.x-15.12)*1.5));
                light+=(vec3(.153,.242,.319)*sky+vec3(.477,.102,.017)*pools*f)*gloss;
                light*=.48+.52*smoothstep(0.,.566,min(4.247-abs(z),15.97-place.x));
            }
            if(type==4.)light=ink;
            if(type==5.)light=ink*f;
            if(type==6.)light=ink*(.75+.06*fine.y);
            if(type==9.)light=ink*(.42+.43*smoothstep(2.94,3.96,place.y)+.13*rock.x);
            if(type<4. || type==7.){
                float edge=pow(1.-max(dot(n,eye),0.),3.);
                light=pshoulder((light+edge*ink*vec3(.42,.36,.34)*(.25+gloss))*1.1);
            }
            if(!admitted){
                float sky=.33+.19*max(n.y,0.)+.11*max(0.,-n.x);
                light=ink*vec3(.91,.93,1.)*sky;
            }
            light+=vec3(.011,.009,.017);
            if(!OUTPUT_IS_SRGB)light=pow(max(light,vec3(0.)),vec3(2.2));
            ALBEDO=light;
        }
        """;
}

using Godot;
using static System.MathF;
using V = Godot.Vector3;
using Part = Gladiator.MeshPart;

/// <summary>Weapon coordinates are relative to the fist. +Y follows the shaft, +Z is the cutting edge.</summary>
public static class GladiatorGear
{
    const uint Steel=0x029f9a91, Spine=0x024b4544, Edge=0x02e6d8bd, Iron=0x02352a29, Blood=0x722819,
        Brass=0x02be874a, Gold=0x02e3af63, Rust=0x84492e, Haft=0x583323, Wrap=0x2d1c1a, Bone=0xc3a080;
    static readonly V X=V.Right,Y=V.Up,Z=V.Back;
    static readonly uint[] Cloth={0x77385c,0xb59060,0x377e7d,0x656b2d,0xb03524,0x344f7a,0x80251b,0x603049};
    static V P(float x,float y,float z)=>new(x,y,z);
    static uint Tint(uint c,float k)
    {
        uint Band(int shift)=>(uint)Min(255,(c>>shift&255)*k);
        return (Band(16)<<16)|(Band(8)<<8)|Band(0);
    }

    public static void Build(Part right,Part left,Part cape,Fighter f)
    {
        var look=f.Look>=0?FighterLooks.All[f.Look]:null;
        if(look==null || look.Cape) Cloak(cape,f);
        if(look!=null) LookArt.Back(cape,look);
        switch (f.Kind)
        {
            case 0: Knife(right,false);break;
            case 1: Maul(right);break;
            case 2: Lance(right);break;
            case 3: Knife(right,true);break;
            case 4: Sword(right,false);Sword(left,false);break;
            case 5: Sword(right,true);Kite(left);break;
            case 6: Axe(right);break;
            case 7: Sceptre(right);break;
        }
    }

    static void Shaft(Part m,float bottom,float top,float radius,float second=0)
    {
        m.Tube(Y*bottom,Y*top,radius,radius,Haft,7);
        // Leather around either grip. The forward hand defines the coordinate origin.
        void Leather(float grip)
        {
            m.Tube(Y*(grip-.108f),Y*(grip+.108f),radius*1.23f,radius*1.19f,Wrap,7);
            for(int i=-1;i<=1;i+=2)
            {
                V p=Y*(grip+i*.108f);
                m.Tube(p-.015f*Y,p+.015f*Y,radius*1.42f,radius*1.42f,i==1?Rust:Brass,7);
            }
        }
        Leather(0);
        if(second!=0)Leather(second);
        m.Tube(Y*(bottom-.06f),Y*(bottom+.015f),radius*1.69f,radius*1.48f,Brass,7);
        m.Tube(Y*(bottom-.093f),Y*(bottom-.06f),radius*.42f,radius*1.58f,Spine,7);
    }
    static void Collar(Part m,float y,float radius,float height,uint c)=>
        m.Tube((y-height*.5f)*Y,(y+height*.5f)*Y,radius,radius*.96f,c,8);

    // Each blade row describes its height, forward shift and half width.
    // A dark spine, beveled flats and a chipped bright edge read at arena scale.
    static void Blade(Part m,float t,params (float y,float shift,float w)[] rows)
    {
        for(int face=-1;face<=1;face+=2)
        for(int side=-1;side<=1;side+=2)
        {
            V Section(int i,int band)
            {
                var r=rows[i];
                float thick=i==rows.Length-1?.001f:t;
                float x=band==0?thick:band==1?thick*.48f:0;
                float z=band==0?0:band==1?r.w*.68f:r.w;
                return P(x*face,r.y,r.shift+z*side);
            }
            for(int i=1;i<rows.Length;i++)
            {
                V a=Section(i-1,0),b=Section(i,0),c=Section(i,1),d=Section(i-1,1);
                uint flat=side*face>0?Steel:0x02736d68u;
                m.Quad(a,b,c,d,flat);
                uint edge=side>0 && i==2?0xbd8363u:Edge;
                m.Quad(d,c,Section(i,2),Section(i-1,2),edge);
                if(i==2 || i==3)
                {
                    V off=X*(face*.0015f);
                    m.Tri(a.Lerp(d,.18f)+off,b.Lerp(c,.16f)+off,d.Lerp(c,.67f)+off,
                        side<0?Spine:Blood);
                }
            }
        }
    }
    static void Guard(Part m,float halfWidth,float bend)
    {
        V center=Y*.148f;
        m.Box(center,P(.127f,.072f,.151f),Brass);
        foreach(int s in new[]{-1,1})
        {
            V a=center+s*Z*(halfWidth*.68f);
            V b=center+s*Z*halfWidth+Y*bend;
            m.Tube(center,a,.049f,.032f,Brass,5);
            m.Tube(a,b,.038f,.016f,Gold,5);
            m.Tube(center+s*X*.059f,center+s*X*.084f,.032f,.02f,Iron,6);
        }
    }
    static void Knife(Part m,bool hook)
    {
        Shaft(m,-.135f,.174f,.03f);
        Guard(m,.125f,.052f);
        if(hook)Blade(m,.035f,(.171f,0,.058f),(.37f,-.032f,.073f),(.57f,-.028f,.098f),(.71f,.045f,.05f),(.778f,.189f,.001f));
        else
        {
            Blade(m,.036f,(.171f,0,.061f),(.319f,-.011f,.085f),(.546f,.033f,.055f),(.77f,.149f,.001f));
            m.Tube(P(0,.23f,-.044f),P(0,.447f,-.179f),.043f,.001f,Steel,5);
            m.Tube(P(0,.415f,-.041f),P(0,.587f,-.103f),.036f,.001f,Edge,5);
        }
    }
    static void Sword(Part m,bool knight)
    {
        Shaft(m,-.169f,.166f,.034f);
        Guard(m,knight?.256f:.187f,knight?-.057f:.037f);
        if(knight)Blade(m,.045f,(.179f,0,.093f),(.333f,0,.109f),(.43f,0,.082f), (1.064f,0,.065f),(1.303f,0,.001f));
        else Blade(m,.037f,(.178f,0,.061f),(.337f,-.016f,.071f),(.732f,-.016f,.083f),(.86f,.001f,.069f),(1.015f,.096f,.001f));
    }
    static void Maul(Part m)
    {
        Shaft(m,-.55f,.66f,.038f,-.32f);
        Collar(m,.29f,.074f,.11f,Brass);
        V head=Y*.559f;
        m.Box(head,P(.377f,.411f,.633f),0x765039);
        foreach(int side in new[]{-1,1})
        {
            V z=side*Z;
            m.Box(head+z*.242f,P(.459f,.489f,.114f),Brass);
            m.Box(head+z*.305f,P(.436f,.475f,.029f),Gold);
            m.Box(head+z*.337f,P(.403f,.424f,.061f),Spine);
            for(int j=-1;j<=1;j++)
            for(int k=-1;k<=1;k++)
            {
                V p=head+z*.365f+X*j*.117f+Y*k*.121f;
                m.Tube(p,p+.051f*z,.068f,.025f,Steel,4);
            }
            V x=side*X;
            m.Tube(head+x*.169f,head+x*.218f,.143f,.119f,Iron,8);
            m.Tube(head+x*.216f,head+x*.225f,.097f,.083f,Gold,8);
            m.Box(head+x*.228f,P(.027f,.133f,.038f),Blood);
            m.Box(head+x*.227f,P(.024f,.035f,.097f),Blood);
            for(int i=-1;i<=1;i+=2)
            {
                V p=head+z*.245f+Y*i*.166f;
                m.Tube(p+.22f*x,p+.25f*x,.044f,.013f,Spine,5);
            }
        }
        m.Tube(Y*.76f,Y*.926f,.09f,.004f,Gold,5);
    }
    static void Lance(Part m)
    {
        Shaft(m,-.816f,.846f,.035f,-.41f);
        Collar(m,.156f,.063f,.052f,Brass);
        Collar(m,.751f,.07f,.193f,Spine);
        Collar(m,.674f,.079f,.038f,Gold);
        Collar(m,.841f,.076f,.031f,Brass);
        Blade(m,.046f,(.84f,0,.057f),(.938f,0,.136f),(1.027f,0,.112f),(1.478f,0,.001f));
        for(int s=-1;s<=1;s+=2)
        {
            V a=P(0,.938f,.103f*s),b=P(0,.813f,.204f*s);
            m.Tube(a,b,.04f,.001f,Steel,5);
            // Ragged pennant under the point.
            V root=P(s*.041f,.662f,0),mid=P(s*.096f,.472f,-.129f),tip=P(s*.138f,.304f,-.212f);
            m.Quad(root,root-Y*.071f,mid-Y*.104f,mid,Cloth[2]);
            m.Tri(mid,mid-Y*.104f,tip,0x244c4a);
        }
    }
    static void Kite(Part m)
    {
        V[] rim={P(0,.426f,.186f),P(.31f,.351f,.089f),P(.256f,-.116f,.114f),P(.133f,-.362f,.15f),
            P(0,-.533f,.174f),P(-.133f,-.362f,.15f),P(-.256f,-.116f,.114f),P(-.31f,.351f,.089f)};
        V heart=P(0,.037f,.256f);
        for(int j=0;j<rim.Length;j++)
        {
            V a=rim[j],b=rim[(j+1)%rim.Length],c=b.Lerp(heart,.129f),d=a.Lerp(heart,.129f);
            m.Tri(heart,d,c,j%2==0?0x293447u:0x41577au);
            m.Quad(a,b,c,d,j%2==0?Steel:Bone);
            m.Quad(a,b,b-Z*.042f,a-Z*.042f,Iron);
            m.Tri(a-Z*.042f,b-Z*.042f,heart-Z*.065f,Haft);
            V stud=a.Lerp(heart,.065f);
            m.Tube(stud,stud+.037f*Z,.022f,.01f,Brass,5);
        }
        m.Tube(heart-Y*.02f,rim[4]+Z*.025f,.044f,.021f,Brass,5);
        m.Tube(heart,rim[0]+Z*.021f,.038f,.033f,Brass,5);
        for(int side=-1;side<=1;side+=2)
            m.Tube(heart,P(side*.278f,.097f,.129f),.041f,.023f,Brass,5);
        m.Tube(heart-Z*.022f,heart+Z*.024f,.132f,.107f,Iron);
        m.Tube(heart+Z*.024f,heart+Z*.073f,.086f,.043f,Steel);
    }

    static void Axe(Part m)
    {
        Shaft(m,-.488f,.711f,.041f,-.32f);
        Collar(m,.313f,.073f,.144f,Spine);
        Collar(m,.276f,.09f,.038f,Brass);
        Collar(m,.543f,.117f,.277f,Iron);
        Collar(m,.69f,.11f,.08f,Brass);
        m.Tube(.716f*Y,.883f*Y,.078f,.003f,Steel,6);
        V hub=Y*.545f;
        for(int side=-1;side<=1;side+=2)
        {
            V end=hub+X*side*.118f;
            m.Tube(hub,end,.12f,.105f,Brass);
            m.Tube(end,end+X*.065f*side,.081f,.022f,Spine,6);
            // Crescent head. Width is measured at the concave beard and outer cutting edge.
            (float y,float root,float edge)[] cuts={
                (-.39f,.235f,.238f),(-.33f,.267f,.347f),(-.20f,.262f,.438f),(-.134f,.156f,.448f),
                (-.104f,.016f,.482f),(.098f,.016f,.505f),(.173f,.194f,.486f),
                (.239f,.275f,.457f),(.311f,.277f,.402f),(.395f,.207f,.209f)};
            V Pt(int i,int band,int face)
            {
                var(y,a,b)=cuts[i];
                float x=band==0?.044f:band==1?.034f:.004f;
                float z=band==0?a:band==1?.31f*a+.69f*b:b;
                return hub+P(face*x,y,side*z);
            }
            for(int i=1;i<cuts.Length;i++)
            {
                for(int f=-1;f<=1;f+=2)
                {
                    V a=Pt(i-1,0,f),b=Pt(i,0,f),c=Pt(i,1,f),d=Pt(i-1,1,f);
                    m.Quad(a,b,c,d,i%3==0?0x7d6553u:0x68584bu);
                    m.Quad(d,c,Pt(i,2,f),Pt(i-1,2,f),i==3||i==6?0xc9997du:Edge);
                    if(i==5||i==8)
                        m.Tri(a+X*f*.002f,c+X*f*.003f,d.Lerp(c,.71f)+X*f*.003f,Blood);
                    if(i==5)
                    {
                        V pin=(a+b+c+d)*.25f;
                        m.Tube(pin,pin+.031f*f*X,.032f,.023f,Brass,6);
                    }
                }
                m.Quad(Pt(i-1,0,1),Pt(i,0,1),Pt(i,0,-1),Pt(i-1,0,-1),Spine);
                m.Quad(Pt(i-1,2,1),Pt(i,2,1),Pt(i,2,-1),Pt(i-1,2,-1),Steel);
            }
        }
    }
    static void Sceptre(Part m)
    {
        Shaft(m,-.785f,.589f,.041f);
        Collar(m,.511f,.073f,.158f,Rust);
        Collar(m,.456f,.08f,.052f,Brass);
        m.Tube(Y*.53f,Y*.656f,.041f,.141f,Iron);
        for(int i=0;i<6;i++)
        {
            float angle=i*Tau/6f;
            V dir=P(Cos(angle),0,Sin(angle)),side=dir.Cross(Y);
            V a=.608f*Y+.078f*dir,b=.772f*Y+.219f*dir,c=.987f*Y+.188f*dir+side*.057f;
            m.Tube(a,b,.068f,.052f,Rust,5);
            m.Tube(b,c,.061f,.031f,Haft,5);
            m.Tube(c,c+Y*(i%2==0?.16f:.087f)-dir*.116f,.039f,.001f,Brass,5);
            m.Tube(b,b+.121f*(dir+Y),.054f,.002f,Bone,5);
            V r=.644f*Y+.064f*dir,t=.78f*Y+.134f*dir;
            m.Tube(r,t,.019f,.015f,0x01fa430c,4);
        }
        m.Tube(.642f*Y,.816f*Y,.021f,.139f,0x01fc3911,7);
        m.Tube(.814f*Y,.974f*Y,.137f,.011f,0x01ff9322,7);
        m.Orb(Y*.812f,P(.156f,.082f,.156f),0x01ffe690,7,4);
    }
    static void Cloak(Part m,Fighter f)
    {
        int k=f.Kind;
        float width=k switch{1=>.302f,3=>.327f,6=>.246f,7=>.493f,_=>.402f};
        float length=k switch{1=>.774f,2=>.937f,3=>.839f,6=>.721f,7=>1.404f,_=>1.136f};
        bool swift=k is 0 or 4 or 3;
        const int edges=19;
        var field=new V[edges+1,5];
        for(int i=0;i<=edges;i++)
        {
            float u=2f*i/edges-1f;
            float fold=Sin(2.47f*i+k)*.068f;
            float wave=Cos(48.62f*i+k);
            float fray=.77f+.145f*wave+(i%2==0?.095f:-.032f);
            for(int j=0;j<5;j++)
            {
                float t=j switch{0=>0,1=>.155f,2=>.349f,3=>.5f+.081f*wave,_=>fray};
                float spread=1+.19f*t+(.096f*wave*t);
                float z=-.052f-t*(swift?.786f:.41f)+.112f*u*u*(1-t)+fold*(.7f+t);
                float x=width*u*spread+.082f*Sin(t*3.5f)*t;
                field[i,j]=P(x,.037f-(1-.15f*u*u)*length*t-.142f*u*u,z);
            }
        }
        for(int i=0;i<edges;i++)
        {
            for(int j=0;j<4;j++)
            {
                var a=field[i,j];var b=field[i+1,j];var c=field[i+1,j+1];var d=field[i,j+1];
                uint color=Tint(Cloth[k],(.9f+.285f*Sin(i*2.73f+k))*(1-.067f*j));
                if(j==3 && i%4==0)
                    m.Tri(a,b,i%8==0?d:c,Tint(color,.86f));
                else
                {
                    m.Tri(a,b,c,color); m.Tri(c,d,a,Tint(color,.91f));
                    if(j==3)
                        m.Tri(c,d,d.Lerp(c,.66f)+P(.032f,i%3==1?-.17f:-.063f,-.052f),Tint(color,.83f));
                }
                if(j==2 && (i+k)%5==0)
                    m.Tri(a-Z*.002f,d-Z*.002f,b.Lerp(c,.61f)-Z*.002f,Tint(color,.59f));
                if((i==1 || i==edges-2) && j<3 && k is 1 or 2 or 5 or 7)
                    m.Quad(a-Z*.006f,d-Z*.006f,d.Lerp(c,.37f)-Z*.006f,a.Lerp(b,.37f)-Z*.006f,Brass);
            }
        }
        if(!f.Human && f.Look<0 && (k==0 || k==4))
        {
            bool fox=k==4;
            V[] path={P(0,-.6f,-.025f),P(.266f,-.676f,-.557f),P(.434f,-.726f,-.738f),
                      P(.597f,-.677f,-.866f),P(.682f,-.534f,-.981f),P(.677f,-.369f,-.946f),
                      P(.642f,-.269f,-.82f),P(.591f,-.302f,-.733f)};
            float[] radius=fox?new[]{.044f,.088f,.173f,.194f,.151f,.106f,.024f,.002f}
                            :new[]{.052f,.054f,.052f,.051f,.048f,.044f,.04f,.019f};
            for(int i=1;i<path.Length;i++)
            {
                uint color=fox?(i>=5?0xdec9a8u:0x963b19u):0x2f2638u;
                m.Tube(path[i-1],path[i],radius[i-1],radius[i],color,6);
            }
        }
    }
}

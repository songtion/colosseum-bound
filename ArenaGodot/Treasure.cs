using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using V2=Godot.Vector2;
using Part=Gladiator.MeshPart;

public partial class Gladiator
{
    public sealed partial class MeshPart
    {
        /// <summary>A turned body of revolution: bottles, bells, knobs.</summary>
        public void Turn(V foot,(float y,float r)[] rows,uint color,int sides=22)
        {
            Shape(s=>s.Lathe(Rounded(rows),Paint(color),Math.Max(28,sides),foot,null,44));
            for(int i=1;i<rows.Length;i++)
                Sweep(foot+V.Up*rows[i-1].y,foot+V.Up*rows[i].y,V.Right*rows[i-1].r,V.Back*rows[i-1].r,V.Right*rows[i].r,V.Back*rows[i].r,color,sides,false);
        }
        /// <summary>A coin light enough to lie about in thousands: rim, sunk field and boss from a few rings.</summary>
        public void Coin(uint rim,uint field,uint boss)
        {
            Shape(s=>
            {
                s.Lathe(new (float y,float r)[]{(-.05f,.72f),(-.17f,.79f),(-.17f,.95f),(-.12f,1),(.12f,1),(.17f,.95f),(.17f,.79f),(.05f,.72f)},Paint(rim),14,V.Zero,null,40);
                foreach(int q in new[]{-1,1}){ s.Lathe(q>0?new (float y,float r)[]{(.105f,.78f),(.115f,.36f)}:new (float y,float r)[]{(-.115f,.36f),(-.105f,.78f)},Paint(field),14,V.Zero,null,40);s.Lathe(q>0?new (float y,float r)[]{(.10f,.44f),(.215f,.22f)}:new (float y,float r)[]{(-.215f,.22f),(-.10f,.44f)},Paint(boss),8,V.Zero,null,40); }
            });
            Sweep(V.Down*.17f,V.Up*.17f,V.Right,V.Back,V.Right,V.Back,rim,14,false);
        }
        /// <summary>A curved horn, fang or rope through the given points.</summary>
        public void Bend(V[] at,float r0,float r1,uint color,int sides=10)
        {
            Shape(s=>Worm(s,at,r0,r1,color,Math.Max(sides,10)));
            for(int i=1;i<at.Length;i++)
            {
                V d=(at[i]-at[i-1]).Normalized(),x=d.Cross(Abs(d.Z)<.96f?V.Back:V.Right).Normalized(),z=d.Cross(x); float a=Mathf.Lerp(r0,r1,(i-1f)/(at.Length-1)),b=Mathf.Lerp(r0,r1,(float)i/(at.Length-1));
                Sweep(at[i-1],at[i],x*a,z*a,x*b,z*b,color,sides,false);
            }
        }
        /// <summary>Softens the long bends of a turned profile and leaves its fine mouldings crisp.</summary>
        static (float y,float r)[] Rounded((float y,float r)[] rows)
        {
            var o=new List<(float y,float r)>{rows[0]};
            for(int i=1;i<rows.Length-1;i++)
            {
                V2 a=new(rows[i-1].r,rows[i-1].y),b=new(rows[i].r,rows[i].y),c=new(rows[i+1].r,rows[i+1].y); float reach=Min(a.DistanceTo(b),b.DistanceTo(c))*.46f;
                if(reach<.012f){ o.Add(rows[i]); continue; }
                V2 p=b+(a-b).Normalized()*reach,q=b+(c-b).Normalized()*reach; for(int k=0;k<=4;k++){ float t=k/4f; var m=p.Lerp(b,t).Lerp(b.Lerp(q,t),t); o.Add((m.Y,m.X)); }
            }
            o.Add(rows[^1]); return o.ToArray();
        }
        /// <summary>One smooth skin along a curve.</summary>
        static void Worm(Sculpt s,V[] at,float r0,float r1,uint color,int n)
        {
            const int cut=5; int last=at.Length-1,rows=last*cut+1; var v=new List<V>(); var f=new List<int[]>(); V side=V.Zero;
            V At(float u){ int i=Math.Min((int)u,last-1); V a=at[Math.Max(0,i-1)],b=at[i],c=at[i+1],d=at[Math.Min(last,i+2)]; return b.CubicInterpolate(c,a,d,u-i); }
            for(int j=0;j<rows;j++)
            {
                float u=(float)j/cut,r=Max(.0006f,Mathf.Lerp(r0,r1,u/last)); V c=At(u),d=(At(Min(last,u+.05f))-At(Max(0,u-.05f))).Normalized();
                side=(j==0?d.Cross(Abs(d.Z)<.96f?V.Back:V.Right):side-d*side.Dot(d)).Normalized(); V up=d.Cross(side); for(int i=0;i<n;i++){ float t=Tau*i/n; v.Add(c+(side*Cos(t)+up*Sin(t))*r); }
            }
            Sculpt.Grid(f,rows,n,false,true); Sculpt.Cap(v,f,0,n); Sculpt.Cap(v,f,(rows-1)*n,n); s.Emit(v,f,Paint(color),46);
        }
    }
}

/// <summary>Money, drinks, tools and the slot-idol that sells them, all sculpted.</summary>
static class Treasure
{
    public const uint Metal=0x02000000, Gloss=0x04000000, Lit=0x01000000;
    public const uint Gold=Metal|0xf4b52e, Pale=Metal|0xffdc72, Deep=Metal|0xb8741a, Iron=Metal|0x37333c, Copper=Metal|0xa9592f;
    const uint Ruby=Lit|0xe01226, Black=0x120c10, Ivory=0xeadbb4;
    static V P(float x,float y,float z=0)=>new(x,y,z);
    static V Round(float a,float r,float z=0)=>new(Cos(a)*r,Sin(a)*r,z);

    // ---- money ------------------------------------------------------------
    /// <summary>The house coin: a horned glutton with ruby eyes and a mouthful of teeth, on both faces (±Z).</summary>
    public static ArrayMesh Coin()
    {
        var p=new Part();
        p.Tube(P(0,0,-.062f),P(0,0,.062f),.44f,.44f,Gold,40);
        for(int i=0;i<36;i++) p.Box(Round(i*Tau/36,.437f),new V(.022f,.022f,.104f),Deep);
        foreach(int s in new[]{-1,1})
        {
            float z=s*.062f;
            p.Tube(P(0,0,z),P(0,0,z+s*.004f),.345f,.345f,Deep,36);
            for(int i=0;i<30;i++) p.Orb(Round(i*Tau/30,.392f,z),P(.022f,.022f,.024f),Pale,8,5);
            V F(float x,float y,float d=0)=>P(x*s,y,z+s*d);
            // Skull, cheeks and a heavy jaw.
            p.Orb(F(0,.07f),P(.205f,.185f,.060f),Gold,20,9);
            p.Orb(F(0,-.115f),P(.165f,.125f,.052f),Gold,18,8);
            foreach(int q in new[]{-1,1})
            {
                p.Orb(F(q*.125f,-.02f,.030f),P(.065f,.055f,.035f),Pale,12,7);
                p.Bend(new[]{F(q*.125f,.19f,.02f),F(q*.215f,.235f,.03f),F(q*.255f,.30f,.02f)},.042f,.010f,Pale,10);
                p.Tube(F(q*.030f,.075f,.062f),F(q*.165f,.135f,.045f),.022f,.018f,Pale,8);
                p.Orb(F(q*.088f,.065f,.052f),P(.040f,.024f,.016f),Ruby,10,6);
            }
            p.Tube(F(0,.10f,.058f),F(0,.005f,.080f),.018f,.034f,Pale,8);
            // The grin.
            p.Orb(F(0,-.098f,.046f),P(.128f,.052f,.012f),Black,16,6);
            for(int i=-3;i<=3;i++)
            {
                float x=i*.033f,c=.012f*i*i*.5f;
                p.Box(F(x,-.080f+c*.35f,.060f),P(.026f,.034f,.016f),Pale);
                if(i>-3 && i<3)p.Box(F(x,-.122f+c*.55f,.056f),P(.024f,.026f,.014f),Gold);
            }
        }
        return p.Bake();
    }
    /// <summary>The same coin for heaps of hundreds. It lies flat (±Y) with radius 1 and thickness .34.</summary>
    public static ArrayMesh SmallCoin()
    {
        var p=new Part();
        p.Coin(Gold,Metal|0x9a5410,Pale);
        return p.Bake();
    }
    /// <summary>A jewelled cup, for the top of a hoard.</summary>
    public static ArrayMesh Goblet()
    {
        var p=new Part(); Chalice(p,V.Zero,1,0x7c0d18); return p.Bake();
    }
    static void Chalice(Part p,V at,float k,uint wine)
    {
        (float,float)[] T(params (float y,float r)[] v)=>Array.ConvertAll(v,q=>(q.y*k,q.r*k));
        p.Turn(at,T((0,.120f),(.014f,.124f),(.030f,.100f),(.048f,.036f),(.085f,.024f),(.110f,.044f),(.132f,.024f),(.165f,.032f),(.190f,.088f),(.235f,.128f),(.300f,.140f),(.352f,.150f),(.362f,.146f),(.352f,.132f)),Gold,24);
        p.Tube(at+P(0,.340f*k),at+P(0,.350f*k),.130f*k,.130f*k,Gloss|wine,20);
        for(int i=0;i<8;i++){ var d=P(Cos(i*Tau/8+.39f),0,Sin(i*Tau/8+.39f)); p.Orb(at+(d*.136f+V.Up*.268f)*k,V.One*(.020f*k),i%2==0?Ruby:Lit|0x19b06a,8,5); }
        for(int i=0;i<20;i++){ var d=P(Cos(i*Tau/20),0,Sin(i*Tau/20)); p.Orb(at+(d*.146f+V.Up*.318f)*k,V.One*(.011f*k),Pale,6,4); }
    }

    // ---- the pawn chest ---------------------------------------------------------
    /// <summary>Chest body around the origin at desk height; the lid hangs from its back edge.</summary>
    public static ArrayMesh Chest()
    {
        var p=new Part(); const uint wood=0x4a2816; const float w=.36f,d=.26f;
        p.Box(P(0,.010f),P(w+.03f,.020f,d+.03f),Deep);
        p.Box(P(0,.100f,d/2-.008f),P(w,.170f,.018f),wood); p.Box(P(0,.100f,-d/2+.008f),P(w,.170f,.018f),wood);
        foreach(int q in new[]{-1,1})p.Box(P(q*(w/2-.008f),.100f),P(.018f,.170f,d),wood);
        foreach(int q in new[]{-1,1})
        {
            p.Box(P(q*.105f,.100f,d/2+.004f),P(.032f,.180f,.012f),Iron);
            foreach(float y in new[]{.035f,.100f,.165f})p.Orb(P(q*.105f,y,d/2+.012f),V.One*.008f,Pale,8,5);
            foreach(int f in new[]{-1,1}){ p.Box(P(q*(w/2),.100f,f*d/2),P(.030f,.186f,.030f),Gold);p.Orb(P(q*(w/2),.012f,f*d/2),P(.026f,.018f,.026f),Gold,10,6); }
            p.Bend(new[]{P(q*.190f,.120f,-.045f),P(q*.215f,.085f,-.03f),P(q*.215f,.085f,.03f),P(q*.190f,.120f,.045f)},.008f,.008f,Gold,8);
        }
        // The lock is a mouth that bites the key.
        p.Tube(P(0,.130f,d/2+.004f),P(0,.130f,d/2+.018f),.044f,.042f,Gold,20);p.Orb(P(0,.120f,d/2+.019f),P(.013f,.016f,.005f),Black,8,5);
        foreach(int q in new[]{-1,1}){ p.Orb(P(q*.017f,.144f,d/2+.019f),P(.008f,.006f,.004f),Ruby,8,5);p.Tube(P(q*.009f,.136f,d/2+.020f),P(q*.007f,.122f,d/2+.022f),.005f,.001f,Ivory,5); }
        // What people have pawned already.
        p.Box(P(0,.150f),P(w-.03f,.030f,d-.03f),Deep);
        for(int i=0;i<46;i++)
        {
            float x=((i*.6180339f)%1-.5f)*(w-.075f),z=((i*.7548777f)%1-.5f)*(d-.075f),y=.168f+.014f*((i*7)%3);
            var n=P(Sin(i*2.3f)*.45f,1,Cos(i*1.7f)*.45f).Normalized(); p.Tube(P(x,y,z)-n*.004f,P(x,y,z)+n*.004f,.024f,.024f,i%4==0?Pale:Gold,14);
        }
        for(int i=0;i<7;i++)p.Orb(P(((i*.38f+.1f)%1-.5f)*.25f,.196f,((i*.71f)%1-.5f)*.15f),P(.013f,.011f,.013f),(i%3) switch{0=>Ruby,1=>Lit|0x19b06a,_=>Lit|0x2d7cff},7,4);
        return p.Bake();
    }
    public static ArrayMesh ChestLid()
    {
        var p=new Part(); const uint wood=0x5a321c;
        p.Box(P(0,.022f,.13f),P(.372f,.044f,.272f),wood);p.Box(P(0,.050f,.13f),P(.316f,.016f,.216f),wood);
        foreach(int q in new[]{-1,1}){ p.Box(P(q*.172f,.026f,.13f),P(.032f,.054f,.280f),Gold);foreach(int f in new[]{0,1})p.Orb(P(q*.172f,.052f,.02f+f*.22f),P(.014f,.008f,.014f),Ruby,8,5); }
        foreach(float z in new[]{.004f,.256f})p.Box(P(0,.024f,z),P(.350f,.050f,.024f),Gold);p.Box(P(0,.002f,.272f),P(.060f,.052f,.012f),Pale);
        return p.Bake();
    }

    // ---- the machine ---------------------------------------------------------------
    /// <summary>A slot-idol: its mouth is the display window. Local origin on the floor, front on +Z.</summary>
    public static ArrayMesh Machine()
    {
        var p=new Part(); const uint red=0x3f0d12, dark=0x210709, lac=Gloss|0x4c1013;
        // Old bronze instead of fresh gold: the goods have to be the brightest things in the window.
        const uint Gold=Metal|0x6b4a22, Pale=Metal|0x8a6a3c, Deep=Metal|0x4a3016;
        const float L=-.945f,R=.555f,B=.655f,T=2.105f,M=-.195f;
        // Hollow lacquered body.
        p.Box(P(-1.045f,1.36f,.02f),P(.20f,2.62f,1.36f),red);p.Box(P(.865f,1.36f,.02f),P(.60f,2.62f,1.36f),red);
        p.Box(P(M,2.40f,.02f),P(1.52f,.58f,1.36f),red);p.Box(P(M,.335f,.02f),P(1.52f,.63f,1.36f),red);p.Box(P(M,1.36f,-.10f),P(1.52f,1.50f,1.0f),Black);
        // Velvet at the back of the window, a dim lamp over every shelf.
        for(int i=0;i<15;i++)p.Tube(P(L+.05f+i*.1f,B,.415f),P(L+.05f+i*.1f,T,.415f),.050f,.050f,0x3a0a12,10);
        for(int j=0;j<3;j++)
        {
            float y=.7f+j*.469f;
            p.Box(P(M,y,.63f),P(1.50f,.076f,.46f),0x3d2417);p.Box(P(M,y,.860f),P(1.50f,.084f,.022f),0x2e1a10);p.Box(P(M,y+.040f,.63f),P(1.48f,.006f,.42f),0x6d1019);
            for(int i=0;i<16;i++)p.Orb(P(M+(i-7.5f)*.096f,y-.050f,.862f),P(.013f,.016f,.012f),Pale,8,5);
            p.Tube(P(L+.03f,y+.400f,.56f),P(R-.03f,y+.400f,.56f),.009f,.009f,Metal|0x55402a,8);
        }
        // Gold lips around the window, with fangs biting in from both rows.
        foreach(float x in new[]{L-.030f,R+.018f}){ p.Tube(P(x,B-.03f,.76f),P(x,T+.02f,.76f),.046f,.046f,Gold,14);for(int i=0;i<8;i++)p.Orb(P(x,B+.05f+i*.195f,.800f),V.One*.016f,Ruby,8,5); }
        foreach(float y in new[]{B-.045f,T+.035f})p.Tube(P(L-.04f,y,.76f),P(R+.03f,y,.76f),.052f,.052f,Gold,14);
        for(int i=0;i<13;i++){ float x=L+.055f+i*.1165f,l=i%3==0?.105f:.062f; p.Bend(new[]{P(x,T+.030f,.800f),P(x,T-l*.5f,.822f),P(x,T-l,.806f)},.030f,.003f,i==4?Pale:Ivory,10); }
        for(int i=0;i<12;i++){ float x=L+.110f+i*.1165f,l=i%3==1?.100f:.060f; p.Bend(new[]{P(x,B-.140f,.830f),P(x,B-.140f+l*.6f,.850f),P(x,B-.140f+l,.838f)},.030f,.003f,i==8?Pale:Ivory,10); }
        p.Tube(P(L,B-.150f,.80f),P(R,B-.150f,.80f),.048f,.048f,0x5b0f12,14);
        // Forehead: brow, burning eyes, a nose that ends on the lip.
        p.Orb(P(M,2.40f,.66f),P(.76f,.25f,.13f),lac,30,13);
        foreach(int q in new[]{-1,1})
        {
            V At(float x,float y,float z)=>P(M+q*x,y,z);
            p.Orb(At(.335f,2.375f,.755f),P(.175f,.072f,.050f),Black,20,9);p.Orb(At(.335f,2.375f,.785f),P(.125f,.046f,.034f),Lit|0xb8480a,18,9);p.Orb(At(.320f,2.375f,.815f),P(.014f,.040f,.010f),Black,8,6);
            p.Bend(new[]{At(.080f,2.395f,.815f),At(.250f,2.468f,.830f),At(.420f,2.500f,.800f),At(.620f,2.560f,.700f)},.052f,.018f,Gold,12);
            p.Bend(new[]{At(.150f,2.290f,.800f),At(.330f,2.275f,.815f),At(.520f,2.330f,.770f)},.026f,.014f,Gold,10);
            p.Orb(At(.070f,2.215f,.830f),P(.058f,.046f,.050f),Gold,14,8);p.Orb(At(.070f,2.205f,.870f),P(.020f,.016f,.014f),Black,8,5);
            for(int i=0;i<3;i++)p.Bend(new[]{At(.110f+i*.030f,2.560f+i*.012f,.770f),At(.200f+i*.05f,2.620f+i*.006f,.740f)},.012f,.005f,Deep,8);
            // Horns, gilded at the root and tip.
            var h=new[]{At(.690f,2.560f,.44f),At(.940f,2.690f,.46f),At(1.090f,2.910f,.52f),At(1.060f,3.150f,.62f),At(.930f,3.290f,.72f)};
            p.Bend(h,.125f,.020f,0x2c2126,18);p.Tube(h[0].Lerp(h[1],.05f),h[0].Lerp(h[1],.35f),.140f,.132f,Gold,18);p.Tube(h[3],h[4],.060f,.012f,Gold,14);
            for(int i=0;i<3;i++){ var c=h[1].Lerp(h[2],.15f+i*.4f); p.Tube(c,c+(h[2]-h[1]).Normalized()*.030f,.112f-.012f*i,.108f-.012f*i,Deep,16); }
        }
        p.Tube(P(M,2.430f,.800f),P(M,2.235f,.850f),.040f,.066f,Gold,12);
        p.Tube(P(M,2.575f,.760f),P(M,2.575f,.800f),.082f,.076f,Gold,24);p.Orb(P(M,2.575f,.800f),P(.052f,.052f,.030f),Ruby,16,8);
        // Crown rail and a crest of blades.
        p.Box(P(0,2.695f,.03f),P(2.42f,.070f,1.44f),dark);p.Box(P(0,2.735f,.03f),P(2.36f,.026f,1.38f),Gold);
        for(int i=0;i<9;i++)
        {
            float x=-.92f+i*.23f,t=.16f+.13f*(1-Abs(i-4)/4f);
            p.Bend(new[]{P(x,2.74f,.66f),P(x,2.74f+t*.5f,.68f),P(x,2.74f+t,.655f)},.052f,.004f,Gold,8);p.Orb(P(x,2.768f,.722f),V.One*.022f,i%2==0?Ruby:Lit|0x19b06a,8,5);
        }
        // Control panel: framed screen, button collar, coin mouth.
        p.Box(P(.763f,1.60f,.76f),P(.385f,.94f,.075f),dark);
        foreach(int q in new[]{-1,1}){ p.Tube(P(.763f+q*.195f,1.105f,.785f),P(.763f+q*.195f,2.055f,.785f),.022f,.022f,Gold,10);foreach(float y in new[]{1.105f,2.055f})p.Orb(P(.763f+q*.195f,y,.79f),V.One*.036f,Gold,12,7); }
        foreach(float y in new[]{1.105f,1.665f,2.055f})p.Tube(P(.57f,y,.785f),P(.956f,y,.785f),.022f,.022f,Gold,10);
        p.Tube(P(.763f,1.386f,.79f),P(.763f,1.386f,.826f),.128f,.118f,Gold,28);for(int i=0;i<12;i++)p.Orb(P(.763f,1.386f,.826f)+Round(i*Tau/12,.112f),V.One*.011f,Pale,8,5);
        p.Tube(P(.763f,1.386f,.826f),P(.763f,1.386f,.830f),.098f,.098f,Black,24);
        // The slot that swallows money: puckered gold lips and a tongue.
        p.Orb(P(.763f,.945f,.72f),P(.155f,.105f,.075f),Gold,20,10);p.Orb(P(.763f,.945f,.780f),P(.100f,.030f,.022f),Black,16,6);p.Orb(P(.763f,.918f,.790f),P(.060f,.026f,.030f),Gloss|0xb5202a,14,7);
        for(int i=-2;i<=2;i++)p.Tube(P(.763f+i*.034f,.978f,.790f),P(.763f+i*.034f,.950f,.800f),.013f,.002f,Ivory,6);
        // The tray below.
        p.Box(P(M,.290f,.72f),P(1.38f,.235f,.05f),Black);
        foreach(float y in new[]{.165f,.415f})p.Tube(P(-.90f,y,.765f),P(.51f,y,.765f),.034f,.034f,Copper,12);
        foreach(float x in new[]{-.90f,.51f})p.Tube(P(x,.165f,.765f),P(x,.415f,.765f),.034f,.034f,Copper,12);
        for(int i=0;i<13;i++)p.Tube(P(-.80f+i*.1f,.40f,.770f),P(-.80f+i*.1f,.20f,.785f),.009f,.009f,Iron,6);
        // Sides: iron straps, grilles, pipes, and claws that carry it all.
        foreach(int q in new[]{-1,1})
        {
            foreach(float y in new[]{.32f,1.36f,2.36f}){ p.Box(P(q*1.160f,y,.02f),P(.030f,.11f,1.38f),Iron);for(int i=0;i<6;i++)p.Orb(P(q*1.180f,y,-.55f+i*.23f),V.One*.020f,Deep,8,5); }
            for(int i=0;i<9;i++)p.Box(P(q*1.155f,.62f+i*.062f,.02f),P(.020f,.030f,.86f),Black);
            p.Bend(new[]{P(q*1.215f,.25f,-.40f),P(q*1.215f,2.05f,-.40f),P(q*1.120f,2.30f,-.40f)},.050f,.050f,Copper,14);
            p.Bend(new[]{P(q*1.205f,.25f,-.26f),P(q*1.205f,1.75f,-.26f),P(q*1.120f,1.95f,-.26f)},.032f,.032f,Deep,12);
            foreach(float y in new[]{.60f,1.20f,1.80f})p.Tube(P(q*1.215f,y,-.40f),P(q*1.215f,y+.06f,-.40f),.064f,.064f,Gold,14);
            foreach(int f in new[]{-1,1})
            {
                var o=P(q*1.02f,.0f,f*.54f+.04f); p.Orb(o+P(0,.10f),P(.17f,.13f,.17f),Gold,16,8);
                for(int i=-1;i<=1;i++)p.Bend(new[]{o+P(i*.090f,.09f,f*.10f),o+P(i*.115f,.10f,f*.20f),o+P(i*.125f,.005f,f*.27f)},.046f,.006f,i==0?Gold:Deep,10);
            }
        }
        // A chain of tribute coins across the brow.
        for(int i=0;i<=22;i++)
        {
            float u=i/22f,x=-1.08f+2.16f*u,k=Sin(u*PI*4),y=2.66f-.085f*k*k;
            if(i%2==0) p.Tube(P(x,y-.02f,.775f),P(x,y-.02f,.787f),.034f,.034f,i%4==0?Pale:Gold,14); else p.Orb(P(x,y,.770f),P(.030f,.012f,.012f),Iron,8,5);
        }
        return p.Bake();
    }
    /// <summary>The blood-red reroll button, on its own so it can sink when pressed.</summary>
    public static ArrayMesh Button()
    {
        var p=new Part(); p.Tube(P(0,0,-.02f),P(0,0,.028f),.092f,.088f,Gloss|0x8e0f12,26);p.Orb(P(0,0,.026f),P(.086f,.086f,.034f),Gloss|0xe0281e,26,11); return p.Bake();
    }
    /// <summary>The arm of the machine; the pivot is at its foot.</summary>
    public static ArrayMesh Lever()
    {
        var p=new Part(); p.Orb(V.Zero,V.One*.075f,Iron,16,9);p.Tube(P(0,0),P(.03f,.52f,.10f),.032f,.024f,Gold,12);
        for(int i=0;i<4;i++){ var c=P(.03f,.52f,.10f)*(.15f+i*.12f); p.Tube(c,c+P(.002f,.026f,.005f),.040f,.040f,Deep,12); }
        p.Orb(P(.034f,.575f,.110f),V.One*.082f,Gloss|0xc8201a,20,12);p.Tube(P(.030f,.500f,.096f),P(.031f,.520f,.100f),.050f,.050f,Gold,14); return p.Bake();
    }
    public static ArrayMesh Drink(int id)=>Drinks.Make(id);
    internal static void Cup(Part p,uint wine)=>Chalice(p,V.Zero,1.02f,wine);
}

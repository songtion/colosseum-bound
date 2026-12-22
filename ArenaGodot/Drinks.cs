using Godot;
using System;
using static System.MathF;
using V=Godot.Vector3;
using Part=Gladiator.MeshPart;

/// <summary>The black market's shelf. Every good stands on y=0, about half a unit tall, and faces +Z.</summary>
static class Drinks
{
    const uint Metal=Treasure.Metal, Gloss=Treasure.Gloss, Lit=Treasure.Lit, Gold=Treasure.Gold, Pale=Treasure.Pale, Deep=Treasure.Deep, Iron=Treasure.Iron, Copper=Treasure.Copper;
    const uint Ruby=Lit|0xe01226, Black=0x120c10, Ivory=0xeadbb4;
    static V P(float x,float y,float z=0)=>new(x,y,z);
    static V Round(float a,float r,float z=0)=>new(Cos(a)*r,Sin(a)*r,z);
    static void Cork(Part p,float y,float r){ p.Tube(P(0,y-.01f),P(0,y+.045f),r*.82f,r,0x9a6b3d,12); p.Tube(P(0,y+.045f),P(0,y+.052f),r*.9f,r*.8f,0xc79a63,12); }
    static void Label(Part p,float y,float h,float r,uint c)
    {
        // A curved paper label hugging the front of the glass.
        const int n=8;
        for(int i=0;i<n;i++)
        {
            float a=-.95f+1.9f*i/n,b=-.95f+1.9f*(i+1)/n; V A=P(Sin(a)*r,y-h/2,Cos(a)*r),B=P(Sin(b)*r,y-h/2,Cos(b)*r),u=V.Up*h;
            p.Quad(A,B,B+u,A+u,c);
        }
    }
    static void Finger(Part p,V root,V dir,float k)
    {
        dir=dir.Normalized(); const uint skin=0xb98a6d;
        p.Tube(root,root+dir*.052f*k,.019f*k,.018f*k,skin,10);p.Orb(root+dir*.054f*k,V.One*.0195f*k,skin,10,6);
        p.Tube(root+dir*.054f*k,root+dir*.100f*k,.018f*k,.015f*k,skin,10);p.Orb(root+dir*.100f*k,V.One*.0155f*k,skin,10,6);
        p.Box(root+dir*.098f*k+P(0,0,.013f*k),V.One*.014f*k,Ivory);p.Tube(root-dir*.004f*k,root+dir*.004f*k,.0195f*k,.0195f*k,0x7d1016,10);
    }
    public static ArrayMesh Make(int id)
    {
        var p=new Part();
        switch(id)
        {
            case 0: // Bribe: honey-gold brandy, a coin on its belly and a chain round the neck.
                p.Turn(V.Zero,new[]{(0f,.120f),(.015f,.138f),(.18f,.146f),(.225f,.132f),(.262f,.060f),(.285f,.038f),(.385f,.036f),(.392f,.046f),(.412f,.046f),(.418f,.036f)},Gloss|0xc96a10);
                p.Turn(V.Zero,new[]{(.030f,.142f),(.036f,.150f),(.052f,.151f),(.058f,.143f)},Gold);p.Turn(V.Zero,new[]{(.176f,.147f),(.182f,.154f),(.194f,.152f),(.200f,.143f)},Gold);
                p.Tube(P(0,.115f,.138f),P(0,.115f,.160f),.056f,.056f,Gold,20);p.Tube(P(0,.115f,.160f),P(0,.115f,.163f),.042f,.042f,Deep,18);p.Orb(P(0,.115f,.163f),P(.020f,.024f,.010f),Ruby,8,5);
                for(int i=0;i<16;i++){ float a=i*Tau/16; p.Orb(P(Cos(a)*.052f,.292f-.012f*Sin(a),Sin(a)*.052f),V.One*.012f,Pale,8,5); }
                p.Turn(P(0,.418f),new[]{(0f,.040f),(.014f,.046f),(.030f,.030f),(.052f,.034f),(.074f,.022f),(.080f,.004f)},Gold,18);
                break;
            case 1: // Omen: a violet globe with an eye that looks back.
                p.Turn(V.Zero,new[]{(0f,.070f),(.012f,.082f),(.030f,.100f),(.075f,.148f),(.140f,.168f),(.205f,.146f),(.250f,.090f),(.285f,.042f),(.360f,.036f),(.372f,.050f),(.390f,.048f)},Gloss|0x5d2b9a,26);
                p.Orb(P(0,.145f,.150f),P(.074f,.050f,.034f),Ivory,18,9);p.Orb(P(0,.145f,.174f),P(.032f,.034f,.014f),Lit|0xb14cff,14,7);p.Orb(P(0,.145f,.185f),P(.008f,.028f,.006f),Black,8,5);
                foreach(int q in new[]{-1,1}) for(int i=0;i<5;i++){ float a=-.9f+i*.45f; p.Tube(P(Sin(a)*.078f,.145f+q*Cos(a)*.054f,.158f),P(Sin(a)*.104f,.145f+q*Cos(a)*.084f,.150f),.007f,.002f,Gold,6); }
                p.Turn(V.Zero,new[]{(.262f,.074f),(.268f,.082f),(.282f,.064f),(.290f,.046f)},Metal|0x9a93a8);Cork(p,.392f,.036f);
                break;
            case 2: // Nerve: a horned iron-strapped jug of red spirit.
                p.Turn(V.Zero,new[]{(0f,.128f),(.014f,.146f),(.09f,.162f),(.17f,.156f),(.235f,.110f),(.268f,.062f),(.330f,.056f),(.340f,.070f),(.360f,.068f)},Gloss|0x8e1512);
                foreach(float y in new[]{.050f,.175f})
                {
                    p.Turn(V.Zero,new[]{(y-.016f,.156f),(y-.010f,.169f),(y+.010f,.169f),(y+.016f,.154f)},Iron);
                    for(int i=0;i<10;i++)p.Orb(P(Cos(i*Tau/10)*.169f,y,Sin(i*Tau/10)*.169f),V.One*.010f,Pale,6,4);
                }
                foreach(int q in new[]{-1,1})
                {
                    p.Bend(new[]{P(q*.10f,.225f),P(q*.180f,.262f),P(q*.215f,.330f),P(q*.195f,.392f)},.036f,.005f,Ivory,12);p.Tube(P(q*.092f,.220f),P(q*.120f,.234f),.044f,.040f,Gold,12);
                    p.Tube(P(q*.022f,.128f,.158f),P(q*.082f,.152f,.150f),.013f,.009f,Black,8);p.Orb(P(q*.052f,.122f,.158f),P(.024f,.013f,.010f),Lit|0xffb52e,8,5);
                }
                for(int i=-2;i<=2;i++)p.Tube(P(i*.025f,.100f,.164f),P(i*.025f,.076f,.166f),.012f,.002f,Ivory,6);
                Cork(p,.362f,.056f);
                break;
            case 3: // Insurance: a bound parchment under a wax seal.
                p.Tube(P(-.20f,.085f,-.02f),P(.20f,.085f,-.02f),.085f,.085f,0xd9c08c,24);
                foreach(int q in new[]{-1,1}){ p.Tube(P(q*.198f,.085f,-.02f),P(q*.206f,.085f,-.02f),.062f,.050f,0xa88a58,20);p.Tube(P(q*.206f,.085f,-.02f),P(q*.255f,.085f,-.02f),.024f,.020f,0x5a3420,12);p.Orb(P(q*.268f,.085f,-.02f),V.One*.034f,Gold,12,7); }
                p.Quad(P(-.17f,.004f,.21f),P(.17f,.004f,.21f),P(.16f,.012f,.06f),P(-.16f,.012f,.06f),0xe7d2a2);for(int i=0;i<3;i++)p.Box(P(0,.013f,.095f+i*.032f),P(.24f-.05f*i,.004f,.007f),0x5a4326);
                p.Tube(P(-.024f,.085f,-.02f),P(.024f,.085f,-.02f),.090f,.090f,0x8e1414,24);p.Tube(P(0,.100f,.064f),P(0,.104f,.086f),.050f,.046f,Gloss|0xb01218,16);p.Orb(P(0,.104f,.087f),P(.026f,.026f,.010f),Gloss|0xd8262a,12,5);
                break;
            case 4: // Twin signet: two seals joined by a chain.
                foreach(int q in new[]{-1,1})
                {
                    var o=P(q*.092f,0,q*.02f); uint m=q<0?Gold:Metal|0xbfc6d0;
                    p.Turn(o,new[]{(0f,.068f),(.010f,.076f),(.040f,.076f),(.052f,.060f),(.074f,.026f),(.150f,.020f),(.170f,.036f),(.188f,.024f)},m,20);
                    p.Orb(o+P(0,.238f),P(.052f,.058f,.046f),m,16,8);foreach(int e in new[]{-1,1})p.Orb(o+P(e*.018f,.242f,.040f),P(.013f,.010f,.010f),q<0?Ruby:Lit|0x2d9cff,8,5);
                    p.Tube(o+P(-.018f,.214f,.040f),o+P(.018f,.214f,.040f),.006f,.006f,Black,6);
                }
                for(int i=0;i<9;i++){ float u=i/8f; p.Orb(P(-.092f+.184f*u,.165f-.050f*Sin(u*PI),.030f),P(.014f,.010f,.010f),Pale,8,5); }
                break;
            case 5: // Gold-leaf stamp.
                p.Box(P(0,.028f),P(.26f,.050f,.18f),Gold);p.Box(P(0,.062f),P(.20f,.022f,.13f),Deep);
                p.Turn(P(0,.070f),new[]{(0f,.046f),(.02f,.036f),(.06f,.030f),(.12f,.048f),(.19f,.062f),(.235f,.054f),(.262f,.024f),(.268f,.004f)},0x5a2418,18);p.Turn(P(0,.070f),new[]{(.052f,.034f),(.060f,.042f),(.070f,.042f),(.078f,.036f)},Gold,18);
                p.Orb(P(0,.036f,.092f),P(.024f,.018f,.010f),Ruby,10,5);
                for(int i=0;i<5;i++)p.Box(P(-.17f+i*.08f,.006f+.004f*(i%2),.155f+.015f*(i%2)),P(.055f,.004f,.050f),Pale);
                break;
            case 6: // Fence's bundle, coins showing through the knot.
                p.Turn(V.Zero,new[]{(0f,.120f),(.02f,.165f),(.09f,.190f),(.17f,.165f),(.235f,.090f),(.262f,.050f),(.290f,.058f),(.340f,.110f),(.352f,.104f),(.330f,.060f)},0x5b4a34,18);
                p.Turn(V.Zero,new[]{(.248f,.066f),(.254f,.076f),(.272f,.076f),(.278f,.062f)},0xb08a5a,16);p.Bend(new[]{P(.05f,.262f,.06f),P(.10f,.215f,.13f),P(.08f,.140f,.185f)},.012f,.010f,0xb08a5a,8);
                p.Box(P(-.07f,.10f,.172f),P(.085f,.075f,.020f),0x76603f);foreach(int q in new[]{-1,1})for(int i=0;i<3;i++)p.Tube(P(-.07f+q*.046f,.075f+i*.025f,.184f),P(-.07f+q*.034f,.075f+i*.025f,.188f),.004f,.004f,Ivory,5);
                for(int i=0;i<5;i++){ float a=.4f+i*1.2f; var c=P(Cos(a)*.040f,.345f+.008f*(i%2),Sin(a)*.040f); p.Tube(c-P(.004f,.008f),c+P(.004f,.008f),.036f,.036f,i%2==0?Gold:Pale,14); }
                for(int i=0;i<3;i++)p.Tube(P(.13f+i*.05f,0,.13f-.03f*i),P(.13f+i*.05f,.012f,.13f-.03f*i),.036f,.036f,Gold,14);
                break;
            case 7: // Encore: a drinking horn on a gold cradle.
                p.Bend(new[]{P(.18f,.360f),P(.115f,.245f),P(.010f,.160f),P(-.105f,.135f),P(-.190f,.185f),P(-.215f,.255f)},.090f,.012f,0xd9c49a,18);
                p.Tube(P(.172f,.346f),P(.190f,.378f),.100f,.104f,Gold,20);p.Tube(P(.190f,.378f),P(.192f,.382f),.090f,.088f,Gloss|0xe8951d,18);p.Tube(P(.055f,.196f),P(.030f,.176f),.070f,.066f,Gold,18);p.Orb(P(-.217f,.262f),V.One*.022f,Gold,10,6);
                p.Box(P(0,.014f),P(.26f,.028f,.12f),Deep);foreach(int q in new[]{-1,1}){ p.Tube(P(q*.07f,.026f),P(q*.055f-.005f,.115f+.02f*q),.014f,.012f,Gold,8);p.Orb(P(q*.10f,.018f,.064f),V.One*.014f,Ruby,8,5); }
                break;
            case 8: // Branding iron, still hot.
                p.Box(P(0,.020f),P(.20f,.040f,.14f),0x4a2c1c);p.Tube(P(0,.04f),P(0,.17f),.024f,.020f,0x5a3420,10);p.Tube(P(0,.17f),P(0,.37f),.014f,.014f,Iron,10);
                for(int i=0;i<4;i++)p.Tube(P(0,.062f+i*.028f),P(0,.070f+i*.028f),.028f,.028f,Copper,10);
                for(int i=0;i<14;i++)p.Tube(P(0,.44f)+Round(i*Tau/14,.078f),P(0,.44f)+Round((i+1)*Tau/14,.078f),.016f,.016f,Lit|0xff6a18,8);
                p.Tube(P(-.035f,.475f),P(.035f,.405f),.013f,.013f,Lit|0xffa42a,8);p.Tube(P(.035f,.475f),P(-.035f,.405f),.013f,.013f,Lit|0xffa42a,8);
                break;
            case 9: // Luck: green spirit, clover on the glass, a rabbit for a stopper.
                p.Turn(V.Zero,new[]{(0f,.110f),(.014f,.126f),(.10f,.140f),(.19f,.128f),(.240f,.080f),(.270f,.046f),(.325f,.042f),(.334f,.054f),(.352f,.052f)},Gloss|0x23843e);
                for(int i=0;i<4;i++)p.Orb(P(0,.120f,.142f)+Round(i*Tau/4+PI/4,.032f),P(.027f,.027f,.012f),Gold,12,6);p.Tube(P(0,.112f,.146f),P(.022f,.056f,.140f),.006f,.005f,Gold,6);
                p.Orb(P(0,.382f),P(.050f,.042f,.046f),0xe6ddd0,14,8);
                foreach(int q in new[]{-1,1}){ p.Orb(P(q*.028f,.460f,-.004f),P(.017f,.062f,.012f),0xe6ddd0,12,8);p.Orb(P(q*.028f,.458f,.006f),P(.009f,.045f,.006f),0xd98a8a,10,6);p.Orb(P(q*.018f,.390f,.040f),V.One*.007f,Black,8,5); }
                p.Turn(V.Zero,new[]{(.258f,.062f),(.262f,.070f),(.274f,.062f),(.280f,.046f)},Gold,18);
                break;
            case 10: // Fresh blood: a tall wine bottle drowned in wax.
                p.Turn(V.Zero,new[]{(0f,.090f),(.012f,.102f),(.225f,.104f),(.275f,.086f),(.315f,.044f),(.420f,.036f),(.428f,.046f),(.446f,.044f)},Gloss|0x3a0509);
                p.Turn(V.Zero,new[]{(.392f,.040f),(.398f,.048f),(.440f,.052f),(.466f,.050f),(.476f,.036f),(.480f,.004f)},Gloss|0xb80d16);
                for(int i=0;i<8;i++){ float a=i*Tau/8,l=.05f+.045f*((i*5)%3); var d=P(Cos(a),0,Sin(a)); p.Tube(d*.044f+V.Up*.402f,d*.043f+V.Up*(.402f-l),.012f,.010f,Gloss|0xb80d16,8);p.Orb(d*.044f+V.Up*(.400f-l),P(.013f,.017f,.013f),Gloss|0xb80d16,8,5); }
                Label(p,.135f,.125f,.1055f,0xd8c49a);p.Orb(P(0,.120f,.108f),P(.026f,.028f,.012f),Ruby,12,7);p.Tube(P(0,.138f,.110f),P(0,.182f,.108f),.021f,.002f,Ruby,10);
                break;
            case 11: // Bomb: black iron shell, lit fuse, a grin.
                p.Orb(P(0,.165f),V.One*.165f,Iron,28,15);p.Turn(P(0,.310f),new[]{(0f,.066f),(.012f,.070f),(.050f,.064f),(.058f,.050f)},Copper,18);
                p.Bend(new[]{P(0,.362f),P(.020f,.405f),P(.065f,.425f),P(.095f,.462f)},.012f,.010f,0xc8b083,8);p.Orb(P(.098f,.470f),P(.024f,.028f,.024f),Lit|0xffc84a,8,5);
                for(int i=0;i<6;i++)p.Tube(P(.098f,.470f),P(.098f,.470f)+Round(i*Tau/6+.3f,.050f),.008f,.001f,Lit|0xff7a1e,5);
                foreach(int q in new[]{-1,1}){ p.Orb(P(q*.052f,.195f,.146f),P(.030f,.028f,.018f),Lit|0xff4a1c,10,6);p.Tube(P(q*.020f,.218f,.160f),P(q*.090f,.240f,.130f),.011f,.008f,Copper,8); }
                for(int i=-3;i<=3;i++){ float x=i*.027f; p.Box(P(x,.110f+.004f*i*i,Sqrt(Max(0,.0247f-x*x))+.004f),P(.021f,.038f,.014f),Ivory); }
                p.Turn(V.Zero,new[]{(0f,.070f),(.010f,.078f),(.022f,.070f)},Copper,18);
                break;
            case 12: // Truce: one white flask, two necks, an olive wreath.
                p.Turn(V.Zero,new[]{(0f,.120f),(.012f,.134f),(.08f,.150f),(.150f,.138f),(.195f,.090f),(.206f,.020f)},Gloss|0xdfe6ea,26);
                foreach(int q in new[]{-1,1}){ p.Bend(new[]{P(q*.045f,.170f),P(q*.090f,.250f),P(q*.082f,.330f)},.046f,.030f,Gloss|0xdfe6ea,14);p.Tube(P(q*.082f,.326f),P(q*.080f,.344f),.042f,.042f,q<0?Gold:Metal|0x79b8d8,14);p.Orb(P(q*.079f,.368f),V.One*.030f,q<0?Ruby:Lit|0x2d9cff,12,7); }
                p.Tube(P(-.080f,.275f),P(.080f,.275f),.012f,.012f,Gold,8);
                for(int i=0;i<14;i++){ float a=PI*.62f+i/13f*PI*1.76f; p.Orb(P(0,.092f,.146f)+Round(a,.052f+.008f*(i%2==0?1:-1)),P(.015f,.010f,.006f),0x5f8a3a,8,5); }
                p.Tube(P(0,.070f,.150f),P(0,.122f,.146f),.007f,.007f,Gold,6);p.Tube(P(-.02f,.106f,.150f),P(.02f,.106f,.150f),.007f,.007f,Gold,6);
                break;
            case 13: // Riot: a crooked purple bottle in chain and spikes.
                p.Turn(V.Zero,new[]{(0f,.100f),(.012f,.120f),(.075f,.150f),(.120f,.122f),(.165f,.146f),(.215f,.110f),(.248f,.060f)},Gloss|0x6a1f86,22);
                p.Bend(new[]{P(0,.235f),P(.026f,.295f),P(-.018f,.350f),P(.010f,.402f)},.052f,.036f,Gloss|0x6a1f86,14);p.Tube(P(.008f,.398f),P(.014f,.416f),.047f,.047f,Iron,12);p.Tube(P(.013f,.414f),P(.028f,.462f),.030f,.036f,0x9a6b3d,10);
                for(int i=0;i<18;i++){ float a=i*Tau/18; p.Orb(P(Cos(a)*.134f,.120f+.018f*Sin(a*2),Sin(a)*.134f),i%2==0?P(.026f,.012f,.012f):P(.014f,.018f,.020f),Iron,8,5); }
                for(int i=0;i<7;i++){ float a=i*Tau/7+.2f; var d=P(Cos(a),0,Sin(a)); p.Tube(d*.140f+V.Up*.178f,d*.195f+V.Up*.196f,.016f,.001f,Metal|0xb9b2c4,7); }
                p.Tube(P(.030f,.112f,.146f),P(-.020f,.070f,.160f),.012f,.010f,Lit|0xffd23a,6);p.Tube(P(-.020f,.072f,.160f),P(.024f,.066f,.162f),.010f,.010f,Lit|0xffd23a,6);p.Tube(P(.024f,.068f,.162f),P(-.026f,.018f,.142f),.010f,.002f,Lit|0xffd23a,6);
                break;
            case 14: // The scribe's cup, quill and all.
                Treasure.Cup(p,0x0e1a3a);p.Bend(new[]{P(.020f,.330f),P(.080f,.440f),P(.105f,.540f)},.008f,.004f,Ivory,6);
                for(int i=0;i<9;i++){ float u=i/8f,w=.050f*Sin(PI*(.18f+.75f*u)); var c=P(.044f,.375f).Lerp(P(.106f,.545f),u); foreach(int q in new[]{-1,1})p.Quad(c,c+P(q*w*.9f,.012f,.010f),c+P(q*w+.010f,.046f,.010f),c+P(.008f,.026f),i%3==2?0xb9b0a8u:0xe9e2d4u); }
                break;
            case 15: // Painkiller: apothecary bottle, bandaged.
                p.Box(P(0,.125f),P(.200f,.250f,.130f),Gloss|0x1d8a86);p.Turn(P(0,.246f),new[]{(0f,.070f),(.026f,.044f),(.074f,.042f),(.080f,.056f),(.098f,.056f)},Gloss|0x1d8a86,18);p.Turn(P(0,.340f),new[]{(0f,.044f),(.010f,.052f),(.045f,.050f),(.055f,.034f)},Metal|0xb9c2c6,16);
                for(int i=0;i<4;i++)p.Box(P(0,.070f+i*.030f,.001f),P(.210f+.004f*(i%2),.026f,.140f+.004f*(i%2)),i%2==0?0xd9cdb4u:0xe6dcc6u);
                p.Box(P(0,.115f,.075f),P(.026f,.080f,.014f),Gloss|0xc01c22);p.Box(P(0,.115f,.075f),P(.080f,.026f,.014f),Gloss|0xc01c22);p.Quad(P(.110f,.056f,.096f),P(.135f,.060f,.100f),P(.110f,.146f,.078f),P(.09f,.150f,.076f),0xe6dcc6);
                break;
            default: // Finger wine.
                p.Turn(V.Zero,new[]{(0f,.130f),(.014f,.148f),(.03f,.152f),(.255f,.152f),(.290f,.128f),(.300f,.122f)},Gloss|0x8a7a24,26);p.Turn(P(0,.296f),new[]{(0f,.136f),(.008f,.146f),(.040f,.146f),(.050f,.120f),(.054f,.030f)},Iron,24);p.Orb(P(0,.368f),V.One*.026f,Gold,12,7);
                Finger(p,P(-.082f,.060f,.128f),P(.25f,1,.02f),1.5f);Finger(p,P(-.012f,.050f,.146f),P(-.08f,1,.02f),1.7f);Finger(p,P(.066f,.200f,.132f),P(.20f,-1,.03f),1.45f);
                p.Turn(V.Zero,new[]{(.268f,.146f),(.274f,.152f),(.284f,.140f)},0xb08a5a,20);
                break;
        }
        return p.Bake();
    }
}

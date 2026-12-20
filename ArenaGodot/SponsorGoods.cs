using Godot;
using static System.MathF;
using V=Godot.Vector3;
using Part=Gladiator.MeshPart;

// Models for the larger catalogue of thrown goods. Built from the same parts
// and worn-metal palette as the first three, about the size of the potion.
public partial class SponsorHand
{
    const uint Wood=0x6b4226, DarkWood=0x3f2616, Clay=0x9a5a35, Cork=0xa9824e, Bone=0xd8ccb0,
        Rope=0x8f7550, Venom=0x0157e03a, Frost=0x01a6e8ff, Spark=0x01fff06a, Acid=0x0193f04a,
        Oil=0x1a1512, Glow=0x01fff4d6, Sky=0x0162c8ff, Blood=0x8e1414, Sand=0xc8a565, Ash=0x5e5a57;

    static ArrayMesh[] Catalogue() => new[]
    {
        Potion(), Sword(), Shield(),
        Dagger(Venom,0x2f6b2a,true), Dagger(Frost,0x5f88a8,false), Dagger(Spark,0x8a7a2a,false),
        Tonic(), Tankard(), SmokeOrb(), Gauntlet(),
        BearTrap(), Jar(Acid,0x3e6a2c), Amphora(), Flashbang(), Doll(), Net(), SandBag(),
        Banner(), Crown(), Poster(), Grapple(), Die(), CageKey(), Lever(), Whistle(), Fan(), Bouquet(),
        Heirloom(0),Heirloom(1),Heirloom(2),Heirloom(3),Heirloom(4),Heirloom(5),Heirloom(6),Heirloom(7)
    };

    // Small funerary objects. The brass and red wax identify a temporary item
    // even when it is lying between other gifts on the stone.
    static ArrayMesh Heirloom(int kind)
    {
        var p=new Part();
        void Ring(float x,float y,float r,float width,uint metal)
        {
            V Point(int i)=>P(x+Cos(i*PI/7)*r,y+Sin(i*PI/7)*r,0);
            for(int i=0;i<14;i++)Bar(p,Point(i),Point(i+1),width,width,metal,6);
        }
        switch(kind)
        {
            case 0:
                for(int i=0;i<6;i++)
                {
                    float x=-150+60*i,z=i%2==0?40:-20;
                    Bar(p,P(x*.48f,220,z),P(x,-210+i%3*54,z),47,32,i%2==0?0x432d59u:0x251d39u,5);
                    Bar(p,P(x,-210+i%3*54,z),P(x+44,-320+i%3*54,z),33,2,0x603c73,5);
                }
                Bar(p,P(-128,160,62),P(120,160,62),29,29,Brass);
                break;
            case 1:
                Ring(0,0,181,28,Bronze);
                p.Box(P(0,0,36),P(86,570,63),Brass);
                p.Box(P(0,30,36),P(466,82,64),Brass);
                Bar(p,P(-27,156,78),P(21,115,78),8,8,Black);
                Bar(p,P(21,115,78),P(-32,72,78),8,8,Black);
                break;
            case 2: case 5:
                Bar(p,P(0,-288,0),P(0,0,0),39,34,Leather);
                for(int i=0;i<4;i++)Bar(p,P(0,-252+i*50,0),P(0,-241+i*50,0),44,44,Bronze);
                if(kind==2)
                {
                    Bar(p,P(0,-66,0),P(0,63,0),46,132,Steel,4);
                    Bar(p,P(0,63,0),P(0,336,0),132,3,Edge,4);
                }
                else
                {
                    Bar(p,P(-215,-26,0),P(215,-26,0),28,33,Brass);
                    p.Box(P(0,74,0),P(143,188,56),Steel);
                    for(int i=0;i<3;i++)Bar(p,P(-46+46*i,145,0),P(-30+46*i,i==1?281:210,0),30,2,Edge,4);
                }
                break;
            case 3:
                Ring(0,110,121,34,Steel);
                p.Box(P(0,-64,0),P(356,276,156),Bronze);
                p.Box(P(0,-66,82),P(294,213,21),Brass);
                Ball(p,P(0,-33,101),41,41,22,Black);
                Bar(p,P(0,-34,98),P(0,-127,98),12,29,Black,6);
                break;
            case 4:
                Ring(-84,71,150,28,Brass);Ring(91,-71,150,30,Edge);
                break;
            case 6:
                for(int i=0;i<3;i++)
                {
                    var a=P(-86+i*83,110,0);
                    Bar(p,a,a+P(-40,166-i*25,0),45,30,Red);
                    Bar(p,a+P(-40,166-i*25,0),a+P(-50,177-i*25,0),32,32,Brass);
                }
                Ball(p,P(-73,43,0),144,163,130,Blood);Ball(p,P(80,56,0),128,135,133,0xab1722);
                Bar(p,P(0,30,0),P(52,-261,0),201,27,Red,9);
                for(int i=0;i<4;i++)Bar(p,P(-30+i*32,145,145),P(16,-126,113),13,3,0x01ed4d23,5);
                break;
            case 7:
                Ball(p,P(0,0,0),244,218,211,Bone);
                Ball(p,P(0,0,167),141,149,76,Sky);
                Ball(p,P(0,0,222),46,122,28,Oil);
                Ball(p,P(40,78,229),32,32,24,Glow);
                Ring(0,0,246,21,Brass);break;
        }
        Ball(p,P(0,kind==6?-160:kind==7?-205:-32,kind==7?85:kind==3?0:92),47,49,25,0x01cd3422);
        return p.Bake();
    }

    // A short blade with a guard and a glowing coat. Venom drips, frost spikes, sparks zigzag.
    static ArrayMesh Dagger(uint coat,uint dull,bool drip)
    {
        var p=new Part();
        Bar(p,P(0,-300,0),P(0,-110,0),40,40,Leather,9);
        for(int i=0;i<4;i++)Bar(p,P(0,-290+46*i,0),P(0,-276+46*i,0),43,43,Rust,9);
        Ball(p,P(0,-310,0),48,36,48,Brass);
        Bar(p,P(-120,-100,0),P(120,-100,0),30,30,Bronze,8);
        Ball(p,P(-125,-100,0),34,34,34,Brass);Ball(p,P(125,-100,0),34,34,34,Brass);
        V tip=P(0,320,0);
        foreach(int z in new[]{-1,1})
        {
            p.Quad(P(-62,-80,0),P(62,-80,0),P(44,200,z*14),P(-44,200,z*14),Steel);
            p.Tri(P(-44,200,z*14),P(44,200,z*14),tip,Steel);
            p.Quad(P(-30,-60,z*18),P(30,-60,z*18),P(22,200,z*22),P(-22,200,z*22),coat);
            p.Tri(P(-22,200,z*22),P(22,200,z*22),P(0,300,z*8),coat);
        }
        Bar(p,P(-62,-80,0),P(-44,200,0),7,7,Edge,5);Bar(p,P(62,-80,0),P(44,200,0),7,7,Edge,5);
        if(drip)
            for(int i=0;i<3;i++)
            {
                V a=P(-48+48*i,40+60*i,22);
                Bar(p,a,a+P(0,-70-30*i,10),14,6,coat,6);
                Ball(p,a+P(0,-80-30*i,10),18,24,18,coat);
            }
        else if(coat==Frost)
            for(int i=0;i<4;i++)
            {
                float y=-20+i*65, s=i%2==0?1:-1;
                p.Tri(P(s*30,y,0),P(s*30,y+40,0),P(s*95,y+55,0),coat);
                p.Tri(P(s*30,y,10),P(s*30,y+40,-10),P(s*95,y+55,0),dull);
            }
        else
        {
            V a=P(-70,-40,26);
            for(int i=0;i<5;i++)
            {
                V b=P(i%2==0?70:-70,10+60*i,26);
                Bar(p,a,b,9,9,coat,5);a=b;
            }
        }
        return p.Bake();
    }

    // A slim blue flask with brass wings at the neck.
    static ArrayMesh Tonic()
    {
        var p=new Part();
        Ball(p,P(0,-150,0),150,170,150,Sky);
        Bar(p,P(0,-150,0),P(0,120,0),150,70,0x2d79b8,10);
        Bar(p,P(0,110,0),P(0,230,0),60,62,0x5a3a28,9);
        Bar(p,P(0,225,0),P(0,300,0),70,58,Cork,9);
        Bar(p,P(0,-60,0),P(0,-30,0),156,156,Brass,12);
        foreach(int s in new[]{-1,1})
            for(int i=0;i<3;i++)
                p.Tri(P(s*60,150,0),P(s*(150+40*i),250-40*i,0),P(s*(110+40*i),130-30*i,0),i==1?Edge:Brass);
        Ball(p,P(-60,-120,110),28,50,20,Glow);
        return p.Bake();
    }

    // A banded wooden tankard with foam.
    static ArrayMesh Tankard()
    {
        var p=new Part();
        Bar(p,P(0,-240,0),P(0,180,0),180,165,Wood,12);
        for(int i=0;i<12;i++)
        {
            float a=i*Tau/12;
            Bar(p,P(Cos(a)*182,-240,Sin(a)*182),P(Cos(a)*167,180,Sin(a)*167),8,8,DarkWood,4);
        }
        foreach(float y in new[]{-190f,0,140})Bar(p,P(0,y,0),P(0,y+30,0),190,190,Steel,12);
        Ball(p,P(0,190,0),170,70,170,0xefe2c4);
        Ball(p,P(70,230,40),70,50,70,0xf6eedb);
        Bar(p,P(175,120,0),P(270,90,0),30,30,DarkWood,7);
        Bar(p,P(270,90,0),P(270,-140,0),30,30,DarkWood,7);
        Bar(p,P(270,-140,0),P(175,-170,0),30,30,DarkWood,7);
        Ball(p,P(-150,0,100),30,30,30,Blood);
        return p.Bake();
    }

    // A grey clay ball with a lit fuse.
    static ArrayMesh SmokeOrb()
    {
        var p=new Part();
        Ball(p,P(0,-40,0),230,220,230,Ash);
        Bar(p,P(0,-40,0),P(0,-10,0),236,236,Steel,12);
        Bar(p,P(0,160,0),P(0,230,0),60,52,Steel,9);
        Bar(p,P(0,225,0),P(50,320,20),14,10,Rope,6);
        Ball(p,P(55,330,22),26,26,26,Fire);
        for(int i=0;i<5;i++)Ball(p,P(-150+i*70,-40+(i%2)*80,200),40,40,30,0x8d8885);
        return p.Bake();
    }

    // A riveted steel glove with knuckle plates.
    static ArrayMesh Gauntlet()
    {
        var p=new Part();
        Bar(p,P(0,-320,0),P(0,-120,0),130,150,Leather,10);
        Bar(p,P(0,-170,0),P(0,-110,0),160,160,Steel,10);
        p.Box(P(0,0,0),P(280,240,120),0x02474a52);
        for(int i=0;i<4;i++)
        {
            float x=-105+70*i;
            Bar(p,P(x,110,0),P(x,230,15),30,26,Steel,7);
            Bar(p,P(x,230,15),P(x,320,40),26,22,Steel,7);
            Ball(p,P(x,115,62),30,22,20,Brass);
        }
        Bar(p,P(-140,-40,0),P(-230,90,20),34,28,Steel,7);
        for(int i=0;i<3;i++)Ball(p,P(-90+90*i,-60,64),20,20,14,Brass);
        p.Box(P(0,40,64),P(200,40,12),Bronze);
        return p.Bake();
    }

    // Two jaws of teeth around a spring plate, chained to a stake.
    static ArrayMesh BearTrap()
    {
        var p=new Part();
        const int n=14;
        for(int i=0;i<n;i++)
        {
            float a=i*Tau/n, b=(i+1)*Tau/n;
            V u=P(Cos(a)*260,0,Sin(a)*260), w=P(Cos(b)*260,0,Sin(b)*260);
            Bar(p,u,w,22,22,Steel,6);
            V mid=(u+w)*.5f;
            p.Tri(u*.97f,w*.97f,mid*.8f+P(0,130,0),Edge);
            p.Tri(w*.97f,u*.97f,mid*.8f+P(0,130,0),0x02292321);
        }
        Bar(p,P(0,-20,0),P(0,10,0),120,120,Rust,10);
        Ball(p,P(0,15,0),50,20,50,Brass);
        Bar(p,P(-270,0,0),P(-330,-20,0),20,20,Black,6);
        for(int i=0;i<3;i++)Bar(p,P(-330-40*i,-20-10*i,0),P(-370-40*i,-30-10*i,10),14,14,i%2==0?Rust:Steel,6);
        return p.Bake();
    }

    // A round jar with a waxed cork and a bubbling coat.
    static ArrayMesh Jar(uint fill,uint glass)
    {
        var p=new Part();
        Ball(p,P(0,-60,0),240,240,240,glass);
        Ball(p,P(0,-90,0),200,170,200,fill);
        Bar(p,P(0,130,0),P(0,220,0),110,100,glass,10);
        Bar(p,P(0,210,0),P(0,290,0),112,98,Cork,10);
        Bar(p,P(0,240,0),P(0,262,0),118,118,0x7d1e1e,10);
        for(int i=0;i<4;i++)Ball(p,P(-110+70*i,60+30*(i%2),150),26,26,26,fill);
        p.Box(P(0,-40,236),P(170,120,12),Bone);
        p.Box(P(0,-40,243),P(40,80,6),Black);
        return p.Bake();
    }

    // A dark clay amphora sweating oil.
    static ArrayMesh Amphora()
    {
        var p=new Part();
        Ball(p,P(0,-60,0),200,250,200,Clay);
        Bar(p,P(0,-60,0),P(0,-20,0),206,206,DarkWood,12);
        Bar(p,P(0,170,0),P(0,280,0),80,70,Clay,10);
        Bar(p,P(0,275,0),P(0,300,0),96,96,0x6b3a22,10);
        foreach(int s in new[]{-1,1})
        {
            Bar(p,P(s*70,250,0),P(s*170,220,0),22,22,Clay,7);
            Bar(p,P(s*170,220,0),P(s*180,90,0),22,22,Clay,7);
        }
        Ball(p,P(0,290,0),70,30,70,Oil);
        for(int i=0;i<3;i++)Bar(p,P(-60+60*i,250,70),P(-70+60*i,90-40*i,190),16,10,Oil,6);
        Ball(p,P(0,-310,0),120,20,120,Oil);
        return p.Bake();
    }

    // A brass sphere banded with glowing slits.
    static ArrayMesh Flashbang()
    {
        var p=new Part();
        Ball(p,P(0,-30,0),210,210,210,Bronze);
        foreach(float y in new[]{-110f,-30,50})Bar(p,P(0,y,0),P(0,y+18,0),y==-30?214:196,y==-30?214:196,Glow,14);
        Bar(p,P(0,170,0),P(0,250,0),70,60,Steel,9);
        Bar(p,P(0,240,0),P(110,300,0),14,14,Brass,6);
        Bar(p,P(-20,210,70),P(-90,320,90),16,16,Steel,6);
        Bar(p,P(-90,320,90),P(-40,360,90),16,16,Steel,6);
        Ball(p,P(-140,40,160),40,40,30,Glow);
        return p.Bake();
    }

    // A stitched sack doll with button eyes, pierced by pins.
    static ArrayMesh Doll()
    {
        var p=new Part();
        Ball(p,P(0,-90,0),150,190,110,0x8b6a48);
        Ball(p,P(0,170,0),120,115,100,0x9a7853);
        Bar(p,P(-120,-10,0),P(-250,-120,0),50,40,0x8b6a48,8);
        Bar(p,P(120,-10,0),P(250,40,0),50,40,0x8b6a48,8);
        Bar(p,P(-60,-260,0),P(-90,-370,0),55,45,0x8b6a48,8);
        Bar(p,P(60,-260,0),P(90,-370,0),55,45,0x8b6a48,8);
        Ball(p,P(-45,190,95),26,26,10,Black);Ball(p,P(45,190,95),26,26,10,Black);
        Bar(p,P(-50,120,98),P(50,120,98),6,6,Blood,4);
        for(int i=0;i<4;i++)Bar(p,P(-20,-160+50*i,105),P(20,-160+50*i,105),5,5,Rope,4);
        V[] pins={P(-60,0,100),P(70,-80,90),P(10,220,90),P(-30,-150,100)};
        uint[] heads={Blood,0x01ff3020,Brass,Blood};
        for(int i=0;i<pins.Length;i++)
        {
            V out_=pins[i]+P(i%2==0?-60:60,60,150);
            Bar(p,pins[i],out_,6,6,Edge,4);
            Ball(p,out_,22,22,22,heads[i]);
        }
        return p.Bake();
    }

    // A bundled rope net with lead weights.
    static ArrayMesh Net()
    {
        var p=new Part();
        Ball(p,P(0,-40,0),190,180,190,0x5a4630);
        for(int i=0;i<6;i++)
        {
            float a=i*PI/6;
            V axis=new V(Cos(a),0,Sin(a));
            V prev=V.Zero;
            for(int j=0;j<=10;j++)
            {
                float t=j*PI/10;
                V q=(axis*Sin(t)*.205f)+V.Up*(Cos(t)*.195f)+P(0,-40,0);
                if(j>0)Bar(p,prev,q,9,9,Rope,4);
                prev=q;
            }
        }
        foreach(float y in new[]{-140f,-40,60})Bar(p,P(0,y,0),P(0,y+10,0),y==-40?208:172,y==-40?208:172,Rope,12);
        for(int i=0;i<5;i++)
        {
            float a=i*Tau/5;
            V root=P(Cos(a)*160,-170,Sin(a)*160);
            Bar(p,root,root+P(Cos(a)*60,-90,Sin(a)*60),8,8,Rope,4);
            Ball(p,root+P(Cos(a)*65,-110,Sin(a)*65),34,34,34,0x02545458);
        }
        Bar(p,P(0,140,0),P(0,260,0),26,20,Rope,6);
        return p.Bake();
    }

    // A tied burlap sack spilling sand.
    static ArrayMesh SandBag()
    {
        var p=new Part();
        Ball(p,P(0,-80,0),230,210,210,0x9b7a4c);
        Bar(p,P(0,90,0),P(0,170,0),120,60,0x9b7a4c,10);
        Bar(p,P(0,160,0),P(0,190,0),70,70,Rope,10);
        for(int i=0;i<5;i++)
        {
            float a=i*Tau/5;
            p.Tri(P(Cos(a)*50,190,Sin(a)*50),P(Cos(a+.6f)*50,190,Sin(a+.6f)*50),P(Cos(a+.3f)*140,300,Sin(a+.3f)*140),0xa98656);
        }
        Bar(p,P(-30,180,40),P(-160,140,120),12,12,Rope,5);
        for(int i=0;i<4;i++)p.Box(P(-170+60*i,-40+40*(i%2),205),P(30,14,8),0x7a5c36);
        for(int i=0;i<6;i++)Ball(p,P(90+20*i,150-60*i,150),18,18,18,Sand);
        Ball(p,P(150,-300,60),110,22,90,Sand);
        return p.Bake();
    }
}

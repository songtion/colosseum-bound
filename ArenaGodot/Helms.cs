using Godot;
using V = Godot.Vector3;
using System;

// Vertices in millimetres around the head pivot. +Z is the front of the mask.
// All plates, cloth and jewellery go into the same animated part as the skull.
public static class GladiatorHeads
{
    public static void Build(Gladiator.MeshPart p, Fighter f)
    {
        var h = new Smith(p);
        switch (f.Kind)
        {
            case 0: h.Cowl(false, !f.Human); break;
            case 1: h.Paladin(!f.Human); break;
            case 2: if (f.Human) h.Corinthian(); else h.Elf(false); break;
            case 3: h.Thief(!f.Human); break;
            case 4: if (f.Human) h.Shroud(); else h.Beast(true); break;
            case 5: if (f.Human) h.Sallet(); else h.Skull(); break;
            case 6: h.Berserker(!f.Human); break;
            case 7: if (f.Human) h.Cowl(true, false); else h.Elf(true); break;
        }
    }

    private sealed class Smith(Gladiator.MeshPart p)
    {
        const uint Coal = 0x130e13, Iron = 0x02524e4d, Edge = 0x02aaa499, Rust = 0x02754428,
            Brass = 0x02ad7643, Gold = 0x02e0b269, Bone = 0xead9af, Flesh = 0xb78369,
            Ember = 0x01ff5317, Candle = 0x01ffb340, Claret = 0x6e1919;
        static readonly int[] Sides = { -1, 1 };
        static V P(float x, float y, float z) => new(x, y, z);
        void Tri(uint c, V a, V b, V d) => p.Tri(a*.001f,b*.001f,d*.001f,c);
        void Quad(uint c, V a, V b, V d, V e) => p.Quad(a*.001f,b*.001f,d*.001f,e*.001f,c);
        void Bar(uint c, V a, V b, float r, float end, int n=5) =>
            p.Tube(a*.001f,b*.001f,r*.001f,end*.001f,c,n);
        void Oval(uint c, V pos, float x, float y, float z, int n=8) =>
            p.Orb(pos*.001f,P(x,y,z)*.001f,c,n,n<7 ? 3 : 5);
        void Belt(uint c, float y, float x, float z, float top, float w, float d, float dz=0, int n=10) =>
            p.Ring(P(0,y,dz)*.001f,P(0,top,dz)*.001f,new Vector2(x,z)*.001f,new Vector2(w,d)*.001f,c,n);

        // Two differently shaded faces establish a sharp fold even at portrait size.
        void Fold(uint light, uint shade, V a, V b, V ridge, V end)
        {
            Tri(light,a,ridge,end);
            Tri(shade,ridge,b,end);
            Tri(shade,b,a,end);
            Tri(light,ridge,a,b);
        }

        // A slanted cloth strip, with vertical drop at the front. Useful for bindings.
        void Bind(uint c, float y, float x, float z, float height, float slope=0, float drop=0)
        {
            V At(int i)
            {
                float a = i*MathF.Tau/12, u=MathF.Sin(a), v=MathF.Cos(a);
                return P(x*u,y+slope*u-drop*v,z*v);
            }
            V up=P(0,height,0), a=At(0);
            for(int i=1;i<=12;i++)
            {
                V b=At(i);
                Quad(c,a,b,b+up,a+up);
                a=b;
            }
        }

        void Eyes(uint glow, float z=149, int y=9, int width=63)
        {
            foreach(int s in Sides)
            {
                V inner=P(22*s,y-8,z+10), outer=P(115*s,y+15,z-23);
                Bar(Coal,inner,outer,23,36);
                Bar(glow,P(31*s,y-6,z+30),P((31+width)*s,y+9,z+11),9,14,4);
            }
        }

        void Ears(uint skin, uint shade, int reach, int y, int back)
        {
            foreach(int s in Sides)
            {
                V tip=P(s*reach,y,back), baseTop=P(123*s,62,42), baseLow=P(149*s,-64,30);
                V rim=P((reach*.49f+65)*s,y*.53f+28,23+back*.45f);
                Fold(skin,shade,baseTop,baseLow,rim,tip);
                Tri(shade,baseLow,baseTop,P(130*s,20,-65));
                Tri(skin,baseLow,tip,P(130*s,20,-65));
                Bar(skin,baseTop,rim,22,15);
                Bar(skin,rim,tip,15,2);
                if(s==1)
                {
                    Bar(Brass,baseLow,P(164,-105,38),7,7);
                    Oval(Gold,P(164,-114,40),13,21,14,5);
                }
            }
        }

        public void Cowl(bool mystic, bool cat)
        {
            uint cloth=mystic?0x59324bu:0x713551u, dark=mystic?0x341b2eu:0x422034u;
            uint trim=mystic?0xa47763u:0x995871u;
            // Construct a faceted open hood, from rear peak through temples to a projecting lip.
            V apex=P(0,229,-43), lip=P(0,161,239), rear=P(0,111,-252);
            V train=P(0,-229,-219);
            foreach(int s in Sides)
            {
                V brow=P(s*133,119,191), cheek=P(185*s,-35,138);
                V hem=P(215*s,-211,182), temple=P(s*210,65,-25), back=P(s*151,-149,-160);
                Tri(cloth,apex,lip,brow);
                Tri(cloth,apex,brow,temple);
                Tri(dark,temple,brow,cheek);
                Tri(cloth,temple,cheek,hem);
                Tri(dark,apex,temple,rear);
                Tri(cloth,temple,back,rear);
                Tri(dark,back,temple,hem);
                Tri(dark,rear,back,train);
                Tri(cloth,train,back,hem);
                Bar(trim,lip,brow,10,13);
                Bar(trim,brow,cheek,13,8);
                Bar(cloth,cheek,hem,18,15);
                Fold(dark,cloth,temple,back,P(199*s,-87,-31),P(236*s,-248,38));
                Tri(Coal,lip,brow,P(0,68,67));
                Tri(Coal,brow,cheek,P(0,68,67));
                Tri(Coal,cheek,hem,P(0,-155,108));
                if(mystic)
                {
                    Bar(Brass,P(42*s,146,226),P(84*s,130,213),5,5);
                    Oval(Gold,P(184*s,-74,150),11,19,11,5);
                }
            }
            if(cat){ Beast(false); return; }
            Oval(Coal,P(0,0,0),178,196,174);
            if(mystic)
            {
                Eyes(0x01fc593b,156,9,41);
                Fold(Brass,Gold,P(-26,164,244),P(26,164,244),P(0,206,223),P(0,104,252));
                return;
            }
            // Plague mask. Paired glass lenses and a bent, riveted steel beak.
            foreach(int s in Sides)
            {
                V axis=P(.27f*s,0,1);
                V pivot=P(80*s,29,145);
                Bar(Rust,pivot-axis*23,pivot+axis*32,73,64,9);
                Bar(Brass,pivot+axis*32,pivot+axis*46,66,63,9);
                Bar(Coal,pivot+axis*45,pivot+axis*54,52,50,9);
                Oval(Candle,pivot+axis*55,17,16,15,6);
                Quad(Edge,P(0,7,181),P(104*s,-18,136),P(60*s,-64,282),P(0,-35,293));
                Quad(Iron,P(104*s,-18,136),P(64*s,-118,128),P(23*s,-121,291),P(60*s,-64,282));
                Tri(0x02786757,P(0,-35,293),P(60*s,-64,282),P(0,-175,368));
                Tri(Iron,P(60*s,-64,282),P(23*s,-121,291),P(0,-175,368));
                Tri(0x2a2021,P(64*s,-118,128),P(23*s,-121,291),P(0,-175,368));
                Bar(Brass,P(100*s,-18,148),P(58*s,-67,286),7,5);
            }
        }

        public void Beast(bool fox)
        {
            uint coat=fox?0xbf5e2bu:0x3c3641u, dark=fox?0x65291bu:0x211f27u;
            uint chin=fox?0xe5ceadu:0x62565au;
            int snout=fox?316:269;
            Oval(coat,P(0,13,0),165,179,174);
            Bar(dark,P(0,-75,109),P(0,-105,snout-36),108,57,7);
            Bar(chin,P(0,-116,103),P(0,-145,snout-49),66,39,6);
            Bar(coat,P(0,9,110),P(0,-53,snout-18),86,46,7);
            Oval(Coal,P(0,-48,snout-7),56,36,31,6);
            Eyes(Ember,154,23,70);
            foreach(int s in Sides)
            {
                V tip=P((fox?165:194)*s,fox?310:239,-54);
                V root=P(150*s,73,37);
                Fold(coat,dark,P(44*s,136,58),root,P(116*s,137,-104),tip);
                Tri(Coal,P(74*s,147,58),P(149*s,109,53),P((fox?156:181)*s,fox?268:212,-18));
                Fold(coat,dark,P(118*s,19,115),P(102*s,111,83),P(48*s,67,182),P(14*s,31,195));
                Fold(chin,coat,P(92*s,-40,160),P(117*s,17,126),P(158*s,-37,102),P(209*s,-99,0));
                Bar(chin,P(75*s,-36,141),P(37*s,-76,snout-28),52,28,6);
                Bar(Bone,P(58*s,-82,snout-62),P(52*s,-151,snout-51),14,2);
                if(fox) Fold(coat,dark,P(42*s,93,-67),P(147*s,-3,-73),P(37*s,35,-143),P(132*s,-119,-192));
            }
            if(fox) Bind(0xa52d22,-203,158,160,55,-16,5);
        }

        public void Paladin(bool dwarf)
        {
            uint cap=dwarf?0x02956135u:0x02514342u, rail=dwarf?0x02d49a52u:0x02b99162u;
            Oval(Coal,P(0,0,4),160,174,166);
            Belt(cap,63,190,207,161,147,148);
            Belt(cap,161,147,148,203,60,63);
            Belt(rail,47,198,216,76,193,211);
            Bar(Rust,P(0,192,0),P(0,223,0),65,44,8);
            Bar(rail,P(0,221,0),P(0,dwarf?300:283,0),39,2);
            Eyes(Ember,156,5,60);
            for(int i=-3;i<=3;i++)
            {
                float a=i*.483f, x=MathF.Sin(a), z=MathF.Cos(a);
                int foot=dwarf?-81:-149;
                V from=P(191*x,89,211*z), to=P(173*x,foot,197*z);
                Bar(rail,from,to,i==0?19:14,i==0?20:14,4);
                Oval(Gold,from,14,15,14,5);
            }
            Belt(rail,dwarf?-91:-157,185,209,dwarf?-70:-137,185,209);
            foreach(int s in Sides)
            {
                Oval(cap,P(147*s,-17,-58),49,144,119,7);
                if(dwarf)
                {
                    Bar(Rust,P(s*153,90,-33),P(s*214,91,-47),57,50);
                    Bar(rail,P(s*210,91,-47),P(s*311,113,-96),49,2);
                    Bar(0xa54c21,P(5*s,-55,205),P(s*142,-134,173),37,49);
                    Bar(0x7a3319,P(126*s,-100,176),P(95*s,-286,207),57,11);
                }
            }
            if(!dwarf)return;
            Oval(0x652819,P(0,-155,153),143,139,69);
            for(int i=-1;i<=1;i++)
            {
                int x=i*68, y=i==0?-357:-287;
                for(int j=0;j<4;j++)
                {
                    float h=-99+(y+100)*j*.22f;
                    int lean=(j%2==0?1:-1)*22;
                    Bar(j%2==0?0xbf5b27u:0x964520u,P(x-lean,h,231),P(x+lean,h-54,240),40-j*4,31-j*3);
                }
                Bar(Brass,P(x,y+32,230),P(x,y+6,232),33,32);
                Bar(0xad4b24,P(x,y+6,232),P(x,y-46,248),31,3);
            }
        }

        public void Corinthian()
        {
            Oval(0x0295653d,P(0,25,0),175,186,190,10);
            Oval(Coal,P(0,-15,30),160,158,177);
            Eyes(Candle,187,0,59);
            foreach(int s in Sides)
            {
                V corner=P(165*s,51,84), nose=P(0,20,236), outer=P(144*s,62,160);
                Quad(0x02976842,P(0,144,146),P(101*s,125,129),outer,nose);
                Bar(Gold,nose,outer,13,15);
                Bar(Brass,outer,corner,15,15);
                Quad(0x02a87545,P(168*s,59,98),P(80*s,-51,205),P(81*s,-186,159),P(156*s,-126,48));
                Bar(Gold,P(80*s,-51,205),P(81*s,-186,159),9,8);
                Oval(Brass,P(166*s,14,3),36,55,55,7);
                Oval(Gold,P(194*s,14,3),16,28,28,6);
            }
            Fold(Gold,Brass,P(-25,42,227),P(25,42,227),P(0,81,207),P(0,-136,253));
            Bar(Brass,P(0,165,93),P(0,223,-84),55,49,6);
            // Swept horsehair crest, with a ragged taper over the back.
            for(int i=0;i<10;i++)
            {
                float a=i*.239f-.45f;
                float z=-MathF.Sin(a), y=MathF.Cos(a);
                float r=334+12*(i%3);
                V tip=P((i%2==0?1:-1)*23,20+r*y-13*i,-66+z*r-22*i);
                V root=P(0,45+159*y,163*z);
                Bar(i%2==0?0x286069u:0x3e8180u,root,tip,62,32,6);
                Bar(0x17393d,tip,tip+P(5,-28-8*i,-105),36,1);
            }
        }

        public void Elf(bool dark)
        {
            uint skin=dark?0x89808du:0xc8bfa6u, hair=dark?0xede9e4u:0xe2be79u;
            uint low=dark?0x9c9299u:0xa27a47u;
            Oval(skin,P(0,15,0),132,171,146);
            Belt(skin,-164,67,80,-52,127,136,26);
            Fold(skin,low,P(-28,-36,154),P(28,-36,154),P(0,32,164),P(0,-42,194));
            Ears(skin,dark?0x493441u:0x81524au,338,145,-171);
            Oval(low,P(0,94,-43),159,128,164);
            foreach(int s in Sides)
            {
                // Pale, angular locks catch the light above the temples.
                for(int j=0;j<3;j++)
                {
                    float x=s*(28+35*j);
                    V a=P(x-48,152,100-j*35), b=P(x+48,147,100-j*35);
                    Fold(hair,low,a,b,P(x,214,59-j*54),P(s*(67+54*j),60-j*13,174-j*62));
                }
                if(!dark)continue;
                Bar(low,P(133*s,73,-65),P(154*s,-161,-111),66,52);
                Fold(hair,low,P(89*s,97,102),P(153*s,98,57),P(156*s,4,110),P(167*s,-344,161));
                Fold(hair,low,P(126*s,13,-27),P(174*s,56,-141),P(186*s,-101,-129),P(247*s,-331,-185));
                Fold(hair,low,P(16*s,114,-158),P(142*s,80,-100),P(87*s,-18,-208),P(122*s,-416,-213));
            }
            if(dark)
            {
                Bar(Coal,P(-40,-90,152),P(40,-90,152),7,5);
                Bind(0x281823,-35,161,184,96,6,4);
                Bind(0x49283b,-18,166,188,35,-25,-3);
                Bind(0x5b3746,33,166,190,18,23,-2);
                Fold(Brass,Gold,P(-18,9,198),P(18,9,198),P(0,47,197),P(0,-25,198));
                // Torn reliquary halo behind the skull.
                for(int i=0;i<16;i++)
                {
                    V Point(float step, float r) => P(MathF.Sin(step*MathF.Tau/16)*r,
                        MathF.Cos(step*MathF.Tau/16)*r+12,-236);
                    Bar(i%2==0?Brass:Rust,Point(i,282),Point(i+1,282),17,17);
                    if(i<6 || i>10)
                        Bar(i%4==0?Gold:Brass,Point(i,281),Point(i,i%2==0?401:347),23,1);
                }
                return;
            }
            Eyes(Ember,135,7,52);
            Bind(0x786756,-109,139,157,54,11,-6);
            Bind(0x59463f,-94,142,165,38,-20,8);
            Bind(0xa79678,-149,122,143,47,9,4);
            Bar(Rust,P(0,110,-124),P(0,190,-237),72,58);
            Bar(Gold,P(0,155,-196),P(0,183,-226),75,76);
            for(int i=-2;i<=2;i++)
            {
                V crest=P(i*41,238-i*i*17,-318);
                V middle=P(i*51,101-14*i,-471+i*28);
                V tip=P(42+i*55,-316-i*32,-528+i*41);
                uint c=i%2==0?hair:low;
                Bar(c,P(0,173,-213),crest,52,67);
                Bar(c,crest,middle,67,59);
                Bar(c,middle,tip,58,2);
            }
        }

        public void Thief(bool goblin)
        {
            uint skin=goblin?0x8b9141u:Flesh, lip=goblin?0x636c33u:0x78503eu;
            Oval(skin,P(0,4,0),157,182,167);
            if(goblin)
            {
                Ears(skin,0x74442d,424,183,-72);
                Belt(lip,-147,92,106,-41,138,148,25);
                Eyes(Ember,158,26,68);
                foreach(int s in Sides)
                    Bar(lip,P(s*27,47,166),P(s*134,84,96),26,31);
                Bar(skin,P(0,22,173),P(0,-20,261),39,44,6);
                Bar(skin,P(0,-20,261),P(0,-139,337),45,2,6);
                // Buckled iron muzzle.
                Oval(Coal,P(0,-92,123),138,68,83);
                for(int i=-2;i<=2;i++)
                {
                    int z=214-i*i*9;
                    Bar(Brass,P(i*47,-36,z),P(i*43,-152,z-7),10,10,4);
                }
                Bind(Rust,-147,116,193,21,0,-6);
                Bind(0x474821,-216,162,159,63,12,18);
            }
            else
            {
                Eyes(Candle,151,17,56);
                foreach(int s in Sides)
                {
                    Oval(lip,P(152*s,-14,-21),27,57,31,6);
                    Bar(lip,P(23*s,27,169),P(123*s,59,104),20,26);
                }
                // A shaved scalp with an off-centre stitched wound.
                Bar(Claret,P(-19,173,50),P(-67,128,104),7,9);
                Bar(Claret,P(-67,128,104),P(-94,62,118),9,6);
                for(int i=0;i<3;i++)
                    Bar(0x301e19,P(-47-18*i,145-31*i,115+5*i),P(-82-18*i,155-31*i,88+7*i),5,4);
                Bind(0x444922,-125,170,184,90,28,-18);
                Bind(0x777439,-62,176,188,38,-24,-8);
                Bind(0x545924,-157,171,185,64,-20,8);
                Fold(0x67652e,0x3a4220,P(-142,-74,121),P(125,-84,141),P(16,-116,219),P(-21,-252,170));
            }
            Fold(0x67652e,0x354020,P(104,-84,-136),P(83,-162,-112),P(176,-116,-148),P(242,-218,-339));
        }

        public void Shroud()
        {
            Oval(0x8e5e4e,P(0,0,0),149,180,157);
            Oval(0xd2c1a2,P(0,80,-19),152,118,157);
            Eyes(Candle,148,6,54);
            // Crossed layers of bloodied linen with a narrow gap at eye level.
            Bind(0xae9682,44,158,163,69,-20,7);
            Bind(0xe0c9a6,34,164,174,38,22,-3);
            Bind(0xbfa58d,87,156,166,42,-25,5);
            Bind(0xe6d6b4,120,129,137,34,18,1);
            Bind(0x91705c,-100,161,169,76,19,3);
            Bind(0xcab79d,-78,164,181,44,-16,-3);
            Bind(0xe2d3b1,-113,157,166,41,25,-2);
            Bind(0x9e816a,-152,131,145,48,-18,5);
            Bind(0xa52d22,-221,165,167,70,15,15);
            Tri(Claret,P(-17,151,147),P(-52,116,166),P(-12,51,179));
            Tri(Claret,P(73,-60,169),P(104,-71,146),P(68,-120,149));
            Fold(0xb53828,Claret,P(-85,-141,-108),P(-42,-218,-94),P(-146,-158,-115),P(-225,-112,-481));
        }

        public void Sallet()
        {
            Oval(Iron,P(0,22,-7),176,184,192,10);
            Belt(0x023b3739,-165,158,155,51,169,184);
            Belt(0x0292857c,58,186,206,119,160,167);
            Bar(Brass,P(0,155,92),P(0,221,-11),37,33);
            Bar(Edge,P(0,215,-8),P(0,295,-28),29,1);
            Bar(Edge,P(0,194,73),P(0,88,193),15,17,4);
            foreach(int s in Sides)
            {
                V center=P(0,33,247), edge=P(173*s,51,101);
                Quad(0x02888481,P(0,97,194),P(132*s,126,118),edge,center);
                Bar(Edge,center,edge,11,13);
                V lip=P(0,-24,252), side=P(171*s,-6,87);
                Quad(Coal,center,edge,side,lip);
                Bar(0x01ff6e1e,P(39*s,2,220),P(110*s,16,154),7,12,4);
                Quad(0x0279736c,lip,side,P(141*s,-143,61),P(0,-182,186));
                for(int i=0;i<3;i++)
                {
                    int x=38+i*32;
                    Bar(0x262126,P(s*x,-49,216-i*30),P(s*x,-112,195-i*29),7,6,4);
                }
                Oval(Rust,P(171*s,24,36),23,45,47,7);
                Oval(Gold,P(187*s,23,36),17,29,29,6);
            }
            Bar(Brass,P(0,-24,253),P(0,-179,190),12,8,4);
        }

        public void Skull()
        {
            const uint Ivory=0xc3b698;
            Oval(Ivory,P(0,54,-15),161,152,175,9);
            Belt(0x8a795f,-122,96,122,31,145,157,14);
            foreach(int s in Sides)
            {
                Oval(Coal,P(73*s,18,143),66,59,39,7);
                Oval(Ember,P(75*s,18,177),22,21,17,6);
                Bar(Ivory,P(15*s,51,172),P(119*s,91,114),23,24);
                Bar(Ivory,P(137*s,-26,92),P(78*s,-56,155),32,25,6);
                Bar(Ivory,P(131*s,-44,26),P(97*s,-153,84),27,26,6);
                Bar(Rust,P(158*s,38,5),P(202*s,39,-61),14,2);
            }
            Tri(Coal,P(-28,-76,166),P(28,-76,166),P(0,11,190));
            Oval(Coal,P(0,-108,122),91,51,45);
            for(int i=-2;i<=2;i++)
            {
                int z=179-i*i*5;
                Bar(Ivory,P(i*32,-79,z),P(i*33,-119-i*i*2,z+4),14,10,4);
                if(i!=1)Bar(Bone,P(i*29,-151,z-2),P(i*27,-131,z),13,11,4);
            }
            Bar(0x8a795f,P(-86,-152,117),P(86,-152,117),24,24);
            Bar(0x37272b,P(31,176,81),P(11,140,135),6,4);
            Bar(0x37272b,P(11,140,135),P(48,108,149),4,7);
            Bind(0x304569,-195,141,134,33,12,5);
        }

        public void Berserker(bool orc)
        {
            uint skin=orc?0x819157u:Flesh, brow=orc?0x5f6d41u:0x734331u;
            Oval(skin,P(0,23,-15),orc?187:159,161,182);
            Belt(skin,-145,125,121,-8,161,153,12);
            Eyes(Ember,159,28,66);
            foreach(int s in Sides)
            {
                Bar(brow,P(s*19,55,179),P(s*138,101,99),31,37,6);
                if(!orc)
                {
                    Oval(brow,P(s*148,-3,-8),34,56,43,6);
                    Bar(Coal,P(s*96,-44,166),P(s*166,31,-3),24,18);
                    Oval(Brass,P(s*161,20,21),26,26,21,6);
                }
            }
            if(orc)
            {
                Ears(skin,0x614632,291,128,-152);
                Oval(brow,P(0,-94,113),166,105,136);
                Oval(Coal,P(0,-73,218),126,48,45);
                Oval(skin,P(0,-133,181),141,68,87);
                Oval(brow,P(0,-14,196),72,58,62,7);
                foreach(int s in Sides)
                {
                    Oval(Coal,P(32*s,-25,245),15,10,9,5);
                    Bar(0xbba678,P(s*97,-135,219),P(s*142,-83,277),43,31,6);
                    Bar(Bone,P(s*142,-83,277),P(s*161,47,265),32,2,6);
                    Bar(Bone,P(s*46,-109,257),P(s*54,-59,269),17,2);
                }
            }
            else
            {
                Oval(Coal,P(0,-87,109),132,94,108);
                for(int i=-2;i<=2;i++)
                {
                    int z=222-12*i*i;
                    Bar(Brass,P(i*54,-13,z),P(i*45,-157,z-29),9,10,4);
                    if(i<2)
                    {
                        int next=222-12*(i+1)*(i+1);
                        Bar(Iron,P(i*54,-13,z),P((i+1)*54,-13,next),13,13);
                        Bar(Brass,P(i*45,-157,z-29),P((i+1)*45,-157,next-29),11,11);
                    }
                }
            }
            // Burnt red mane with a short, narrow human ridge and a broad orc fan.
            for(int i=0;i<10;i++)
            {
                float a=i*.26f-.74f, z=-MathF.Sin(a), y=MathF.Cos(a);
                float r=(orc?345:308)+18*(i%3);
                V root=P(0,25+142*y,168*z-13);
                V tip=P((i%2==0?1:-1)*(orc?74:38),22+r*y,-97+r*z-(orc?i*14:0));
                Bar(i%2==0?0xb9361eu:0x822219u,root,tip,orc?81:60,3,5);
                Fold(0x9c271b,0x671b17,root+P(-49,0,-36),root+P(49,0,-36),
                    root+P(0,22,36),tip+P(0,0,-78));
            }
        }
    }
}

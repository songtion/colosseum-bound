using Godot;
using System;
using static System.MathF;
using V = Godot.Vector3;
using Part = Gladiator.MeshPart;

// Heads, tails and wings for the appearance roster in Looks.cs. Same faceted,
// vertex-coloured style as GladiatorHeads: millimetres about the head pivot,
// +Z is the face. Back parts hang from the cape bone in metres.
public static class LookArt
{
    const uint Coal = 0x130e13, Iron = 0x02524e4d, Edge = 0x02aaa499, Brass = 0x02ad7643, Gold = 0x02e0b269,
        Bone = 0xead9af, Lip = 0x6a3a34, Teeth = 0xe8dcc0, Horn = 0x3a2c26, HornTip = 0xb8a888;
    static readonly int[] Sides = { -1, 1 };
    static V P(float x, float y, float z) => new(x, y, z);
    static uint Shade(uint c, float k)
    {
        uint flags = c & 0xff000000;
        uint B(int s) => (uint)Math.Min(255, (c >> s & 255) * k);
        return flags | (B(16) << 16) | (B(8) << 8) | B(0);
    }

    sealed class Mm(Part p)
    {
        public void Tri(uint c, V a, V b, V d) => p.Tri(a * .001f, b * .001f, d * .001f, c);
        public void Quad(uint c, V a, V b, V d, V e) => p.Quad(a * .001f, b * .001f, d * .001f, e * .001f, c);
        public void Bar(uint c, V a, V b, float r, float end, int n = 5) => p.Tube(a * .001f, b * .001f, r * .001f, end * .001f, c, n);
        public void Oval(uint c, V pos, float x, float y, float z, int n = 8) => p.Orb(pos * .001f, P(x, y, z) * .001f, c, n, n < 7 ? 3 : 5);
        public void Belt(uint c, float y, float x, float z, float top, float w, float d, float dz = 0, int n = 10) =>
            p.Ring(P(0, y, dz) * .001f, P(0, top, dz) * .001f, new Vector2(x, z) * .001f, new Vector2(w, d) * .001f, c, n);
        public void Fold(uint light, uint shade, V a, V b, V ridge, V end)
        {
            Tri(light, a, ridge, end); Tri(shade, ridge, b, end); Tri(shade, b, a, end); Tri(light, ridge, a, b);
        }
        public void Bind(uint c, float y, float x, float z, float height, float slope = 0, float drop = 0)
        {
            V At(int i)
            {
                float a = i * Tau / 12, u = Sin(a), v = Cos(a);
                return P(x * u, y + slope * u - drop * v, z * v);
            }
            V up = P(0, height, 0), a = At(0);
            for (int i = 1; i <= 12; i++) { V b = At(i); Quad(c, a, b, b + up, a + up); a = b; }
        }
        // A curved, tapering chain of bars through the given points.
        public void Curve(uint c, uint tip, float r0, float r1, params V[] pts)
        {
            for (int i = 1; i < pts.Length; i++)
            {
                float t0 = (i - 1f) / (pts.Length - 1), t1 = (float)i / (pts.Length - 1);
                Bar(i == pts.Length - 1 ? tip : c, pts[i - 1], pts[i], r0 + (r1 - r0) * t0, r0 + (r1 - r0) * t1, 6);
            }
        }
    }

    public static void Head(Part part, LookDef l)
    {
        var h = new Mm(part);
        uint skin = l.Skin | (l.Fem ? 0x04000000u : 0), dark = Shade(skin, .72f), hair = l.Hair, hairDark = Shade(hair, .7f);
        bool fem = l.Fem;
        switch (l.Face)
        {
            case LookFace.Human when fem: Fair(h, l, skin, hair); break;
            case LookFace.Orc when fem: Fair(h, l, skin, hair); break;
            case LookFace.Human: Human(h, l, skin, dark, fem); break;
            case LookFace.Goblin: Goblin(h, l, skin, dark); break;
            case LookFace.Orc: Orc(h, l, skin, dark, fem, false); break;
            case LookFace.Troll: Orc(h, l, skin, dark, false, true); break;
            case LookFace.Skull: Skull(h, l); break;
            case LookFace.Lizard: Lizard(h, l, skin, dark); break;
            case LookFace.Bull: Bull(h, l, skin, dark); break;
            case LookFace.Wolf: Wolf(h, l, skin, dark); break;
        }
        Hair(h, l, hair, hairDark);
        if (l.Has(LookMark.Beard)) Beard(h, hair == 0 ? dark : hair, hair == 0 ? Coal : hairDark, l.Face);
        Ears(h, l, skin, dark, hair == 0 ? dark : hair);
        Horns(h, l.Horns);
        Gear(h, l, l.Cloth != 0 ? l.Cloth : 0x5a3a2a);
        if (l.Has(LookMark.Halo))
            for (int i = 0; i < 14; i++)
            {
                float a = i * Tau / 14, b = (i + 1) * Tau / 14;
                h.Bar(i % 2 == 0 ? 0x01ffd86au : 0x01e0b040u, P(Sin(a) * 150, 300, Cos(a) * 150 - 60), P(Sin(b) * 150, 300, Cos(b) * 150 - 60), 14, 14, 4);
            }
    }

    static void Eyes(Mm h, uint eye, float z, float y, float spread, float size)
    {
        foreach (int s in Sides)
        {
            h.Oval(Coal, P(spread * s, y, z), size * 1.35f, size * .9f, size * .6f, 6);
            h.Oval(eye, P(spread * s, y, z + size * .45f), size * .55f, size * .55f, size * .35f, 5);
        }
    }

    static uint Mix(uint a, uint b, float t)
    {
        uint C(int sh) => (uint)((a >> sh & 255) * (1 - t) + (b >> sh & 255) * t);
        return (C(16) << 16) | (C(8) << 8) | C(0);
    }

    // A soft, youthful face: narrow chin, large clear eyes, small nose and lips.
    static void Fair(Mm h, LookDef l, uint skin, uint hair)
    {
        uint soft = Shade(skin, .9f), brow = hair == 0 ? 0x3a2a22 : Shade(hair, .55f);
        h.Oval(skin, P(0, 30, -10), 136, 146, 142, 10);
        // Full cheeks narrowing to a small rounded chin, all facing forward.
        h.Oval(skin, P(0, -48, 52), 116, 96, 98, 10);
        h.Oval(skin, P(0, -104, 80), 62, 50, 62, 8);
        h.Oval(skin, P(0, -128, 92), 32, 24, 34, 7);
        // Natural eye colour; only demon-blooded and beast-kin keep a tint, never a glow.
        uint eye = l.Eye & 0xffffff;
        if (eye == 0x2b1f1a) eye = (hair >> 16 & 255) + (hair >> 8 & 255) > 300 ? 0x3a6ab0u : 0x6a4428u;
        foreach (int s in Sides)
        {
            V c = P(48 * s, 6, 134);
            h.Oval(0xf4ece4, c, 30, 19, 10, 8);
            h.Oval(eye, c + P(2 * s, -1, 7), 15, 17, 7, 8);
            h.Oval(Coal, c + P(2 * s, -1, 12), 7, 9, 4, 6);
            h.Oval(0xffffff, c + P(-4 * s, 6, 14), 4, 4, 2, 5);
            // Upper lid with lashes flicking outward, thin arched brow.
            h.Curve(Coal, Coal, 6, 3, c + P(-30 * s, 2, 6), c + P(-4 * s, 18, 10), c + P(24 * s, 14, 4), c + P(38 * s, 20, -4));
            h.Curve(brow, brow, 5, 3, P(20 * s, 50, 142), P(50 * s, 60, 140), P(84 * s, 50, 118));
            h.Oval(Mix(skin, 0xe07a7a, .35f) | 0x04000000u, P(70 * s, -40, 120), 22, 13, 8, 6);
        }
        h.Fold(skin, soft, P(-10, -34, 148), P(10, -34, 148), P(0, 2, 150), P(0, -40, 162));
        h.Bar(0xb85a5a, P(-22, -80, 140), P(22, -80, 140), 6, 6, 6);
        h.Oval(0xc86a68, P(0, -88, 138), 17, 8, 8, 6);
        if (l.Has(LookMark.Tusks))
            foreach (int s in Sides) h.Bar(Teeth, P(18 * s, -92, 138), P(22 * s, -74, 146), 6, 1, 4);
        // A smooth swept fringe over the forehead.
        if (l.HairStyle != LookHair.None && hair != 0)
        {
            for (int i = 0; i < 6; i++)
            {
                float x = -110 + i * 44;
                h.Fold(hair, Shade(hair, .82f), P(x - 30, 164, 70), P(x + 30, 164, 70),
                    P(x, 160, 128), P(x * .9f + 14, 84 - (i % 2) * 18 + Math.Abs(x) * .25f, 136));
            }
        }
    }

    static void Human(Mm h, LookDef l, uint skin, uint dark, bool fem)
    {
        float wide = fem ? .92f : 1;
        h.Oval(skin, P(0, 12, 0), 148 * wide, 170, 156);
        h.Belt(skin, -158, 70 * wide, 82, -48, 128 * wide, 136, 24);
        if (!fem) h.Oval(skin, P(0, -120, 92), 98, 52, 70, 7);
        // Nose, brow ridge, cheekbones and a closed mouth.
        h.Fold(skin, dark, P(-22 * wide, -30, 150), P(22 * wide, -30, 150), P(0, 36, 160), P(0, -42, fem ? 182 : 192));
        Eyes(h, l.Eye, 138, 22, 54 * wide, fem ? 22 : 19);
        foreach (int s in Sides)
        {
            h.Bar(dark, P(18 * s, 52, 150), P(92 * s, fem ? 56 : 50, 122), fem ? 8 : 13, fem ? 6 : 11);
            h.Oval(skin, P(82 * s * wide, -36, 112), 42, 34, 38, 6);
        }
        h.Bar(fem ? 0x9a4a48u : Lip, P(-30, -88, 142), P(30, -88, 142), fem ? 8 : 6, fem ? 8 : 6, 4);
        if (l.Has(LookMark.Tusks))
            foreach (int s in Sides) h.Bar(Teeth, P(28 * s, -96, 140), P(34 * s, -62, 152), 9, 1, 4);
        if (l.Eye is 0x0169ff6a)
        {
            // Ghoul: sunken cheeks and a torn grin.
            foreach (int s in Sides) h.Oval(Shade(skin, .55f), P(70 * s, -50, 118), 26, 40, 20, 6);
            for (int i = -2; i <= 2; i++) h.Bar(Teeth, P(i * 14, -82, 146), P(i * 14, -100, 146), 6, 3, 4);
        }
    }

    static void Goblin(Mm h, LookDef l, uint skin, uint dark)
    {
        h.Oval(skin, P(0, 4, 0), 160, 170, 162);
        h.Belt(dark, -150, 100, 108, -50, 146, 150, 24);
        Eyes(h, l.Eye, 150, 30, 62, 24);
        foreach (int s in Sides) h.Bar(dark, P(s * 24, 58, 160), P(s * 130, 86, 100), 22, 26);
        // Hooked nose and an underbite full of teeth.
        h.Bar(skin, P(0, 20, 166), P(0, -30, 250), 38, 30, 6);
        h.Bar(skin, P(0, -30, 250), P(0, -100, 262), 30, 4, 6);
        h.Oval(Coal, P(0, -112, 130), 108, 30, 52, 7);
        for (int i = -3; i <= 3; i++)
            h.Bar(Teeth, P(i * 26, -128, 168 - i * i * 4), P(i * 26 + 4, i % 2 == 0 ? -96 : -104, 172 - i * i * 4), 9, 2, 4);
    }

    static void Orc(Mm h, LookDef l, uint skin, uint dark, bool fem, bool troll)
    {
        float w = fem ? .9f : troll ? 1.06f : 1;
        h.Oval(skin, P(0, 20, -12), 175 * w, 162, 178);
        h.Belt(skin, -150, 118 * w, 120, -10, 156 * w, 150, 14);
        h.Oval(dark, P(0, -96, 110), 150 * w, 92, 124);
        Eyes(h, l.Eye, 160, 28, 62, 20);
        foreach (int s in Sides) h.Bar(dark, P(s * 18, 58, 176), P(s * 136, 96, 104), troll ? 34 : 28, 32, 6);
        if (troll)
        {
            // Long drooping nose of a cave troll or an ogre's flat one.
            h.Bar(skin, P(0, 30, 170), P(0, -70, 290), 44, 22, 6);
            h.Oval(skin, P(0, -76, 286), 30, 26, 26, 6);
        }
        else
        {
            h.Oval(dark, P(0, -10, 196), 66 * w, 54, 58, 7);
            foreach (int s in Sides) h.Oval(Coal, P(28 * s, -24, 240), 14, 9, 8, 5);
        }
        h.Oval(Coal, P(0, -78, 212), 110 * w, 40, 40);
        if (l.Has(LookMark.Tusks))
            foreach (int s in Sides)
            {
                float big = fem ? .65f : 1;
                h.Bar(0xd8c8a0, P(s * 70, -120, 210), P(s * 92, -40 - 40 * big, 250), 24 * big, 2, 6);
            }
    }

    static void Skull(Mm h, LookDef l)
    {
        uint ivory = l.Skin, dim = Shade(ivory, .7f);
        h.Oval(ivory, P(0, 54, -15), 158, 150, 172, 9);
        h.Belt(dim, -122, 96, 122, 31, 145, 157, 14);
        foreach (int s in Sides)
        {
            h.Oval(Coal, P(70 * s, 18, 143), 62, 56, 38, 7);
            h.Oval(l.Eye, P(72 * s, 18, 176), 20, 19, 15, 6);
            h.Bar(ivory, P(15 * s, 51, 172), P(119 * s, 91, 114), 22, 22);
            h.Bar(ivory, P(137 * s, -26, 92), P(78 * s, -56, 155), 30, 24, 6);
        }
        h.Tri(Coal, P(-26, -76, 166), P(26, -76, 166), P(0, 11, 190));
        h.Oval(Coal, P(0, -108, 122), 88, 48, 44);
        for (int i = -2; i <= 2; i++)
        {
            float z = 178 - i * i * 5;
            h.Bar(ivory, P(i * 31, -80, z), P(i * 32, -118, z + 4), 13, 10, 4);
            h.Bar(Bone, P(i * 28, -150, z - 2), P(i * 27, -130, z), 12, 10, 4);
        }
        h.Bar(dim, P(-84, -152, 117), P(84, -152, 117), 22, 22);
        h.Bar(0x37272b, P(31, 176, 81), P(11, 140, 135), 6, 4);
    }

    static void Lizard(Mm h, LookDef l, uint skin, uint dark)
    {
        uint belly = Shade(skin, 1.35f);
        h.Oval(skin, P(0, 20, -10), 140, 140, 160);
        h.Bar(skin, P(0, 0, 80), P(0, -30, 300), 105, 52, 7);
        h.Bar(belly, P(0, -86, 60), P(0, -88, 280), 80, 34, 7);
        h.Oval(Coal, P(0, -58, 200), 74, 14, 96, 6);
        foreach (int s in Sides)
        {
            h.Oval(dark, P(88 * s, 48, 92), 46, 38, 44, 6);
            h.Oval(l.Eye, P(104 * s, 50, 112), 20, 22, 18, 6);
            h.Oval(Coal, P(108 * s, 50, 122), 6, 18, 8, 4);
            h.Oval(Coal, P(22 * s, -8, 298), 8, 6, 6, 4);
            for (int i = 0; i < 4; i++)
                h.Bar(Teeth, P(s * (40 - i * 4), -58, 250 - i * 40), P(s * (40 - i * 4), -76, 254 - i * 40), 7, 1, 4);
        }
        // Spined crest down the back of the skull.
        for (int i = 0; i < 5; i++)
            h.Fold(dark, Shade(skin, .55f), P(-14, 140 - i * 30, 60 - i * 52), P(14, 140 - i * 30, 60 - i * 52),
                P(0, 150 - i * 30, 40 - i * 52), P(0, 210 - i * 34, 20 - i * 60));
    }

    static void Bull(Mm h, LookDef l, uint skin, uint dark)
    {
        h.Oval(skin, P(0, 30, -10), 172, 168, 170);
        h.Bar(skin, P(0, -10, 90), P(0, -70, 270), 112, 92, 7);
        h.Oval(Shade(skin, 1.4f), P(0, -86, 268), 98, 70, 50, 7);
        foreach (int s in Sides)
        {
            h.Oval(Coal, P(36 * s, -80, 310), 16, 12, 8, 5);
            h.Oval(Coal, P(96 * s, 46, 120), 30, 24, 22, 6);
            h.Oval(l.Eye, P(104 * s, 46, 134), 13, 12, 10, 5);
            h.Bar(dark, P(30 * s, 84, 140), P(120 * s, 84, 96), 26, 22);
        }
        // Brass nose ring.
        for (int i = 0; i < 8; i++)
        {
            float a = i * Tau / 8, b = (i + 1) * Tau / 8;
            h.Bar(Gold, P(Sin(a) * 34, -128 + Cos(a) * 30, 312), P(Sin(b) * 34, -128 + Cos(b) * 30, 312), 7, 7, 4);
        }
        h.Oval(dark, P(0, -150, 160), 120, 50, 90);
    }

    static void Wolf(Mm h, LookDef l, uint skin, uint dark)
    {
        uint chin = Shade(skin, 1.6f);
        h.Oval(skin, P(0, 13, 0), 165, 179, 174);
        h.Bar(dark, P(0, -75, 109), P(0, -105, 280), 108, 57, 7);
        h.Bar(chin, P(0, -116, 103), P(0, -145, 260), 66, 39, 6);
        h.Bar(skin, P(0, 9, 110), P(0, -53, 290), 86, 46, 7);
        h.Oval(Coal, P(0, -48, 300), 56, 36, 31, 6);
        Eyes(h, l.Eye, 150, 26, 70, 20);
        foreach (int s in Sides)
        {
            h.Fold(skin, dark, P(118 * s, 19, 115), P(102 * s, 111, 83), P(48 * s, 67, 182), P(14 * s, 31, 195));
            h.Fold(chin, skin, P(92 * s, -40, 160), P(117 * s, 17, 126), P(158 * s, -37, 102), P(229 * s, -119, -10));
            h.Bar(Teeth, P(52 * s, -96, 240), P(48 * s, -160, 250), 14, 2);
        }
    }

    static void Hair(Mm h, LookDef l, uint hair, uint low)
    {
        if (l.HairStyle == LookHair.None || hair == 0) return;
        bool beast = l.Face != LookFace.Human;
        // Cap of hair over the crown, leaving the face open.
        h.Oval(hair, P(0, 78, -30), 160, 124, 160);
        foreach (int s in Sides)
            for (int j = 0; j < 3; j++)
            {
                float x = s * (26 + 34 * j);
                h.Fold(hair, low, P(x - 46, 150, 104 - j * 34), P(x + 46, 145, 104 - j * 34),
                    P(x, 196, 64 - j * 52), P(s * (62 + 52 * j), 70 - j * 12, 168 - j * 60));
            }
        switch (l.HairStyle)
        {
            case LookHair.Long:
                foreach (int s in Sides)
                {
                    h.Fold(hair, low, P(96 * s, 100, 70), P(150 * s, 96, 20), P(156 * s, 0, 100), P(150 * s, -260, 70));
                    h.Fold(hair, low, P(130 * s, 40, -40), P(170 * s, 50, -140), P(176 * s, -90, -120), P(200 * s, -330, -150));
                    h.Fold(hair, low, P(20 * s, 110, -150), P(140 * s, 80, -100), P(80 * s, -20, -200), P(100 * s, -400, -200));
                }
                break;
            case LookHair.Tail:
                h.Oval(low, P(0, 120, -150), 40, 40, 40, 6);
                h.Curve(hair, low, 52, 10, P(0, 120, -160), P(0, 40, -240), P(10, -120, -260), P(20, -280, -230));
                break;
            case LookHair.Braid:
                for (int i = 0; i < 7; i++)
                    h.Oval(i % 2 == 0 ? hair : low, P(i % 2 == 0 ? 8 : -8, 70 - i * 58, -170 - i * 10), 40 - i * 2, 38, 36, 6);
                if (l.Fem)
                    foreach (int s in Sides)
                        for (int i = 0; i < 4; i++)
                            h.Oval(i % 2 == 0 ? hair : low, P(150 * s, -20 - i * 50, 40), 26, 30, 26, 6);
                break;
            case LookHair.Mohawk:
                for (int i = 0; i < 7; i++)
                {
                    float a = -.9f + i * .33f;
                    V root = P(0, 40 + 150 * Cos(a), 160 * Sin(a));
                    h.Fold(hair, low, root + P(-16, 0, -20), root + P(16, 0, -20), root + P(0, 0, 20),
                        root + P(0, 110 * Cos(a), 110 * Sin(a) - 30));
                }
                break;
            case LookHair.Bun:
                h.Oval(hair, P(0, 190, -90), 60, 56, 60, 7);
                h.Bar(Brass, P(-80, 200, -90), P(80, 196, -84), 6, 6, 4);
                break;
            case LookHair.Wild:
                for (int i = 0; i < 11; i++)
                {
                    float a = i * Tau / 11;
                    V root = P(Sin(a) * 120, 110 + 30 * Cos(a * 2), Cos(a) * 110 - 40);
                    if (root.Z > 90) root.Y += 30;
                    float k = l.Ears is LookEars.Cat or LookEars.Fox or LookEars.Wolf or LookEars.Bear or LookEars.Rabbit ? .55f : 1;
                    h.Bar(i % 2 == 0 ? hair : low, root, root + P(Sin(a) * 90, 50 + 40 * (i % 3), Cos(a) * 70 - 60) * k, 44, 2, 5);
                }
                break;
            case LookHair.Short:
                h.Oval(low, P(0, 40, -110), 150, 110, 90);
                break;
        }
        if (beast) h.Oval(low, P(0, 60, -110), 140, 110, 90);
    }

    static void Beard(Mm h, uint c, uint low, LookFace face)
    {
        float z = face == LookFace.Human ? 120 : 160;
        h.Oval(c, P(0, -120, z), 112, 80, 80);
        foreach (int s in Sides) h.Fold(c, low, P(80 * s, -40, z - 30), P(110 * s, -80, z - 70), P(70 * s, -140, z + 10), P(40 * s, -260, z + 20));
        h.Curve(c, low, 46, 8, P(0, -150, z + 20), P(0, -240, z + 30), P(0, -330, z + 10));
    }

    static void Ears(Mm h, LookDef l, uint skin, uint dark, uint fur)
    {
        uint inner = Shade(skin, .55f);
        foreach (int s in Sides)
            switch (l.Ears)
            {
                case LookEars.Elf:
                case LookEars.Small:
                case LookEars.Goblin:
                {
                    int reach = l.Ears switch { LookEars.Elf => 330, LookEars.Goblin => 390, _ => 230 };
                    int y = l.Ears switch { LookEars.Elf => 140, LookEars.Goblin => 60, _ => 90 };
                    int back = l.Ears switch { LookEars.Goblin => -20, _ => -150 };
                    V tip = P(s * reach, y, back), top = P(118 * s, 60, 40), low = P(146 * s, -60, 28);
                    V rim = P((reach * .49f + 64) * s, y * .53f + 26, 22 + back * .45f);
                    h.Fold(skin, dark, top, low, rim, tip);
                    h.Tri(inner, low, top, P(128 * s, 20, -62));
                    h.Tri(skin, low, tip, P(128 * s, 20, -62));
                    h.Bar(skin, rim, tip, 14, 2);
                    if (l.Ears == LookEars.Elf && s == 1) h.Oval(Gold, P(158, -70, 36), 11, 18, 12, 5);
                    break;
                }
                case LookEars.Cat:
                case LookEars.Fox:
                case LookEars.Wolf:
                {
                    bool fox = l.Ears == LookEars.Fox;
                    float tall = l.Ears == LookEars.Wolf ? 120 : fox ? 150 : 110;
                    tall += 50;
                    V a = P(46 * s, 178, 46), b = P(146 * s, 138, 12), ridge = P(102 * s, 178, -44), tip = P(124 * s, 178 + tall, -24);
                    h.Fold(fur, Shade(fur, .7f), a, b, ridge, tip);
                    h.Tri(fox ? 0xf0e0c8u : 0x6a3a3au, a + P(8 * s, 4, 6), b + P(-8 * s, 4, 6), tip + P(-4 * s, -24, 6));
                    break;
                }
                case LookEars.Rabbit:
                {
                    h.Curve(fur, fur, 34, 18, P(56 * s, 150, 0), P(78 * s, 300, -20), P(96 * s, 430, -60));
                    h.Bar(0xd8a0a0, P(58 * s, 170, 22), P(90 * s, 400, -36), 16, 8, 4);
                    break;
                }
                case LookEars.Bear:
                    h.Oval(fur, P(120 * s, 176, -10), 52, 50, 32, 7);
                    h.Oval(Shade(fur, .6f), P(122 * s, 176, 14), 30, 28, 14, 6);
                    break;
            }
    }

    static void Horns(Mm h, LookHorns horns)
    {
        foreach (int s in Sides)
            switch (horns)
            {
                case LookHorns.Curl:
                    h.Curve(Horn, HornTip, 30, 4, P(60 * s, 140, 60), P(90 * s, 200, 30), P(110 * s, 230, -40), P(116 * s, 210, -110), P(104 * s, 160, -150));
                    break;
                case LookHorns.Ram:
                    h.Curve(0x8a7a62, HornTip, 40, 8, P(90 * s, 130, 40), P(150 * s, 170, -20), P(200 * s, 120, -60), P(210 * s, 20, -20),
                        P(180 * s, -40, 40), P(150 * s, -10, 90));
                    break;
                case LookHorns.Bull:
                    h.Curve(0xd8c8a0, 0x2a2420, 42, 6, P(130 * s, 110, 0), P(220 * s, 130, 30), P(290 * s, 190, 70), P(300 * s, 270, 110));
                    break;
                case LookHorns.Spike:
                    for (int i = 0; i < 3; i++)
                        h.Bar(i == 0 ? Horn : HornTip, P((50 + i * 30) * s, 150 - i * 30, -20 - i * 50),
                            P((80 + i * 46) * s, 230 - i * 30, -70 - i * 70), 20 - i * 3, 1, 5);
                    break;
            }
    }

    static void Gear(Mm h, LookDef l, uint cloth)
    {
        uint dark = Shade(cloth, .6f);
        switch (l.Gear)
        {
            case LookGear.Cap:
                h.Belt(Iron, 60, 172, 180, 150, 140, 146);
                h.Belt(Iron, 150, 140, 146, 200, 40, 40);
                h.Belt(Brass, 54, 178, 186, 74, 176, 184);
                h.Oval(0x01ffd060, P(0, 110, 182), 26, 22, 16, 6);
                break;
            case LookGear.Helm:
                h.Belt(Iron, 40, 176, 186, 150, 150, 158);
                h.Belt(Iron, 150, 150, 158, 210, 50, 50);
                h.Belt(Edge, 34, 182, 192, 52, 180, 190);
                h.Bar(Edge, P(0, 70, 196), P(0, -40, 210), 14, 10, 4);
                foreach (int s in Sides) h.Quad(Iron, P(150 * s, 40, 90), P(176 * s, 40, -20), P(160 * s, -110, -10), P(120 * s, -110, 90));
                break;
            case LookGear.Hood:
            {
                V apex = P(0, 229, -43), lip = P(0, 171, 219), rear = P(0, 111, -252), train = P(0, -229, -219);
                foreach (int s in Sides)
                {
                    V brow = P(s * 150, 129, 181), cheek = P(190 * s, -35, 128), hem = P(215 * s, -211, 162);
                    V temple = P(s * 214, 65, -25), back = P(s * 156, -149, -160);
                    h.Tri(cloth, apex, lip, brow); h.Tri(cloth, apex, brow, temple); h.Tri(dark, temple, brow, cheek);
                    h.Tri(cloth, temple, cheek, hem); h.Tri(dark, apex, temple, rear); h.Tri(cloth, temple, back, rear);
                    h.Tri(dark, back, temple, hem); h.Tri(dark, rear, back, train); h.Tri(cloth, train, back, hem);
                    h.Bar(dark, lip, brow, 10, 13); h.Bar(dark, brow, cheek, 13, 8);
                }
                break;
            }
            case LookGear.Circlet:
                h.Belt(Gold, 92, 156, 166, 108, 156, 166, -10, 12);
                h.Oval(0x0156c8ff, P(0, 104, 168), 18, 20, 12, 6);
                break;
            case LookGear.Crown:
                h.Belt(Gold, 120, 150, 160, 150, 150, 160, -10, 12);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Tau / 8;
                    h.Bar(Gold, P(Sin(a) * 150, 148, Cos(a) * 160 - 10), P(Sin(a) * 140, 230, Cos(a) * 150 - 10), 18, 1, 4);
                }
                h.Oval(0x01ff3a3a, P(0, 140, 158), 16, 18, 10, 6);
                break;
            case LookGear.Band:
                h.Bind(cloth == 0x5a3a2a ? 0x8a2a20 : cloth, 70, 160, 168, 34, 6, -4);
                h.Curve(cloth == 0x5a3a2a ? 0x8a2a20 : cloth, dark, 16, 4, P(30, 90, -160), P(70, 40, -240), P(90, -60, -270));
                break;
            case LookGear.Blind:
                h.Bind(0x8a7a5a, -4, 162, 176, 56, 4, 2);
                h.Curve(0x8a7a5a, 0x6a5a3a, 16, 4, P(-20, 20, -170), P(-60, -40, -240), P(-70, -150, -250));
                break;
        }
    }

    // Tails and wings hang from the cape pivot: the upper back, +Z the front.
    public static void Back(Part m, LookDef l)
    {
        uint fur = l.Hair != 0 ? l.Hair : l.Skin;
        V T(float x, float y, float z) => new(x, y, z);
        void Chain(uint c, uint tip, float[] r, params V[] p)
        {
            for (int i = 1; i < p.Length; i++) m.Tube(p[i - 1], p[i], r[i - 1], r[i], i >= p.Length - 2 ? tip : c, 6);
        }
        switch (l.Tail)
        {
            case LookTail.Cat:
                Chain(fur, Shade(fur, .7f), new[] { .03f, .03f, .028f, .026f, .024f, .02f, .004f },
                    T(0, -.6f, -.05f), T(.05f, -.72f, -.3f), T(.1f, -.7f, -.55f), T(.14f, -.55f, -.72f), T(.16f, -.36f, -.78f), T(.12f, -.22f, -.72f), T(.08f, -.18f, -.64f));
                break;
            case LookTail.Fox:
                Chain(fur, 0xf0e4d0, new[] { .044f, .088f, .173f, .194f, .151f, .106f, .024f, .002f },
                    T(0, -.6f, -.025f), T(.266f, -.676f, -.557f), T(.434f, -.726f, -.738f), T(.597f, -.677f, -.866f),
                    T(.682f, -.534f, -.981f), T(.677f, -.369f, -.946f), T(.642f, -.269f, -.82f), T(.591f, -.302f, -.733f));
                break;
            case LookTail.Wolf:
                Chain(fur, Shade(fur, .6f), new[] { .05f, .09f, .12f, .11f, .07f, .01f },
                    T(0, -.6f, -.05f), T(.04f, -.72f, -.28f), T(.08f, -.86f, -.48f), T(.1f, -.98f, -.6f), T(.1f, -1.08f, -.66f), T(.09f, -1.16f, -.68f));
                break;
            case LookTail.Lizard:
                Chain(l.Skin, Shade(l.Skin, .7f), new[] { .12f, .1f, .075f, .05f, .028f, .004f },
                    T(0, -.58f, -.06f), T(0, -.78f, -.32f), T(.04f, -.92f, -.62f), T(.12f, -.98f, -.92f), T(.24f, -1f, -1.16f), T(.36f, -1f, -1.3f));
                break;
            case LookTail.Demon:
            {
                V[] p = { T(0, -.6f, -.05f), T(.06f, -.78f, -.3f), T(.18f, -.82f, -.6f), T(.3f, -.66f, -.8f), T(.34f, -.48f, -.86f) };
                Chain(Shade(l.Skin, .7f), Shade(l.Skin, .6f), new[] { .022f, .02f, .018f, .015f, .012f }, p);
                V tip = p[^1], up = T(0, .11f, -.02f), side = T(.06f, 0, 0);
                m.Tri(tip - side, tip + side, tip + up, Shade(l.Skin, .45f));
                m.Tri(tip + side, tip - side, tip + up, Shade(l.Skin, .45f));
                m.Tri(tip - side, tip + side, tip - up * .35f, Shade(l.Skin, .45f));
                m.Tri(tip + side, tip - side, tip - up * .35f, Shade(l.Skin, .45f));
                break;
            }
            case LookTail.Rabbit:
                m.Orb(T(0, -.64f, -.14f), T(.07f, .07f, .07f), fur, 7, 4);
                break;
            case LookTail.Bull:
                Chain(l.Skin, l.Skin, new[] { .016f, .014f, .012f, .01f }, T(0, -.6f, -.08f), T(.02f, -.74f, -.22f), T(.03f, -.9f, -.28f), T(.03f, -1.02f, -.28f));
                m.Orb(T(.03f, -1.08f, -.28f), T(.04f, .08f, .04f), fur == l.Skin ? Coal : fur, 6, 4);
                break;
        }
        if (l.Wings == LookWings.None) return;
        bool bat = l.Wings == LookWings.Bat;
        float span = l.Height < .8f ? .65f : 1;
        uint bone = bat ? Shade(l.Skin, .6f) : (l.Cloth != 0 ? Shade(l.Cloth, .9f) : 0xe8e0d0u);
        uint skin = bat ? (l.Cloth != 0 ? l.Cloth : Shade(l.Skin, .5f)) : (l.Hair == 0x101014 ? 0x24222au : 0xf2ece0u);
        foreach (int s in Sides)
        {
            V root = T(.1f * s, -.08f, -.06f);
            V elbow = root + T(.3f * s, .26f, -.2f) * span;
            V wrist = root + T(.62f * s, .2f, -.3f) * span;
            m.Tube(root, elbow, .03f, .022f, bone, 5);
            m.Tube(elbow, wrist, .022f, .014f, bone, 5);
            V[] tips = {
                root + T(.7f * s, -.22f, -.36f) * span, root + T(.56f * s, -.46f, -.32f) * span,
                root + T(.34f * s, -.52f, -.24f) * span, root + T(.1f * s, -.4f, -.12f) * span };
            void Web(V a, V b, V c, uint col) { m.Tri(a, b, c, col); m.Tri(b, a, c, Shade(col, .72f)); }
            if (bat)
            {
                foreach (var tip in tips) m.Tube(wrist, tip, .012f, .003f, bone, 4);
                Web(elbow, wrist, tips[0], skin);
                for (int i = 0; i + 1 < tips.Length; i++) Web(wrist, tips[i], tips[i + 1], Shade(skin, i % 2 == 0 ? 1f : .85f));
                Web(wrist, tips[^1], root, Shade(skin, .9f));
                Web(root, elbow, wrist, skin);
            }
            if (!bat)
            {
                // Layers of long feathers fanned from the arm.
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f;
                    V on = i < 4 ? root.Lerp(elbow, .2f + t * 1.6f) : elbow.Lerp(wrist, (t - .4f) / .6f);
                    V dir = T((.1f + .4f * t) * s, -.5f + .25f * t, -.06f - .14f * t) * span;
                    V side = T(.05f * s, .02f, 0);
                    uint c = Shade(skin, i % 2 == 0 ? 1f : .86f);
                    m.Quad(on - side, on + side, on + dir + side * .5f, on + dir - side * .5f, c);
                    m.Quad(on + side, on - side, on + dir - side * .5f, on + dir + side * .5f, Shade(c, .75f));
                }
                m.Tri(root, elbow, wrist, skin);
                m.Tri(elbow, root, wrist, Shade(skin, .8f));
            }
        }
    }
}

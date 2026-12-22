using Godot;
using System.Collections.Generic;
using W = Godot.Vector3;
using static System.MathF;

// Solid models for the 48 arts. The arena is unlit, so each face is shaded by
// hand against a fixed sun and drawn opaque, under the glow of ArtFx/ArtFx2.
// Also the floor scars and the camera jolt shared by every art.
public partial class Game
{
    ArrayMesh solids;
    ShaderMaterial solidMaterial;
    float artShake, fxClock;
    struct Scar { public W At, Dir; public int Kind; public float Age, Size; }
    readonly List<Scar> scars = new();
    readonly HashSet<Battle.ArtZone> markedZones = new();
    const float ScarLife = 6f;
    static readonly W SunFx = new W(-.4f, .8f, .45f).Normalized();
    static readonly Color Steel = new("c9d3dc"), DarkRock = new("4d3b34"), Coal = new("2b2224"), IceSolid = new("bfe9ff"),
        Wood = new("6b4a2f"), Gilt = new("e8b84a"), ScaleTone = new("8f2a17"), Spore = new("4f6b2a"), Gore = new("8c1418");

    void ResetModels()
    {
        scars.Clear();
        markedZones.Clear();
        artShake = 0;
        solids?.ClearSurfaces();
    }

    void BeginModels(float dt)
    {
        if (solids == null)
        {
            solids = new ArrayMesh(); solidBuffer = new FxBuffer(solids, true);
            solidMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://HeroArt/Solid.gdshader") };
            arena.AddChild(new MeshInstance3D { Name = "ArtModels", Mesh = solids, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        solidBuffer.Count = 0;
        fxClock += dt;
        artShake *= Exp(-dt * 9);
        bool live = arena.Visible && phase == Phase.Fight && artShake > .004f;
        cam.HOffset = live ? Sin(fxClock * 83) * artShake : 0;
        cam.VOffset = live ? Cos(fxClock * 71) * artShake : 0;
        viewModel.Position = new W(cam.HOffset, cam.VOffset, 0);
        for (int i = scars.Count - 1; i >= 0; i--)
        {
            var s = scars[i];
            s.Age += dt;
            if (s.Age >= ScarLife) { scars.RemoveAt(i); continue; }
            scars[i] = s;
            if (arena.Visible) DrawScar(s);
        }
    }

    void EndModels() => solidBuffer.Upload(solidMaterial);
    void Jolt(float amount) => artShake = Max(artShake, amount);

    // 0 cracked star, 1 long cut, 2 scorch, 3 frost.
    void AddScar(W at, W dir, int kind, float size)
    {
        if (scars.Count >= 48) scars.RemoveAt(0);
        scars.Add(new Scar { At = new W(at.X, .035f, at.Z), Dir = dir, Kind = kind, Size = size });
    }

    void DrawScar(Scar s)
    {
        float a = ClampFx(s.Age / .12f) * ClampFx((ScarLife - s.Age) / 2.5f);
        switch (s.Kind)
        {
            case 0:
                for (int i = 0; i < 6; i++)
                    CrackFx(s.At, RadialFx(i * Tau / 6 + s.At.X), s.Size * (.6f + .4f * Abs(Sin(i * 2.3f + s.At.Z))), i + s.At.X, StoneDark, a * .8f);
                DiscFx(s.At, s.Size * .45f, StoneDark, a * .5f, 10);
                break;
            case 1:
                WireFx(s.At, s.At + s.Dir * s.Size, .09f, StoneDark, a * .8f);
                WireFx(s.At + s.Dir * .1f, s.At + s.Dir * (s.Size - .1f), .025f, Coal, a);
                break;
            case 2: DiscFx(s.At, s.Size, Coal, a * .7f, 14); break;
            case 3: DiscFx(s.At, s.Size, IceSolid, a * .35f, 14); break;
        }
    }

    void SolidTri(W a, W b, W c, Color col, W center)
    {
        W n = (b - a).Cross(c - a);
        if (n.LengthSquared() < 1e-10f) return;
        n = n.Normalized();
        if (n.Dot((a + b + c) / 3 - center) < 0) n = -n;
        void Corner(W p) { W q = p - center; solidBuffer.Add(p, col, new Vector2(q.X, q.Y), new Vector2(q.Z, 0), n); }
        Corner(a); Corner(b); Corner(c);
    }
    void SolidQuad(W a, W b, W c, W d, Color col, W center) { SolidTri(a, b, c, col, center); SolidTri(a, c, d, col, center); }

    static void Frame(W axis, out W x, out W y)
    {
        x = axis.Cross(Abs(axis.Y) > .9f ? W.Right : Sky).Normalized();
        y = axis.Cross(x);
    }

    void Spike(W foot, W tip, float r, Color col, int sides = 5)
    {
        W axis = tip - foot;
        if (r <= .002f || axis.LengthSquared() < 1e-6f) return;
        Frame(axis.Normalized(), out W x, out W y);
        W mid = foot.Lerp(tip, .3f), last = foot + x * r;
        for (int i = 1; i <= sides; i++)
        {
            float a = Tau * i / sides;
            W next = foot + (x * Cos(a) + y * Sin(a)) * r;
            SolidTri(last, next, tip, col, mid);
            SolidTri(last, next, foot, col, mid);
            last = next;
        }
    }

    void Rod(W a, W b, float r, Color col, int sides = 5) => Frustum(a, b - a, r, r, col, sides);

    void Frustum(W foot, W up, float r0, float r1, Color col, int sides = 8)
    {
        if (up.LengthSquared() < 1e-6f || Max(r0, r1) <= .002f) return;
        Frame(up.Normalized(), out W x, out W y);
        W top = foot + up, mid = foot + up * .5f, last = x;
        for (int i = 1; i <= sides; i++)
        {
            float a = Tau * i / sides;
            W next = x * Cos(a) + y * Sin(a);
            SolidQuad(foot + last * r0, foot + next * r0, top + next * r1, top + last * r1, col, mid);
            SolidTri(top, top + last * r1, top + next * r1, col, mid);
            SolidTri(foot, foot + last * r0, foot + next * r0, col, mid);
            last = next;
        }
    }

    // A faceted boulder: two jittered rings and two poles, tumbling with spin.
    void Rock(W c, float r, float seed, Color col, float spin = 0)
    {
        if (r <= .004f) return;
        var turn = new Basis(new W(.74f, .57f, .36f).Normalized(), spin + seed);
        W P(int ring, int i)
        {
            float a = Tau * i / 5 + ring * .63f, j = .78f + .3f * Abs(Sin(seed * 3.7f + (i % 5) * 2.1f + ring * 1.3f));
            return c + turn * (new W(Cos(a) * .85f, ring == 0 ? .45f : -.45f, Sin(a) * .85f) * (r * j));
        }
        // Each face breaks into four, its edges knocked in or out by a fixed amount.
        W Knock(W p, W q)
        {
            W m = (p + q) * .5f, o = turn.Transposed() * (m - c) / r;
            return c + (m - c) * (1.06f + .16f * Sin(o.X * 9.1f + o.Y * 7.3f + o.Z * 11.7f + seed));
        }
        void Chip(W p, W q, W s)
        {
            if (r < .16f) { SolidTri(p, q, s, col, c); return; }
            W pq = Knock(p, q), qs = Knock(q, s), sp = Knock(s, p);
            SolidTri(p, pq, sp, col, c); SolidTri(pq, q, qs, col, c); SolidTri(sp, qs, s, col, c); SolidTri(pq, qs, sp, col, c);
        }
        W north = c + turn * (Sky * r), south = c - turn * (Sky * (r * .9f));
        for (int i = 0; i < 5; i++)
        {
            W a = P(0, i), b = P(0, i + 1), lo = P(1, i), lo2 = P(1, i + 1);
            Chip(north, a, b); Chip(a, b, lo2); Chip(a, lo2, lo); Chip(south, lo, lo2);
        }
    }

    void Slab(W c, W x, W y, W z, Color col)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            SolidQuad(c + x * s - y - z, c + x * s + y - z, c + x * s + y + z, c + x * s - y + z, col, c);
            SolidQuad(c + y * s - x - z, c + y * s + x - z, c + y * s + x + z, c + y * s - x + z, col, c);
            SolidQuad(c + z * s - x - y, c + z * s + x - y, c + z * s + x + y, c + z * s - x + y, col, c);
        }
    }

    // A diamond-section blade, widest a fifth of the way up.
    void BladeSolid(W hilt, W tip, W flat, float width, Color col)
    {
        W axis = tip - hilt;
        if (axis.LengthSquared() < 1e-6f || width <= .002f) return;
        W f = flat - axis * (flat.Dot(axis) / axis.LengthSquared());
        if (f.LengthSquared() < 1e-6f) Frame(axis.Normalized(), out f, out _);
        f = f.Normalized() * width;
        W ridge = axis.Normalized().Cross(f) * .3f, waist = hilt.Lerp(tip, .2f), mid = hilt.Lerp(tip, .35f);
        W[] rim = { waist + f, waist + ridge, waist - f, waist - ridge };
        for (int i = 0; i < 4; i++)
        {
            SolidTri(rim[i], rim[(i + 1) % 4], tip, col, mid);
            SolidTri(rim[i], rim[(i + 1) % 4], hilt, col, mid);
        }
    }

    void Gem(W c, float r, Color col, float spin = 0)
    {
        W lean = (Sky + RadialFx(spin) * .25f).Normalized() * (r * 1.7f);
        Spike(c, c + lean, r, col, 4);
        Spike(c, c - lean, r, col, 4);
    }

    // A thick crescent flying along d.
    void Crescent(W edge, W d, W side, float half, Color col)
    {
        W up = d.Cross(side).Normalized();
        W O(float k) => edge + side * (k * half) - d * (k * k * .45f);
        for (int i = 0; i < 20; i++)
        {
            float k0 = i / 10f - 1, k1 = (i + 1) / 10f - 1, w0 = .42f * (1 - k0 * k0), w1 = .42f * (1 - k1 * k1);
            W a = O(k0), b = O(k1), ai = a - d * w0, bi = b - d * w1;
            W ar = a - d * (w0 * .45f), br = b - d * (w1 * .45f), mid = (ar + br) / 2;
            float t0 = .09f * (1 - k0 * k0), t1 = .09f * (1 - k1 * k1);
            for (int s = -1; s <= 1; s += 2)
            {
                SolidQuad(a, b, br + up * (t1 * s), ar + up * (t0 * s), col, mid);
                SolidQuad(ai, bi, br + up * (t1 * s), ar + up * (t0 * s), col, mid);
            }
        }
    }

    void Debris(W at, float u, int n, float reach, float seed, Color col, float size = .13f)
    {
        if (u <= 0 || u >= 1) return;
        for (int i = 0; i < n; i++)
        {
            float h = .5f + .5f * Sin(i * 4.67f + seed);
            W p = at + RadialFx(i * 2.4f + seed) * (reach * u * (.45f + .55f * h)) + Sky * ((1.2f + 1.6f * h) * 4 * u * (1 - u) * .55f + .08f);
            Rock(p, size * (.7f + .6f * h) * (1 - .5f * u), seed + i, col, u * 9);
        }
    }

    // Slabs of floor thrown up in a ring, leaning outward, sinking at the end.
    void Upheave(W at, float t, float u, int n, float radius, float height, float seed, Color col)
    {
        if (t < 0 || u >= 1) return;
        float rise = ClampFx(t / .09f) * (u > .72f ? (1 - u) / .28f : 1);
        for (int i = 0; i < n; i++)
        {
            W dir = RadialFx(i * Tau / n + seed);
            float h = height * (.65f + .35f * Abs(Sin(i * 2.9f + seed))) * rise;
            // Broken paving, tipped outward, with a splinter behind it.
            if (h < .03f) continue;
            W up = (Sky + dir * (.42f + .3f * Sin(i * 4.1f + seed))).Normalized(), across = dir.Cross(Sky).Rotated(up, .5f * Sin(i * 3.3f + seed));
            Slab(at + dir * radius + up * (h * .38f), across * (.17f + .07f * Sin(i * 5.7f)), up * (h * .55f), across.Cross(up) * .07f, col);
            Rock(at + dir * (radius - .16f) + Sky * (h * .22f), .13f + .06f * Abs(Sin(i * 1.9f)), seed + i, col, i);
        }
    }

    void ArtModelFx(CastFx e, float t, float u, float prep, W live, W d)
    {
        int id = e.Source.ArtId;
        bool land = t >= 0 && !e.Landed;
        if (land) e.Landed = true;
        float fade = 1 - u, seed = e.Start.X * 3.1f + e.Start.Z * 1.7f;
        W side = d.Cross(Sky), src = e.Start + Sky, dst = e.End + Sky, floor = e.End, hand = live + d * .61f + Sky * 1.27f;
        if (t < 0 && e.Source.Kind == 7) Gem(hand + Sky * .3f, .05f + .1f * prep, id is 35 or 40 ? Lava : StarIce, prep * 9);
        switch (id)
        {
            case 0: case 32: // 검기, 달빛 참격
            {
                float v = id == 0 ? ClampFx((t + .115f) / .29f) : ClampFx(t / .3f);
                if (land) { AddScar(e.Start + d * 1.2f, d, 1, 5f); Jolt(.06f); }
                if (v <= 0 || v >= 1) break;
                Crescent(src + d * (.48f + (id == 0 ? 5.92f : 6.2f) * v), d, side, id == 0 ? .8f : 1.3f, id == 0 ? RuneFlash : MoonBlue);
                break;
            }
            case 1: // 발도
                if (land) { AddScar(e.End - side * 1.1f, side, 1, 2.2f); Jolt(.07f); }
                if (t >= -.03f && t < .16f)
                    {
                    BladeSolid(live + Sky * 1.1f - d * .3f, live + Sky * 1.18f + d * 2.7f, side, .16f, Steel);
                    Crescent(dst + d * (.2f + 1.2f * ClampFx(t / .16f)), d, side, 1.1f, AshFlash);
                }
                break;
            case 2: // 파쇄격
                if (land) { AddScar(floor, d, 0, 1.7f); Jolt(.18f); }
                Debris(floor, t < 0 ? 0 : u, 8, 1.8f, seed, StoneMid);
                Upheave(floor, t, u, 6, .55f, .75f, seed, StoneMid);
                break;
            case 3: // 사슬 갈고리
            {
                if (t > .39f) break;
                W hook = hand.Lerp(t < 0 ? dst : Pos(e.Target.Pos, 1), prep * prep);
                if (t > .16f) hook = hook.Lerp(hand, ClampFx((t - .16f) / .23f));
                W run = hook - hand;
                int links = System.Math.Clamp((int)(run.Length() * 3.2f), 1, 18);
                if (run.LengthSquared() < .01f) break;
                W dirc = run.Normalized();
                Frame(dirc, out W cx, out W cy);
                for (int i = 0; i < links; i++)
                {
                    W c = hand + run * ((i + .5f) / links);
                    Slab(c, dirc * .1f, (i % 2 == 0 ? cx : cy) * .055f, (i % 2 == 0 ? cy : cx) * .02f, ChainRust);
                }
                for (int i = 0; i < 3; i++)
                {
                    W barb = dirc * .2f + (cx * Cos(i * Tau / 3) + cy * Sin(i * Tau / 3)) * .28f;
                    Spike(hook, hook + barb, .05f, Steel, 4);
                }
                break;
            }
            case 4: // 폭풍 찌르기
                for (int j = 0; j < 2; j++)
                {
                    float tt = t - j * .12f;
                    if (tt < -.06f || tt > .14f) continue;
                    float ext = ClampFx((tt + .06f) / .07f), len = Min(3.6f, src.DistanceTo(dst) + .4f);
                    W off = side * (j == 0 ? -.14f : .14f);
                    Spike(src + d * .5f + off, src + d * (.5f + len * ext) + off, .17f, Steel, 4);
                }
                if (land) Jolt(.06f);
                break;
            case 5: // 흑철 회오리
                if (t < 0) break;
                for (int i = 0; i < 3; i++)
                {
                    W n = RadialFx(t * 15 + i * Tau / 3);
                    float grow = ClampFx(t / .08f) * ClampFx(fade * 4);
                    BladeSolid(live + Sky * 1.05f + n * .5f, live + Sky * 1.05f + n * (.5f + 1.9f * grow), Sky, .17f, ColdIron);
                }
                if (land) Jolt(.07f);
                break;
            case 6: // 심장 꿰기
                if (t >= 0 && t < .32f) {
                    Spike(dst - d * .4f, dst + d * (2.2f * ClampFx(t / .05f)), .18f * ClampFx(fade * 2.5f), Gore, 4);
                    Debris(floor, t / .32f, 5, 1.2f, seed, Gore, .07f);
                }
                if (land) Jolt(.08f);
                break;
            case 7: // 피의 원반
            {
                W disk = t < 0 ? hand.Lerp(dst, prep) : dst.Lerp(hand, ClampFx(u * 1.36f));
                disk += side * Sin(PI * (t < 0 ? prep : u)) * (t < 0 ? .53f : -.53f);
                if (t >= 0 && u * 1.36f >= 1) break;
                for (int i = 0; i < 4; i++)
                    BladeSolid(disk, disk + RadialFx(i * Tau / 4 + 22 * t) * .62f, Sky, .15f, i % 2 == 0 ? Steel : Gore);
                Frustum(disk - Sky * .04f, Sky * .08f, .16f, .16f, Coal, 6);
                break;
            }
            case 9: // 서리 송곳
                if (land) { AddScar(floor, d, 3, 2f); Jolt(.1f); }
                if (t < 0) break;
                for (int i = 0; i < 8; i++)
                {
                    W n = RadialFx(i * 2.4f + seed);
                    float rise = ClampFx((t - i * .012f) / .09f) * (u > .7f ? (1 - u) / .3f : 1), h = .9f + .9f * Abs(Sin(i * 1.9f));
                    W root = floor + n * (.2f + .19f * i);
                    Spike(root, root + (Sky * h + n * .3f) * rise, .2f, IceSolid, 4);
                }
                break;
            case 10: // 마녀불
                for (int i = 0; i < 3; i++)
                {
                    float go = ClampFx(prep * 1.5f - .15f * i - .2f);
                    if (t >= 0 || go <= 0) continue;
                    W p = hand.Lerp(dst, go) + Sky * (.7f * Sin(PI * go)) + side * ((i - 1) * .5f * Sin(PI * go));
                    Rock(p, .13f, i, Coal, prep * 20);
                    GlowFx(p, .26f, Witch, .8f, .2f);
                }
                if (land) AddScar(floor, d, 2, .8f);
                Debris(floor, t < 0 ? 0 : u, 5, 1f, seed, Coal, .09f);
                break;
            case 11: // 침묵의 종
            {
                float s = ClampFx((prep - .3f) / .4f) * ClampFx(fade * 5);
                if (s <= 0) break;
                float swing = t < 0 ? 0 : Sin(t * 20) * .3f * fade;
                W axis = (Sky + side * swing).Normalized(), top = floor + Sky * (3.3f - .5f * ClampFx(t / .08f));
                Frustum(top, -axis * (.75f * s), .15f * s, .5f * s, Gilt);
                Frustum(top - axis * (.75f * s), -axis * (.14f * s), .5f * s, .64f * s, Gilt);
                Rock(top - axis * (.85f * s) - side * (swing * .5f), .12f * s, 1, ChainRust);
                Rod(top, top + Sky * .5f, .04f * s, ChainRust, 4);
                if (land) Jolt(.12f);
                break;
            }
            case 12: // 가시 장막
                if (t < 0) break;
                for (int i = 0; i < 11; i++)
                {
                    W n = RadialFx(i * Tau / 11 + seed);
                    float rise = ClampFx(t / .09f) * (u > .7f ? (1 - u) / .3f : 1);
                    Spike(live + n * 1.1f, live + n * (1.1f + 1.4f * rise) + Sky * (1.1f * rise * (.7f + .3f * Sin(i * 3f))), .15f, Briar, 4);
                }
                if (land) Jolt(.08f);
                break;
            case 13: // 영혼 수확
            {
                if (t < -.1f || u >= 1) break;
                float a = -1.5f + 3.4f * ClampFx((t + .1f) / .3f), s = ClampFx(fade * 4);
                W arm = side * Cos(a) + d * Sin(a), pivot = dst + Sky * .45f, end = pivot + arm * 2.1f * s, hook = arm.Cross(Sky);
                Rod(pivot - arm * .7f * s, end, .055f, Coal, 4);
                BladeSolid(end, end + (hook * 1.5f - Sky * .45f + arm * .15f) * s, Sky, .26f, Witch);
                if (land) Jolt(.08f);
                break;
            }
            case 14: // 낙인
            {
                float y = t < 0 ? 2.4f * (1 - prep * prep) + .06f : .06f + .5f * ClampFx((t - .12f) / .2f), s = ClampFx(fade * 4);
                Frustum(floor + Sky * y, Sky * .14f, .95f * s, .95f * s, Gore, 6);
                Rod(floor + Sky * (y + .1f), floor + Sky * (y + 2.2f) - d * .6f, .07f * s, Coal, 4);
                if (land) { AddScar(floor, d, 2, .75f); Jolt(.1f); }
                break;
            }
            case 15: // 별의 파편
                for (int i = 0; i < 4; i++)
                {
                    float drop = ClampFx(prep * 1.25f - i * .08f);
                    W p = floor + RadialFx(i * 1.9f + seed) * (.35f + .3f * i);
                    float s = t < 0 ? 1 : ClampFx(fade * 2.5f);
                    Gem(p + Sky * (6.5f * (1 - drop) * (1 - drop) + .3f) - side * (2.2f * (1 - drop)), .24f * s, StarIce, i * 2 + prep * 5);
                }
                if (land) { AddScar(floor, d, 0, 1.3f); Jolt(.14f); }
                Debris(floor, t < 0 ? 0 : u, 6, 1.5f, seed, StarIce, .08f);
                break;
            case 16: // 그림자 걸음
            {
                W to = e.End - live; to.Y = 0;
                if (t < 0 || t > .3f || to.LengthSquared() < .01f) break;
                to = to.Normalized();
                for (int i = -1; i <= 1; i++)
                {
                    W fan = (to + to.Cross(Sky) * (i * .35f)).Normalized();
                    BladeSolid(live + Sky * (1.15f + i * .12f) + fan * .35f, live + Sky * (1.15f + i * .12f) + fan * (.35f + 1.7f * ClampFx(t / .05f)), Sky, .13f, i == 0 ? Steel : GloomFlash);
                }
                Debris(e.Start, t / .3f, 7, 1.3f, seed, Coal, .1f);
                if (land) { AddScar(e.Start, d, 2, .7f); Jolt(.09f); }
                break;
            }
            case 17: // 도약 강타
                if (land) { AddScar(live, d, 0, 2.1f); Jolt(.22f); }
                Debris(live, t < 0 ? 0 : u, 10, 2.4f, seed, StoneMid);
                Upheave(live, t, u, 8, .9f, .9f, seed, StoneMid);
                break;
            case 19: // 사자 발톱
                if (land)
                {
                    for (int i = -1; i <= 1; i++) AddScar(live + side * (i * .4f) + d * .2f, (d + side * (i * .12f)).Normalized(), 1, 2f);
                    Jolt(.16f);
                }
                if (t < 0) break;
                for (int i = -1; i <= 1; i++)
                    for (int k = 0; k < 4; k++)
                    {
                        float rise = ClampFx((t - k * .03f) / .07f) * (u > .7f ? (1 - u) / .3f : 1);
                        W root = live + side * (i * .4f) + d * (.5f + k * .45f);
                        Spike(root, root + (Sky * .5f + d * .25f) * rise, .12f, StoneMid, 4);
                    }
                break;
            case 20: case 26: // 돌진, 용의 발차기
                if (land) { AddScar(e.Start, d, 1, System.Math.Max(.5f, e.Start.DistanceTo(live))); Jolt(.17f); }
                if (t < 0 && prep > .5f)
                {
                    W nose = live + Sky * (id == 20 ? 1f : 1.3f) + d * 1.5f;
                    for (int i = 0; i < 4; i++)
                    {
                        W fin = (Sky * Cos(i * PI / 2 + .8f) + side * Sin(i * PI / 2 + .8f)) * .55f;
                        BladeSolid(nose - d * 1.5f + fin, nose, fin, .16f, id == 20 ? Steel : Lava);
                    }
                }
                if (t >= 0 && t < .2f) Crescent(dst + d * (.3f + 1.5f * t / .2f), d, id == 20 ? side : Sky, 1f, id == 20 ? Steel : Lava);
                Debris(floor, t < 0 ? 0 : u, 9, 2f, seed, StoneMid, .13f);
                Upheave(floor, t, u, 5, .5f, .55f, seed, StoneMid);
                break;
            case 22: // 띄워 베기
            {
                if (land) { AddScar(e.End - d * .9f, d, 1, 1.8f); Jolt(.1f); }
                float v = ClampFx(t / .22f);
                if (t >= 0 && v < 1) Crescent(dst + Sky * (-.7f + 2.8f * v), Sky, side, 1.1f, Steel);
                Debris(floor, t < 0 ? 0 : u, 5, 1f, seed, StoneMid, .08f);
                break;
            }
            case 23: // 환영 베기
                if (land)
                {
                    W x1 = (d + side).Normalized(), x2 = (d - side).Normalized();
                    AddScar(e.End - x1 * 1.2f, x1, 1, 2.4f); AddScar(e.End - x2 * 1.2f, x2, 1, 2.4f);
                    Jolt(.09f);
                }
                if (t >= 0 && t < .2f)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        W cut = (side * s + Sky * .55f).Normalized();
                        BladeSolid(dst - cut * 1.5f, dst + cut * 1.5f, d, .16f, s < 0 ? Steel : MoonFlash);
                    }
                break;
            case 24: // 전투의 함성
                if (land) { AddScar(live, d, 0, 1.6f); Jolt(.14f); }
                Upheave(live, t, u, 9, 1.3f, .6f, seed, StoneMid);
                if (t >= 0)
                    for (int i = 0; i < 7; i++)
                        Rock(live + RadialFx(i * 2.4f + seed) * (1.2f + .1f * i) + Sky * (.2f + 1.7f * u * (.5f + .5f * Abs(Sin(i * 1.3f)))),
                            .1f * ClampFx(fade * 3), i, StoneMid, u * 5);
                break;
            case 25: // 방패 강타
                if (t >= -.06f && t < .26f)
                {
                    W c = live + Sky * 1.1f + d * (.7f + .55f * ClampFx((t + .06f) / .08f));
                    Slab(c, side * .62f, Sky * .8f, d * .06f, Steel);
                    Slab(c, side * .1f, Sky * .8f, d * .09f, Gilt);
                    Slab(c, side * .62f, Sky * .1f, d * .09f, Gilt);
                    Spike(c, c + d * .5f, .22f, Gilt, 6);
                    Debris(floor, ClampFx(t / .26f), 6, 1.4f, seed, StoneMid, .1f);
                }
                if (land) Jolt(.16f);
                break;
            case 27: // 칼날비
                for (int i = 0; i < 5; i++)
                {
                    float go = ClampFx((t + .1f) / .2f - i * .05f);
                    if (go <= 0 || u >= 1) continue;
                    W from = e.Start + Sky * 1.7f, to = e.Start + TurnFx(d, (i - 2) * .3f) * 4.4f + Sky * .05f;
                    W tip = from.Lerp(to, go), back = (from - to).Normalized();
                    BladeSolid(tip + back * 1.1f * ClampFx(fade * 3), tip, side, .12f, Steel);
                }
                break;
            case 28: // 쌍날 투척
                if (t >= 0 || prep < .5f) break;
                for (int i = -1; i <= 1; i += 2)
                {
                    float go = (prep - .5f) * 2, turn = prep * 40 * i;
                    W disc = hand.Lerp(dst, go) + side * (i * 1.1f * Sin(PI * go));
                    for (int k = 0; k < 4; k++)
                        BladeSolid(disc, disc + (side * Cos(turn + k * PI / 2) + d * Sin(turn + k * PI / 2)) * .66f, Sky, .13f, Steel);
                }
                break;
            case 29: // 번개 창
                if (t < 0)
                {
                    if (prep < .55f) break;
                    float go = (prep - .55f) / .45f;
                    W tip = (hand + Sky * .5f).Lerp(dst, go) + Sky * (.6f * Sin(PI * go));
                    W dirc = (d - Sky * (.5f * Cos(PI * go))).Normalized();
                    Rod(tip - dirc * 1.7f, tip - dirc * .35f, .04f, Wood, 4);
                    Spike(tip - dirc * .4f, tip, .09f, Steel, 4);
                    break;
                }
                if (land) { AddScar(floor, d, 2, .9f); Jolt(.13f); }
                {
                    float s = ClampFx(fade * 3);
                    W lean = (Sky * 1.6f - d * .6f) * s;
                    Rod(floor + lean * .2f, floor + lean, .04f, Wood, 4);
                    Spike(floor + lean * .25f, floor - lean * .05f, .09f, Steel, 4);
                }
                break;
            case 31: // 지진 밟기
                if (land) { AddScar(e.Start + d * .6f, d, 1, 4.4f); Jolt(.2f); }
                if (t < 0) break;
                for (int i = 0; i < 9; i++)
                {
                    float rise = ClampFx((t - i * .03f) / .08f) * (u > .75f ? (1 - u) / .25f : 1);
                    W root = e.Start + d * (.9f + i * .48f) + side * (.25f * Sin(i * 1.7f + seed));
                    Spike(root, root + (Sky * (.55f + .4f * Abs(Sin(i * 2.1f + seed))) + side * (.22f * Sin(i * 3f))) * rise, .3f, StoneMid, 4);
                }
                break;
            case 34: // 천벌
            {
                if (t < -.12f) break;
                float drop = ClampFx((t + .12f) / .12f), s = ClampFx(fade * 3.5f);
                W tip = floor + Sky * (7 * (1 - drop) * (1 - drop) - .25f);
                BladeSolid(tip + Sky * 2.9f * s, tip, side, .3f * s, Holy);
                Slab(tip + Sky * 2.9f * s, side * .55f * s, Sky * .07f, d * .09f, Gilt);
                Rod(tip + Sky * 2.9f * s, tip + Sky * 3.6f * s, .06f * s, Gilt, 5);
                if (land) { AddScar(floor, d, 0, 1.5f); Jolt(.18f); }
                Debris(floor, t < 0 ? 0 : u, 6, 1.5f, seed, StoneMid, .09f);
                break;
            }
            case 39: // 전격 고리
                if (t < 0) break;
                for (int i = 0; i < 9; i++)
                    Rock(live + RadialFx(i * Tau / 9 + seed) * (.5f + 3 * Sqrt(u)) + Sky * (.12f + .5f * Sin(PI * u)), .11f * ClampFx(fade * 3), i, StoneMid, u * 8);
                if (land) Jolt(.12f);
                break;
            case 42: // 뼈 창
            {
                if (land) { AddScar(e.Start + d * 1.2f, d, 1, 5.2f); Jolt(.08f); }
                float v = ClampFx(t / .22f);
                W tip = t < 0 ? hand + d * (.9f * prep) : src + d * (.9f + 6f * v);
                float len = t < 0 ? 2.1f * prep : 2.1f;
                if (v >= 1 || len < .1f) break;
                Rod(tip - d * len, tip - d * .5f, .075f, Bone, 5);
                Spike(tip - d * .55f, tip, .15f, Bone, 4);
                Rock(tip - d * len, .13f, 1, Bone);
                Rock(tip - d * (len * .55f), .1f, 2, Bone);
                break;
            }
            case 46: // 순간이동
                if (land) { AddScar(e.Start, d, 2, .8f); Jolt(.12f); }
                Debris(e.Start, t < 0 ? 0 : u, 7, 1.6f, seed, StarIce, .09f);
                break;
        }
    }

    void ZoneModelFx(Battle.ArtZone z, float age, float life, float fade, float born, W at, W d, W side, float clock)
    {
        bool first = markedZones.Add(z);
        switch (z.Id)
        {
            case 33: // 축복 망치
            {
                if (age >= life) break;
                W head = Pos(z.Pos, 1.15f), spin = RadialFx(age * 16), across = spin.Cross(Sky);
                Rod(head - spin * .55f, head + spin * .2f, .04f, Wood, 4);
                Slab(head + spin * .3f, spin * .15f, Sky * .15f, across * .32f, Gilt);
                break;
            }
            case 35: // 운석
            {
                const float Fall = .75f;
                if (age < Fall)
                {
                    float q = age / Fall;
                    W path = Sky * 6.5f + side * 2.6f - d * 2;
                    Rock(at + Sky * .5f + path * (1 - q * (.4f + .6f * q)), .58f, 3, DarkRock, age * 9);
                    markedZones.Remove(z);
                    break;
                }
                if (first) { AddScar(at, d, 2, 2f); AddScar(at, d, 0, 2.4f); Jolt(.32f); }
                Debris(at, (age - Fall) / .6f, 12, 3.2f, at.X, DarkRock, .16f);
                Rock(at + Sky * .12f, .62f * fade, 3, DarkRock, 1);
                for (int i = 0; i < 8; i++)
                    Rock(at + RadialFx(i * Tau / 8 + .3f) * 1.25f + Sky * .08f, (.2f + .08f * Sin(i * 2.3f)) * fade, i, DarkRock);
                break;
            }
            case 36: // 눈보라
                if (first) AddScar(at, d, 3, 2.4f);
                if (age >= life) break;
                for (int i = 0; i < 9; i++)
                {
                    float ph = FracFx(clock * 1.7f + i * .37f);
                    W p = at + RadialFx(i * 2.4f) * (.35f + .22f * i);
                    if (ph < .75f)
                    {
                        float y = 3.6f * (1 - ph / .75f);
                        Spike(p + Sky * (y + .65f) - side * (y * .3f), p + Sky * y - side * (y * .3f), .1f, IceSolid, 4);
                    }
                    else Spike(p, p + Sky * (.55f * (1 - (ph - .75f) / .25f)), .11f, IceSolid, 4);
                }
                break;
            case 37: // 얼음 구슬
            {
                W c = Pos(z.Pos, 1.05f);
                if (age >= life) { Debris(c - Sky * .9f, (age - life) / Battle.ArtZone.Linger, 9, 1.8f, c.X, IceSolid, .11f); break; }
                Rock(c, .44f * born, 2, IceSolid, clock * 4);
                for (int i = 0; i < 4; i++)
                    Gem(c + RadialFx(clock * 6 + i * Tau / 4) * .75f + Sky * (.15f * Sin(clock * 5 + i)), .09f, IceSolid, clock * 3 + i);
                break;
            }
            case 38: // 불의 벽
                if (first) AddScar(at - side * 2.6f, side, 1, 5.2f);
                for (int i = -5; i <= 5; i++)
                {
                    W p = at + side * (i * .5f);
                    Rock(p + Sky * .07f, .17f * born * fade, i + 7, Coal);
                    Spike(p + d * .12f, p + d * .12f + Sky * (.45f * born * fade), .08f, Coal, 4);
                }
                break;
            case 40: // 불뱀
            {
                float up = born * fade;
                W aim = Pos(z.Aim, 1);
                for (int i = 0; i < 3; i++)
                {
                    W root = at + RadialFx(i * Tau / 3 + .5f) * .5f;
                    W look = aim - root - Sky * 1.5f;
                    look = look.LengthSquared() < .01f ? d : look.Normalized();
                    W prev = root;
                    for (int k = 1; k <= 5; k++)
                    {
                        float s = k / 5f;
                        W p = root + Sky * (1.6f * s * up) + RadialFx(clock * 3.2f + i * 2.1f + s * 2.5f) * (.2f * s) + look * (.25f * s * s);
                        Frustum(prev, p - prev, (.16f - .07f * (s - .2f)) * up, (.16f - .07f * s) * up, k % 2 == 0 ? ScaleTone : Coal, 5);
                        prev = p;
                    }
                    Rock(prev + look * .12f, .17f * up, i, ScaleTone);
                    W jaw = look.Cross(Sky) * .07f;
                    Spike(prev + look * .1f + Sky * .05f, prev + look * .5f * up + Sky * .09f, .07f * up, ScaleTone, 4);
                    Spike(prev + look * .1f - Sky * .07f, prev + look * .45f * up - Sky * .12f, .06f * up, Coal, 4);
                    Rock(prev + jaw + Sky * .1f, .035f * up, 1, Ember);
                    Rock(prev - jaw + Sky * .1f, .035f * up, 2, Ember);
                }
                Rock(at + Sky * .05f, .3f * up, 5, DarkRock);
                break;
            }
            case 44: // 독 고리
                for (int i = 0; i < 7; i++)
                {
                    W p = at + RadialFx(i * Tau / 7 + .3f) * (.9f + .55f * (i % 2));
                    float s = (.15f + .04f * Sin(clock * 5 + i)) * fade * born;
                    Rock(p + Sky * s * .6f, s, i, Spore);
                    Spike(p, p + Sky * (s * 2.4f), s * .35f, Venom, 4);
                }
                break;
            case 45: // 회오리바람
            {
                W c = Pos(z.Pos, 0);
                for (int i = 0; i < 8; i++)
                {
                    float h = .25f + i * .36f;
                    Rock(c + RadialFx(clock * 9 + i * .9f) * (.28f + h * .3f) + Sky * h, .1f * fade, i, i % 3 == 0 ? Wood : StoneMid, clock * 8);
                }
                break;
            }
            case 47: // 화산
            {
                if (first) { AddScar(at, d, 2, 1.7f); AddScar(at, d, 0, 2f); Jolt(.16f); }
                float s = born * fade;
                Frustum(at, Sky * (.75f * s), 1.5f * s, .5f * s, DarkRock, 9);
                Frustum(at + Sky * (.75f * s), Sky * .02f, .5f * s, .32f * s, Lava, 9);
                if (age >= life) break;
                for (int i = 0; i < 6; i++)
                {
                    float ph = FracFx(clock * 1.3f + i * .17f);
                    W p = at + Sky * .7f + RadialFx(i * 2.4f) * (2.3f * ph) + Sky * (5.5f * ph * (1 - ph));
                    Rock(p, .13f, i, Coal, clock * 9);
                    GlowFx(p, .22f, Lava, .8f, .2f);
                }
                break;
            }
        }
    }

    void FlowModelFx(Fighter f, W foot, float clock)
    {
        if (f.Cage > 0)
        {
            float rise = ClampFx((1.8f - f.Cage) / .14f) * ClampFx(f.Cage / .2f);
            for (int i = 0; i < 8; i++)
            {
                W n = RadialFx(i * Tau / 8);
                W root = foot + n * .85f, mid = root + Sky * (1.25f * rise) + n * .14f, tip = foot + n * .3f + Sky * (2.05f * rise);
                Rod(root, mid, .075f, Bone, 4);
                Rock(mid, .095f * rise, i, Bone);
                Spike(mid, tip, .07f, Bone, 4);
            }
        }
        if (f.ArtFlow <= 0) return;
        W chest = foot + Sky * 1.1f, to = FlatFx(f.ArtDir);
        switch (f.ArtId)
        {
            case 18: // 칼날 폭풍
                for (int i = 0; i < 4; i++)
                {
                    W n = RadialFx(clock * 16 + i * Tau / 4);
                    BladeSolid(chest + n * .6f, chest + n * 2.3f, Sky, .17f, Steel);
                }
                break;
            case 21: // 열의
            {
                W tp = Pos(f.Target.Pos, 1.1f), fwd = tp - chest; fwd.Y = 0;
                if (fwd.LengthSquared() < .01f) break;
                fwd = fwd.Normalized();
                int beat = (int)(clock / .15f);
                if (FracFx(clock / .15f) > .6f) break;
                W cut = (fwd.Cross(Sky) * (beat % 2 == 0 ? 1 : -1) + Sky * (.4f + .5f * Sin(beat * 2.1f))).Normalized();
                BladeSolid(tp - cut * 1.5f, tp + cut * 1.5f, fwd, .15f, beat % 2 == 0 ? Steel : AshFlash);
                break;
            }
            case 30: // 연속 찌르기
            {
                W fwd = Pos(f.Target.Pos, 1.1f) - chest; fwd.Y = 0;
                if (fwd.LengthSquared() < .01f) break;
                fwd = fwd.Normalized();
                W tip = chest + fwd * (1.1f + 1.7f * Abs(Sin(clock * 21)));
                Rod(chest - fwd * .7f, tip - fwd * .5f, .05f, Wood, 4);
                Spike(tip - fwd * .6f, tip, .14f, Steel, 4);
                break;
            }
            case 41: // 혜성 광선
            {
                W origin = chest + to * .9f, across = to.Cross(Sky);
                for (int i = 0; i < 4; i++)
                {
                    float a = clock * 7 + i * Tau / 4;
                    Gem(origin + (Sky * Cos(a) + across * Sin(a)) * .6f, .1f, StarIce, a);
                }
                break;
            }
        }
    }
}

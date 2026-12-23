using System;

// Who wears which face, hair and beard. Appearance only: nothing here touches rules or saves.
public enum HairCut { None, Sweep, Waves, Hime, Veil, Bob, Pixie, Pony, Twins, TopBun, LowBun, Crown, SideBraid, SideShave, Crest, Curls, Mane,
    Cornrows, Slick, SlickLong, Undercut, Quiff, Curtain, LongPart, HalfUp, Veiled, Mohawk, Crop, Buzz, Receding, TopKnot, WarBraid, Shaggy, Dreads, Tuft }
public enum BeardCut { None, Full, Dwarf, Braided, Goatee, Chops, Horseshoe, Forked, Boxed, VanDyke, Wild, Tuft, Walrus }
public enum FaceMark { None, Tears, Mask, Claws, Brow, Smear, Dots, Crescents, Stripes }

/// <summary>The cut of the eyes. Along the eye, -1 is the inner corner and +1 the outer one; offsets are metres.</summary>
public sealed record EyeCut
{
    // Size, slant, spacing. Hood folds a heavy lid over the top; Frown pulls the upper lid down towards the nose.
    public float W=1,H=1,Tilt,X,Hood,Frown;
    // Upper lid: where it peaks and how boxy it is. Lower lid: depth (below 0 it bows upwards) and where it hangs lowest.
    public float Peak=-.05f,Point=2.6f,Low=1,LowPeak;
    // Corners pulled down at the nose and at the temple.
    public float InnerDip,OuterDip;
    // Iris size and height, slit pupils; lash weight, flick length and direction; fold above the lid; pad under the eye.
    public float Iris=1,Look,Lash=1,Flick=1,Wing=1,Crease=1,Bag; public bool Slit,Lashes;

    public static readonly EyeCut Almond=new(),
        Doe=new(){W=1.03f,H=1.24f,Tilt=-.0006f,Peak=0,Point=2.2f,Low=1.25f,Iris=1.17f,Lash=1.25f,Crease=1.15f,Lashes=true},
        Cat=new(){W=1.07f,H=1.0f,Tilt=.0044f,Peak=.34f,Point=2.1f,Low=.80f,LowPeak=.10f,InnerDip=.0022f,Lash=1.35f,Flick=1.7f,Wing=1.2f},
        Fox=new(){W=1.17f,H=.70f,Tilt=.0060f,Peak=.42f,Point=1.8f,Low=.50f,InnerDip=.0034f,Iris=.94f,Lash=1.25f,Flick=1.9f,Wing=1.3f,Crease=.8f},
        Puppy=new(){W=1.09f,H=1.08f,Tilt=-.0066f,Peak=-.28f,Point=2.3f,Low=1.25f,LowPeak=.38f,OuterDip=.0024f,Iris=1.08f,Flick=.8f,Wing=-.5f,Bag=.4f},
        Phoenix=new(){W=1.17f,H=.76f,Tilt=.0028f,Peak=.16f,Point=2.0f,Low=.66f,InnerDip=.0030f,Hood=.25f,Flick=1.5f,Wing=.8f,Crease=0},
        Sleepy=new(){W=1.10f,H=.90f,Tilt=.0006f,Hood=.9f,Point=4.4f,Low=1.0f,Look=-.0008f,Lash=1.45f,Flick=1.3f,Crease=1.7f},
        Glare=new(){W=1.02f,H=.98f,Tilt=.0010f,Frown=.0090f,Peak=.10f,Point=3.0f,Low=1.10f,Iris=.76f,Look=.0022f,Lash=1.1f,Crease=.5f},
        Crescent=new(){W=1.12f,H=.98f,Tilt=-.0016f,Peak=0,Point=2.0f,Low=-.34f,Iris=1.05f,Look=.0030f,Lash=1.3f,Wing=.4f,Bag=1},
        Owl=new(){W=1.0f,H=1.22f,Tilt=-.0010f,Peak=-.05f,Point=2.6f,Low=1.40f,Iris=.92f,Look=-.0006f,Lash=.8f,Flick=.6f,Crease=1.3f},
        Hawk=new(){W=1.0f,H=.80f,Tilt=.0014f,Hood=.5f,Frown=.0070f,Peak=.12f,Point=3.4f,Low=.70f,Iris=.92f,Crease=0},
        Snake=new(){W=1.13f,H=.66f,Tilt=.0036f,Frown=.0040f,Peak=.22f,Point=2.1f,Low=.42f,InnerDip=.0024f,Iris=1.04f,Slit=true,Lash=1.5f,Flick=2.0f,Crease=.7f},
        Beast=new(){W=1.08f,H=.94f,Tilt=.0058f,Frown=.0070f,Peak=.30f,Point=2.2f,Low=.80f,InnerDip=.0044f,Iris=1.14f,Slit=true,Lash=1.4f,Flick=1.2f,Crease=.4f},
        Tired=new(){W=1.0f,H=.88f,Tilt=-.0052f,Hood=.7f,Point=3.0f,Peak=-.20f,Low=1.10f,OuterDip=.0026f,Iris=.92f,Lash=.8f,Flick=.4f,Wing=-.4f,Crease=.5f,Bag=1},
        Button=new(){W=.78f,H=.90f,Tilt=0,X=-.0010f,Peak=0,Point=2.3f,Low=1.10f,Iris=.92f,Flick=.7f,Crease=.6f},
        Squint=new(){W=1.12f,H=.50f,Tilt=.0008f,Peak=.05f,Point=2.0f,Low=.12f,InnerDip=.0014f,Iris=.95f,Look=.0010f,Crease=0,Bag=.8f};
}

/// <summary>The shape of the head: what the outline shows before eyes, nose and hair.</summary>
public sealed record HeadCut
{
    // Length below the eyes, overall width, width of the forehead.
    public float Len=1,Broad=1,Fore=1;
    // Jaw width and how low its corners sit; chin width, length (negative is longer) and how far it juts.
    public float Jaw=1,Angle,ChinW=1,ChinL,ChinOut;
    // Cheekbones, the hollow beneath them, and fullness of the cheek.
    public float Cheek=1,Hollow,Full;

    public static readonly HeadCut Oval=new(),
        Round=new(){Len=.90f,Broad=1.08f,Jaw=1.08f,ChinW=1.05f,ChinL=.004f,Cheek=.8f,Full=1},
        Long=new(){Len=1.09f,Broad=.95f,Fore=.98f,Jaw=1.02f,ChinW=1.0f,Cheek=1.05f},
        Square=new(){Len=1.01f,Broad=1.04f,Fore=.99f,Jaw=1.20f,Angle=.016f,ChinW=1.65f,ChinOut=.002f,Cheek=1.05f},
        Heart=new(){Len=.97f,Broad=1.03f,Fore=1.06f,Jaw=.86f,Angle=-.004f,ChinW=.74f,Cheek=1.15f,Full=.25f},
        Diamond=new(){Len=1.02f,Broad=1.0f,Fore=.93f,Jaw=.88f,ChinW=.78f,Cheek=1.85f},
        Pear=new(){Len=.98f,Broad=1.04f,Fore=.94f,Jaw=1.18f,Angle=.010f,ChinW=1.45f,Cheek=.9f,Full=.8f},
        Child=new(){Len=.90f,Broad=1.04f,Fore=1.04f,Jaw=.93f,ChinW=.74f,ChinL=.003f,Cheek=.8f,Full=.75f},
        Block=new(){Len=.99f,Broad=1.05f,Fore=.95f,Jaw=1.21f,Angle=.020f,ChinW=1.65f,ChinOut=.008f,Cheek=1.25f},
        Lantern=new(){Len=1.06f,Broad=.97f,Jaw=1.03f,Angle=.006f,ChinW=1.45f,ChinL=-.006f,ChinOut=.013f,Cheek=1.2f},
        Blade=new(){Len=1.06f,Broad=.96f,Fore=1.02f,Jaw=.90f,ChinW=.74f,ChinL=-.004f,ChinOut=.004f,Cheek=1.35f,Hollow=.12f},
        Bony=new(){Len=1.04f,Broad=.98f,Fore=1.03f,Jaw=.93f,ChinW=.82f,Cheek=1.7f,Hollow=1},
        Stout=new(){Len=.90f,Broad=1.14f,Fore=.97f,Jaw=1.17f,Angle=.006f,ChinW=1.35f,Cheek=1.45f,Full=.6f};
}

/// <summary>Measures of one human face. Multipliers rest at 1, offsets (metres) at 0.</summary>
public sealed record FaceCut
{
    public HeadCut Head=HeadCut.Oval; public float Ridge;   // how far the brow juts
    public EyeCut Eyes=EyeCut.Almond;
    // Brows: height, arch, inner-to-outer rise, thickness; Reach lets elven brows sweep past the temple.
    public float BrowY,Arch=1,Slope,BrowT=1,Reach;
    // Nose: length, projection, width, bridge height and width; Hump bows it, Snub lifts the tip.
    public float NoseL,NoseOut,NoseW=1,Bridge,BridgeW=1,Hump,Snub;
    // Mouth: width, lips, height, corners.
    public float MouthW=1,Upper=1,Lower=1,MouthY,Smile,Muzzle;
    // Paint.
    public uint Lips,Shadow,MarkHex; public float LipK=1,ShadowK,Age,Stubble,Freckles; public FaceMark Mark; public int Scar; public bool Ring;
}

public sealed record HeadArt(FaceCut Face,HairCut Hair,BeardCut Beard=BeardCut.None);

public static class HeroFaces
{
    // ---- women --------------------------------------------------------------
    static readonly FaceCut Soft=new(){Upper=1.05f,Lower=1.08f,Smile=.0006f},
        Sharp=new(){BrowY=-.0035f,Arch=.7f,Slope=.20f,BrowT=.80f,Reach=1,NoseL=-.0030f,Bridge=.003f,BridgeW=.85f,NoseW=.88f,MouthW=.92f,Upper=1.10f,Lower=1.05f,Smile=-.0010f,Lips=0x7a3040,ShadowK=.55f,Shadow=0x5a3a78},
        Noble=new(){BrowY=.0025f,Arch=1.5f,BrowT=.78f,Reach=.55f,NoseL=-.0036f,NoseOut=.0030f,Bridge=.0052f,BridgeW=.90f,NoseW=.86f,MouthW=.90f,Upper=.82f,Lower=.92f,Lips=0xb05c62},
        Fierce=new(){BrowY=-.0070f,Arch=.55f,Slope=.22f,BrowT=1.45f,NoseL=-.0012f,NoseOut=.0020f,Bridge=.004f,BridgeW=1.25f,NoseW=1.18f,MouthW=1.14f,Upper=.92f,Lower=1.02f,Smile=-.0012f,Lips=0x94504c},
        Cute=new(){BrowY=.0045f,Arch=1.15f,BrowT=.85f,NoseL=.0050f,NoseOut=-.0020f,NoseW=.84f,Snub=1,Bridge=-.003f,MouthW=.80f,Upper=1.0f,Lower=1.10f,Smile=.0030f,Lips=0xc06a6a},
        Sultry=new(){Arch=1.7f,Slope=.08f,BrowT=.85f,NoseL=-.0010f,NoseW=.94f,Bridge=.002f,MouthW=1.04f,Upper=1.38f,Lower=1.42f,Smile=.0008f,Lips=0x8c1f3c,LipK=1.4f,ShadowK=.85f,Shadow=0x6a2a70},
        Warm=new(){Arch=1.2f,BrowT=1.25f,NoseL=-.0004f,NoseOut=.0010f,NoseW=1.42f,Bridge=-.0045f,BridgeW=1.20f,MouthW=1.12f,Upper=1.45f,Lower=1.40f,Lips=0x7c3a3a},
        Foxy=new(){Arch=.6f,Slope=.26f,BrowY=.0005f,BrowT=.72f,NoseL=-.0004f,NoseW=.80f,Bridge=.001f,BridgeW=.85f,Snub=.4f,MouthW=1.0f,Upper=.85f,Lower=.95f,Smile=.0050f,Lips=0xb04a3c,ShadowK=.75f,Shadow=0xb0402c},
        Witch=new(){BrowY=.0020f,Arch=2.0f,Slope=.10f,BrowT=.66f,NoseL=-.0064f,NoseOut=.0060f,Bridge=.006f,Hump=1,NoseW=.95f,MouthW=1.05f,Upper=.62f,Lower=.72f,Smile=-.0016f,Lips=0x3c2a4a,LipK=1.4f,ShadowK=1,Shadow=0x2f4a34,Age=.25f},
        Orcish=new(){Ridge=.004f,BrowY=-.0080f,Arch=.7f,Slope=.30f,BrowT=.95f,NoseL=.0036f,NoseOut=.0012f,NoseW=1.72f,Bridge=-.004f,BridgeW=1.6f,Snub=.9f,MouthW=1.28f,Upper=.80f,Lower=1.30f,MouthY=-.0010f,Smile=-.0034f,Muzzle=.7f,Lips=0x7a5a48,Ring=true},
        Stout=new(){BrowY=-.0010f,Arch=1.1f,BrowT=1.55f,NoseL=.0012f,NoseOut=.0040f,NoseW=1.42f,Snub=.7f,Bridge=-.002f,MouthW=1.08f,Upper=1.05f,Lower=1.15f,Smile=.0024f,Lips=0xb05a50,Freckles=.7f};
    // ---- men ----------------------------------------------------------------
    static readonly FaceCut Hero=new(){Bridge=.001f,Smile=.0004f},
        Elven=new(){BrowY=.0010f,Arch=.8f,Slope=.20f,BrowT=.74f,Reach=1.15f,NoseL=-.0052f,NoseOut=.0012f,NoseW=.78f,Bridge=.0050f,BridgeW=.76f,MouthW=.90f,Upper=.90f,Lower=.95f},
        Brute=new(){Ridge=.006f,BrowY=-.0062f,Arch=.5f,Slope=.22f,BrowT=1.50f,NoseL=.0006f,NoseW=1.50f,BridgeW=1.55f,Hump=.6f,MouthW=1.16f,Upper=.80f,Lower=1.10f,Smile=-.0016f,Age=.5f,Stubble=.7f},
        Hawk=new(){BrowY=-.0036f,Arch=1.0f,Slope=.16f,BrowT=1.30f,NoseL=-.0072f,NoseOut=.0085f,NoseW=1.0f,Bridge=.0100f,BridgeW=.95f,Hump=1.5f,MouthW=.94f,Upper=.70f,Lower=.95f,Age=.35f},
        Broadnose=new(){BrowY=-.0024f,Arch=.8f,Slope=.14f,BrowT=1.20f,NoseL=-.0004f,NoseOut=.0004f,NoseW=1.62f,Bridge=-.0045f,BridgeW=1.35f,MouthW=1.10f,Upper=1.65f,Lower=1.55f,Lips=0x7a4a44,Age=.25f},
        Veteran=new(){Ridge=.003f,BrowY=-.0032f,Arch=.8f,Slope=.12f,BrowT=1.35f,NoseL=-.0036f,NoseOut=.0040f,NoseW=1.18f,Bridge=.004f,Hump=.9f,MouthW=1.02f,Upper=.65f,Lower=.80f,Smile=-.0020f,Age=1,Scar=1},
        Ronin=new(){BrowY=.0004f,Arch=.7f,Slope=.17f,BrowT=1.02f,NoseL=-.0016f,NoseOut=-.0022f,NoseW=1.06f,Bridge=-.0050f,BridgeW=1.05f,MouthW=.94f,Upper=.95f,Lower=1.0f},
        Vampire=new(){BrowY=.0020f,Arch=1.5f,Slope=.24f,BrowT=.80f,NoseL=-.0064f,NoseOut=.0036f,NoseW=.82f,Bridge=.0070f,BridgeW=.80f,Hump=.4f,MouthW=.98f,Upper=.70f,Lower=.95f,Smile=.0018f,Lips=0x7a3038,ShadowK=.7f,Shadow=0x5a3448},
        Dwarven=new(){Ridge=.004f,BrowY=-.0040f,Arch=1.2f,Slope=.10f,BrowT=1.80f,NoseL=-.0010f,NoseOut=.0090f,NoseW=1.75f,BridgeW=1.4f,Hump=.5f,MouthW=1.0f,Age=.6f},
        Halfling=new(){BrowY=.0060f,Arch=1.6f,Slope=-.04f,BrowT=1.0f,NoseL=.0046f,NoseOut=.0030f,NoseW=1.18f,Snub=1.2f,Bridge=-.004f,MouthW=1.16f,Upper=.9f,Lower=1.0f,Smile=.0050f,Freckles=1},
        Feral=new(){Ridge=.004f,BrowY=-.0036f,Arch=.6f,Slope=.32f,BrowT=1.40f,NoseL=.0010f,NoseOut=.0016f,NoseW=1.40f,Bridge=.0005f,BridgeW=1.75f,MouthW=1.18f,Upper=.75f,Lower=.95f,Muzzle=.4f,Smile=-.0012f},
        Rogue=new(){BrowY=.0002f,Arch=1.2f,Slope=.12f,BrowT=1.0f,NoseL=-.0030f,NoseOut=.0046f,NoseW=.98f,Bridge=.003f,Hump=.8f,MouthW=1.08f,Upper=.80f,Lower=.95f,Smile=.0034f,Stubble=.6f,Scar=3},
        Gaunt=new(){Ridge=.005f,BrowY=-.0020f,Arch=.8f,Slope=.10f,BrowT=.55f,NoseL=-.0030f,NoseOut=-.0040f,NoseW=.95f,Bridge=.002f,Hump=.8f,MouthW=1.18f,Upper=.5f,Lower=.6f,Smile=-.0020f,Age=.8f},
        Angel=new(){BrowY=.0002f,Arch=.9f,Slope=.12f,BrowT=1.0f,NoseL=-.0034f,NoseOut=.0010f,NoseW=.85f,Bridge=.0045f,BridgeW=.90f,MouthW=.96f,Upper=1.05f,Lower=1.10f};

    // Goblins, orcs and trolls keep their own skulls and borrow only some measures.
    static readonly FaceCut Sly=new(){NoseOut=.008f,NoseL=-.004f,NoseW=.85f,Head=new(){ChinL=-.004f,ChinOut=.010f,ChinW=.85f,Jaw=.94f}},
        Runt=new(){NoseOut=-.007f,NoseW=.80f,Snub=1,Eyes=new(){H=1.6f},BrowT=.55f,BrowY=.004f,Slope=.35f,Head=new(){Jaw=.90f,ChinW=.75f,ChinL=.004f,Broad=.98f}},
        Hob=new(){NoseOut=-.004f,NoseW=1.25f,Snub=1,Eyes=new(){H=.8f},BrowT=1.5f,Head=new(){Jaw=1.20f,ChinW=1.7f,ChinOut=.006f,ChinL=.002f,Broad=1.05f}},
        Imp=new(){NoseOut=.003f,NoseL=-.007f,NoseW=.66f,BrowT=.8f,Head=new(){ChinL=-.007f,ChinOut=.016f,ChinW=.62f,Jaw=.82f}},
        Shag=new(){NoseOut=-.006f,NoseW=1.45f,Snub=1,BrowT=2.0f,Eyes=new(){H=.7f},Head=new(){Jaw=1.12f,ChinW=1.3f,Broad=1.07f}},
        Orcman=new(){BrowT=1.1f},
        Warlord=new(){NoseW=1.12f,Ridge=.004f,BrowT=1.4f,MouthW=1.22f,Head=new(){Jaw=1.08f,ChinW=1.1f,Broad=1.04f}},
        Trollish=new(){NoseOut=.012f,NoseL=-.006f,NoseW=.86f,BrowT=1.1f,MouthW=1.35f,Head=new(){Jaw=.90f,ChinW=.80f,ChinL=-.005f,Broad=.94f}},
        Ogre=new(){NoseOut=-.010f,NoseL=.006f,NoseW=1.35f,BrowT=.8f,BrowY=.004f,MouthW=.55f,Head=new(){Jaw=1.10f,ChinW=1.12f,Broad=1.06f}};

    // ---- the lottery ----------------------------------------------------------
    internal static FaceCut Plain(bool fem)=>fem?Soft:Hero;
    static float Mixed(float a,float b,float t)=>a+(b-a)*t;
    /// <summary>Face `i` of one bank (HeroMix.cs): nose, mouth and brows each borrowed from two presets, on a skull
    /// and with eyes dealt in turn so that every shape is used. The same number always gives the same face.</summary>
    internal static FaceCut Roll(string race,int i)
    {
        var r=new Random(7919*i+race[0]*104729); T Of<T>(params T[] a)=>a[r.Next(a.Length)]; float In(float a,float b)=>a+(b-a)*r.NextSingle(); bool Chance(int percent)=>r.Next(100)<percent; T Turn<T>(int step,params T[] a)=>a[(i*step+race[0])%a.Length];
        if(race is "g" or "o" or "t")
        {
            bool goblin=race=="g"; var one=goblin?Of(Sly,Runt,Hob,Imp,Shag):Of(Orcman,Warlord,Trollish,Ogre); var two=goblin?Of(Sly,Runt,Hob,Imp,Shag):Of(Orcman,Warlord,Trollish,Ogre);
            return one with{NoseOut=Mixed(one.NoseOut,two.NoseOut,.4f),NoseW=one.NoseW*In(.9f,1.12f),BrowT=two.BrowT,BrowY=two.BrowY,MouthW=two.MouthW,Eyes=two.Eyes,
                Head=new(){Broad=In(.96f,1.06f),Jaw=In(.93f,1.12f),ChinW=In(.75f,1.45f),ChinL=In(-.004f,.002f),ChinOut=In(0,.008f)}};
        }
        bool fem=race is "w" or "b" or "x" or "q";
        FaceCut[] from=race switch{"x"=>new[]{Sharp,Noble,Soft,Foxy,Cute,Sultry},"y"=>new[]{Elven,Angel,Vampire,Rogue,Hawk},"q"=>new[]{Orcish,Fierce,Stout,Warm},"h"=>new[]{Brute,Feral,Broadnose,Veteran},"z"=>new[]{Gaunt},
            _=>fem?new[]{Soft,Sharp,Noble,Fierce,Cute,Sultry,Warm,Foxy,Witch,Stout}:new[]{Hero,Brute,Hawk,Broadnose,Veteran,Ronin,Vampire,Dwarven,Halfling,Feral,Rogue,Angel}};
        FaceCut n=Turn(3,from),n2=Of(from),l=Of(from),l2=Of(from),b=Of(from),b2=Of(from); float t=In(0,.45f),u=In(0,.45f),v=In(0,.45f);
        HeadCut head=race switch{"x"=>Turn(2,HeadCut.Oval,HeadCut.Long,HeadCut.Heart,HeadCut.Diamond,HeadCut.Blade),"y"=>Turn(2,HeadCut.Long,HeadCut.Blade,HeadCut.Diamond,HeadCut.Oval,HeadCut.Heart),"q"=>Turn(1,HeadCut.Square,HeadCut.Block,HeadCut.Pear,HeadCut.Oval),"h"=>Turn(1,HeadCut.Block,HeadCut.Square,HeadCut.Pear,HeadCut.Stout,HeadCut.Lantern),
            "z"=>Turn(1,HeadCut.Bony,HeadCut.Blade),_=>fem?Turn(2,HeadCut.Oval,HeadCut.Round,HeadCut.Heart,HeadCut.Long,HeadCut.Diamond,HeadCut.Child,HeadCut.Square,HeadCut.Pear,HeadCut.Blade)
                :Turn(5,HeadCut.Oval,HeadCut.Square,HeadCut.Long,HeadCut.Block,HeadCut.Diamond,HeadCut.Round,HeadCut.Lantern,HeadCut.Blade,HeadCut.Pear,HeadCut.Stout,HeadCut.Bony,HeadCut.Heart)};
        bool beast=race is "b" or "c"; EyeCut[] cuts=race=="z"?new[]{EyeCut.Owl,EyeCut.Tired}:beast?new[]{EyeCut.Cat,EyeCut.Doe,EyeCut.Beast,EyeCut.Fox,EyeCut.Puppy,EyeCut.Snake,EyeCut.Phoenix,EyeCut.Sleepy,EyeCut.Crescent,EyeCut.Glare,EyeCut.Button}
            :fem?new[]{EyeCut.Almond,EyeCut.Doe,EyeCut.Cat,EyeCut.Fox,EyeCut.Puppy,EyeCut.Phoenix,EyeCut.Sleepy,EyeCut.Glare,EyeCut.Crescent,EyeCut.Snake,EyeCut.Beast,EyeCut.Button,EyeCut.Squint}
            :new[]{EyeCut.Almond,EyeCut.Hawk,EyeCut.Cat,EyeCut.Tired,EyeCut.Phoenix,EyeCut.Doe,EyeCut.Glare,EyeCut.Fox,EyeCut.Sleepy,EyeCut.Crescent,EyeCut.Snake,EyeCut.Button,EyeCut.Puppy,EyeCut.Beast,EyeCut.Squint,EyeCut.Owl};
        var eye=Turn(race is "x" or "y"?5:1,cuts); eye=eye with{W=eye.W*In(.96f,1.04f),H=eye.H*In(.95f,1.05f),Tilt=eye.Tilt+In(-.001f,.001f),Slit=beast && (eye.Slit || Chance(20))};
        bool marked=Chance(race is "q" or "b"?22:13);
        return new()
        {
            Head=head,Eyes=eye,Ridge=b.Ridge,BrowY=Mixed(b.BrowY,b2.BrowY,v),Arch=Mixed(b.Arch,b2.Arch,v),Slope=Mixed(b.Slope,b2.Slope,v),BrowT=Mixed(b.BrowT,b2.BrowT,v)*In(.9f,1.12f),Reach=race is "x" or "y"?In(.45f,1.15f):0,
            NoseL=Mixed(n.NoseL,n2.NoseL,t),NoseOut=Mixed(n.NoseOut,n2.NoseOut,t),NoseW=Mixed(n.NoseW,n2.NoseW,t),Bridge=Mixed(n.Bridge,n2.Bridge,t),BridgeW=Mixed(n.BridgeW,n2.BridgeW,t),Hump=n.Hump,Snub=n.Snub,
            MouthW=Mixed(l.MouthW,l2.MouthW,u),Upper=Mixed(l.Upper,l2.Upper,u),Lower=Mixed(l.Lower,l2.Lower,u),Smile=Mixed(l.Smile,l2.Smile,u),Muzzle=race is "q" or "h"?l.Muzzle:0,
            Lips=fem?Of(0u,0u,0xb05c62u,0x9a4a58u,0xa8505au,0x8c1f3cu,0xb04a3cu,0x7a3040u,0xa0464eu,0x7c3a3au):0,LipK=fem?In(1,1.4f):1,Shadow=Of(0x5a3a78u,0x6a2a70u,0xb0402cu,0x4a6a88u,0x3a2a4au,0x7a4a3au),ShadowK=fem && Chance(45)?In(.4f,.9f):0,
            Age=!fem && Chance(35)?In(.25f,1):0,Stubble=!fem && Chance(45)?In(.4f,.8f):0,Freckles=Chance(fem?22:12)?In(.5f,1):0,Scar=Chance(fem?8:20)?1+r.Next(3):0,Ring=Chance(6),
            Mark=marked?Of(FaceMark.Tears,FaceMark.Claws,FaceMark.Brow,FaceMark.Smear,FaceMark.Dots,FaceMark.Crescents,FaceMark.Stripes,FaceMark.Mask):FaceMark.None,MarkHex=marked?Of(Crimson,Ink,Woad,Chalk):0
        };
    }

    const uint Crimson=0xb01c24,Ink=0x221a22,Woad=0x2c5f9c,Chalk=0xe8e0d0;
    static HeadArt A(FaceCut f,HeadCut s,EyeCut e,HairCut h,BeardCut b=BeardCut.None)=>new(f with{Head=s,Eyes=e},h,b);
    static HeadArt A(FaceCut f,HairCut h,BeardCut b=BeardCut.None)=>new(f,h,b);
    /// <summary>The head of one roster look, by its place in FighterLooks.All.</summary>
    public static HeadArt Of(int look)=>look switch
    {
        0=>A(Sultry,HeadCut.Heart,EyeCut.Sleepy,HairCut.Waves),
        1=>A(Vampire with{Upper=1,Lower=1.15f},HeadCut.Blade,EyeCut.Fox,HairCut.Undercut,BeardCut.VanDyke),
        2=>A(Sly,HairCut.None),
        3=>A(Runt,HairCut.Tuft),
        4=>A(Orcman,HairCut.Mohawk,BeardCut.Braided),
        5=>A(Orcish with{Mark=FaceMark.Smear,MarkHex=Ink},HeadCut.Block,EyeCut.Glare,HairCut.SideShave),
        6=>A(Warlord,HairCut.None,BeardCut.Forked),
        9=>A(Elven,HeadCut.Long,EyeCut.Cat,HairCut.HalfUp),
        10=>A(Sharp with{Lips=0x9a4a58,Shadow=0x4a6a88},HeadCut.Diamond,EyeCut.Phoenix,HairCut.Pony),
        11=>A(Soft with{Reach=.8f,NoseW=.88f,Slope=-.08f,BrowT=.8f},HeadCut.Oval,EyeCut.Doe,HairCut.Sweep),
        12=>A(Cute with{Freckles=.8f},HeadCut.Round,EyeCut.Crescent,HairCut.Curls),
        13=>A(Feral,HeadCut.Square,EyeCut.Beast,HairCut.Shaggy,BeardCut.Chops),
        14=>A(Foxy,HeadCut.Heart,EyeCut.Fox,HairCut.SideBraid),
        15=>A(Cute with{Smile=.0040f,BrowT=.7f,Lips=0xc86a78},HeadCut.Child,EyeCut.Puppy,HairCut.Bob),
        16=>A(Brute with{Smile=.0010f,Slope=.08f,NoseOut=.004f},HeadCut.Block,EyeCut.Button,HairCut.Crop,BeardCut.Full),
        17=>A(Feral with{Mark=FaceMark.Stripes,MarkHex=0x2a1a14,NoseW=1.55f},HeadCut.Block,EyeCut.Beast,HairCut.Mane,BeardCut.Chops),
        18=>A(Sharp with{Mark=FaceMark.Tears,MarkHex=0x9a1c28,Lips=0x3a2434,LipK=1.5f},HeadCut.Blade,EyeCut.Snake,HairCut.TopBun),
        19=>A(Elven with{NoseOut=.004f},HeadCut.Diamond,EyeCut.Sleepy,HairCut.SlickLong,BeardCut.Goatee),
        20=>A(Dwarven,HeadCut.Stout,EyeCut.Button,HairCut.Crop,BeardCut.Dwarf),
        21=>A(Stout,HeadCut.Stout,EyeCut.Crescent,HairCut.Crown),
        22=>A(Brute with{BrowT=1.2f,NoseW=1.7f,NoseL=.003f,Snub=.6f,Muzzle=.5f,Scar=2},HeadCut.Pear,EyeCut.Hawk,HairCut.WarBraid,BeardCut.Goatee),
        23=>A(Hob,HairCut.WarBraid,BeardCut.Horseshoe),
        26=>A(Gaunt,HeadCut.Bony,EyeCut.Owl,HairCut.Receding),
        27=>A(Vampire,HeadCut.Long,EyeCut.Glare,HairCut.SlickLong),
        28=>A(Sultry with{Slope=.2f,Lips=0x2c1420,Shadow=0x2a1420,Smile=.003f},HeadCut.Diamond,EyeCut.Cat,HairCut.Crest),
        29=>A(Imp,HairCut.None),
        31=>A(Trollish,HairCut.Mohawk,BeardCut.Tuft),
        32=>A(Ogre,HairCut.Tuft,BeardCut.Wild),
        33=>A(Halfling,HeadCut.Round,EyeCut.Doe,HairCut.Curls,BeardCut.Chops),
        34=>A(Angel,HeadCut.Oval,EyeCut.Puppy,HairCut.LongPart),
        35=>A(Angel with{Slope=.24f,ShadowK=.8f,Shadow=0x3a2630,Mark=FaceMark.Tears,MarkHex=Ink},HeadCut.Blade,EyeCut.Phoenix,HairCut.Veiled),
        36=>A(Hero with{BrowT=1.3f,BrowY=-.003f,NoseW=1.15f,NoseOut=.004f,Age=.4f},HeadCut.Square,EyeCut.Tired,HairCut.WarBraid,BeardCut.Braided),
        37=>A(Fierce with{Mark=FaceMark.Mask,MarkHex=Woad,Freckles=.5f},HeadCut.Square,EyeCut.Glare,HairCut.Crown),
        38=>A(Hawk,HeadCut.Diamond,EyeCut.Hawk,HairCut.Crop,BeardCut.Boxed),
        39=>A(Ronin with{Stubble=.5f},HeadCut.Oval,EyeCut.Phoenix,HairCut.TopKnot,BeardCut.Tuft),
        40=>A(Hero with{BrowY=-.003f,Slope=.16f,BrowT=1.25f,NoseW=1.16f,Hump=.8f,NoseOut=.003f,Scar=1,Age=.3f},HeadCut.Square,EyeCut.Almond,HairCut.Quiff,BeardCut.Boxed),
        41=>A(Fierce with{BrowT=1.1f,NoseW=1.0f,Upper=1.1f,Lower=1.15f,Scar=2},HeadCut.Oval,EyeCut.Hawk,HairCut.Twins),
        42=>A(Veteran,HeadCut.Bony,EyeCut.Tired,HairCut.None,BeardCut.Wild),
        43=>A(Vampire,HeadCut.Blade,EyeCut.Snake,HairCut.Slick),
        45=>A(Foxy with{Smile=.0030f,Lips=0x9a3a4a,Shadow=0x3a2a4a},HeadCut.Oval,EyeCut.Cat,HairCut.Hime),
        47=>A(Rogue with{NoseOut=.008f,Hump=1.4f,Smile=.0055f,Scar=0},HeadCut.Lantern,EyeCut.Crescent,HairCut.Curtain,BeardCut.Goatee),
        49=>A(Shag,HairCut.Shaggy,BeardCut.Chops),
        50=>A(Witch,HeadCut.Lantern,EyeCut.Squint,HairCut.Waves),
        51=>A(Fierce with{Mark=FaceMark.Claws,MarkHex=Crimson,NoseW=1.3f,Lower=1.2f,Ring=true},HeadCut.Pear,EyeCut.Beast,HairCut.Dreads),
        52=>A(Soft with{BrowT=1.15f,NoseW=1.1f,Lips=0xa8605c},HeadCut.Round,EyeCut.Almond,HairCut.LowBun),
        53=>A(Soft with{Freckles=1,Smile=.0024f,NoseL=.003f,Snub=.7f},HeadCut.Child,EyeCut.Doe,HairCut.Twins),
        54=>A(Warm,HeadCut.Pear,EyeCut.Puppy,HairCut.Dreads),
        55=>A(Noble with{Freckles=.8f,BrowT=1.0f,Reach=0,Slope=.10f},HeadCut.Long,EyeCut.Sleepy,HairCut.Mane),
        56=>A(Noble with{Mark=FaceMark.Crescents,MarkHex=0x3f7f5c},HeadCut.Long,EyeCut.Puppy,HairCut.Veil),
        57=>A(Sharp with{Mark=FaceMark.Crescents,MarkHex=0xe8e0f0,Lips=0x54304c},HeadCut.Heart,EyeCut.Cat,HairCut.SideShave),
        58=>A(Cute with{Lips=0xb8606a},HeadCut.Heart,EyeCut.Button,HairCut.Pixie),
        59=>A(Foxy with{Slope=.1f,Smile=.0030f,Mark=FaceMark.Dots,MarkHex=Crimson},HeadCut.Oval,EyeCut.Crescent,HairCut.Waves),
        60=>A(Fierce with{BrowT=1.2f,Slope=.3f},HeadCut.Diamond,EyeCut.Beast,HairCut.Mane),
        61=>A(Cute with{BrowY=.006f,Slope=-.06f,Smile=.0010f,Lips=0xd07a80},HeadCut.Child,EyeCut.Doe,HairCut.Hime),
        62=>A(Orcish with{NoseW=1.4f,Upper=1.1f,Ring=false,Mark=FaceMark.Brow,MarkHex=Crimson},HeadCut.Square,EyeCut.Squint,HairCut.Cornrows),
        63=>A(Sultry with{Lips=0x3a1822,Shadow=0x2c1a28,Slope=-.02f},HeadCut.Diamond,EyeCut.Fox,HairCut.Sweep),
        _=>A(Hero,HairCut.None),
    };
    /// <summary>The classic sixteen: a class, human or kin.</summary>
    public static HeadArt Of(int kind,bool human)=>(kind,human) switch
    {
        (2,false)=>A(Elven,HeadCut.Long,EyeCut.Phoenix,HairCut.HalfUp),
        (3,true)=>A(Rogue,HeadCut.Lantern,EyeCut.Glare,HairCut.Curtain),
        (6,_)=>A(Broadnose with{Scar=1},HeadCut.Block,EyeCut.Hawk,HairCut.Buzz,BeardCut.Walrus),
        (7,false)=>A(Elven with{Mark=FaceMark.Crescents,MarkHex=0x7a2a78},HeadCut.Heart,EyeCut.Doe,HairCut.LongPart),
        (3,false)=>A(Sly with{NoseOut=.004f},HairCut.Tuft),
        _=>A(Veteran,HeadCut.Square,EyeCut.Tired,HairCut.None,BeardCut.Full),
    };
}

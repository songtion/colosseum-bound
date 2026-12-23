using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

// Faces, hair, beards and headgear are baked apart, and every fighter wears a combination of
// its own. The draw comes from the fighter's name, so the same fighter keeps the same face on
// every screen and in every replay. Appearance only: no rules, no saves, no shared dice.
public static class HeroMix
{
    /// <summary>One fighter's head: keys of its pieces, colours, and how wide its skull and forehead are.</summary>
    public sealed record Head(string Face,string Hair,string Beard,string Wear,uint HairTone,uint EyeTone,bool Glow,float Wide,float Fore);

    // Banks of faces: w/m people with plain ears, b/c without (beastfolk, demons, helmets), x/y elves,
    // q/h tusked, z ghouls, then goblins, orcs and trolls.
    static readonly (string race,int count)[] Banks={("w",30),("m",30),("b",20),("c",20),("x",12),("y",12),("q",8),("h",8),("z",4),("g",10),("o",8),("t",8)};
    static readonly HairCut[] Women={HairCut.Sweep,HairCut.Waves,HairCut.Hime,HairCut.Veil,HairCut.Bob,HairCut.Pixie,HairCut.Pony,HairCut.Twins,HairCut.TopBun,HairCut.LowBun,HairCut.Crown,HairCut.SideBraid,HairCut.SideShave,HairCut.Crest,HairCut.Curls,HairCut.Mane,HairCut.Cornrows,HairCut.Dreads,HairCut.Shaggy},
        Men={HairCut.Slick,HairCut.SlickLong,HairCut.Undercut,HairCut.Quiff,HairCut.Curtain,HairCut.LongPart,HairCut.HalfUp,HairCut.Veiled,HairCut.Mohawk,HairCut.Crop,HairCut.Buzz,HairCut.Receding,HairCut.TopKnot,HairCut.WarBraid,HairCut.Shaggy,HairCut.Dreads,HairCut.Curls,HairCut.Mane,HairCut.Cornrows},
        Goblins={HairCut.Tuft,HairCut.WarBraid,HairCut.Shaggy,HairCut.Mohawk},Orcs={HairCut.Mohawk,HairCut.Tuft,HairCut.WarBraid,HairCut.Shaggy,HairCut.Dreads,HairCut.TopKnot},Trolls={HairCut.Mohawk,HairCut.Tuft,HairCut.Shaggy,HairCut.Dreads},
        // Under a head band nothing falls over the brow; the last lists hang from under a brim.
        BandWomen={HairCut.Veil,HairCut.Pony,HairCut.TopBun,HairCut.SideBraid,HairCut.Crown,HairCut.SideShave,HairCut.Twins,HairCut.Dreads,HairCut.Cornrows},
        BandMen={HairCut.HalfUp,HairCut.SlickLong,HairCut.Slick,HairCut.LongPart,HairCut.Curtain,HairCut.Dreads,HairCut.TopKnot,HairCut.WarBraid},
        Brim={HairCut.Waves,HairCut.Crown,HairCut.WarBraid};
    static readonly BeardCut[] Beards=Enum.GetValues<BeardCut>().Where(b=>b!=BeardCut.None).ToArray(),
        Neat={BeardCut.Goatee,BeardCut.VanDyke,BeardCut.Tuft},Dwarfish={BeardCut.Dwarf,BeardCut.Braided,BeardCut.Forked,BeardCut.Wild,BeardCut.Full},
        GoblinBeards={BeardCut.Tuft,BeardCut.Horseshoe,BeardCut.Goatee,BeardCut.Chops},OrcBeards={BeardCut.Braided,BeardCut.Forked,BeardCut.Tuft,BeardCut.Full,BeardCut.Chops,BeardCut.Horseshoe},TrollBeards={BeardCut.Tuft,BeardCut.Wild,BeardCut.Chops,BeardCut.Goatee};
    static readonly Dictionary<string,HeadCut> Skulls=typeof(HeadCut).GetFields(System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Static).ToDictionary(f=>f.Name,f=>(HeadCut)f.GetValue(null));
    const uint Grey=0x808080;

    // ---- sculpting ----------------------------------------------------------
    static HeadSpec Blank(string race,FaceCut face,HairCut hair,BeardCut beard,string gear)
    {
        var kind=race switch{"g"=>LookFace.Goblin,"o"=>LookFace.Orc,"t"=>LookFace.Troll,_=>LookFace.Human}; bool tusk=race is "q" or "h";
        return new(kind,Woman(race),race is "w" or "m"?LookEars.None:LookEars.Small,LookHorns.None,gear,tusk || race is "o" or "t"?LookMark.Tusks:LookMark.None,Grey,
            race=="z"?0x0169ff6au:kind!=LookFace.Human?0x01ffb02au:0x2b1f1au,0,tusk?0x8a9a60u:0xd0a080u,new(face,hair,beard));
    }
    static bool Woman(string race)=>race is "w" or "b" or "x" or "q";
    static FaceCut Plain(string race)=>HeroFaces.Plain(Woman(race));
    /// <summary>Sculpts one piece: face-w-12, hair-m-Quiff, hair-w-Hood-Waves, beard-m-Full-Square, wear-14, wear-9-b.</summary>
    public static Sculpt Sculpted(string key)
    {
        var s=key.Split('-'); Sculpt m;
        switch(s[0])
        {
            case "face": { int i=int.Parse(s[2]); return HeroHeads.Build(Blank(s[1],HeroFaces.Roll(s[1],i),HairCut.None,BeardCut.None,"None"),500+i*7+s[1][0],HeadPart.Face); }
            case "hair": m=HeroHeads.Build(Blank(s[1],Plain(s[1]),Enum.Parse<HairCut>(s[^1]),BeardCut.None,s.Length>3?s[2]:"None"),700,HeadPart.Hair); m.Fitted=true; return m;
            case "beard": m=HeroHeads.Build(Blank(s[1],s.Length>3?Plain(s[1]) with{Head=Skulls[s[3]]}:Plain(s[1]),HairCut.None,Enum.Parse<BeardCut>(s[2]),"None"),800,HeadPart.Beard); m.Fitted=s.Length<=3; return m;
            case "wear":
            {
                var spec=Spec(s[1]); m=HeroHeads.Build(spec with{Art=new(Plain(spec.Fem?"w":"m"),s.Length>2?HairCut.Curtain:HairCut.Slick)},900,HeadPart.Wear); m.Fitted=true; return m;
            }
        }
        throw new ArgumentException(key);
    }
    static HeadSpec Spec(string id)=>char.IsLetter(id[^1])?Class(id[0]-'0',id[^1]=='h'):HeadSpec.Of(int.Parse(id));
    // The paladin and the orc berserker go bare-headed, whatever their class would wear.
    static HeadSpec Class(int kind,bool human)
    {
        var s=HeadSpec.Of(kind,human);
        if(kind==1 && human) return s with{Gear="None",Horns=LookHorns.None};
        return kind==6 && !human?s with{Gear="None",Face=LookFace.Orc,Ears=LookEars.Small}:s;
    }
    static bool Bare(HeadSpec s)=>s.Ears==LookEars.None && s.Horns==LookHorns.None && s.Gear=="None" && !s.Marks.HasFlag(LookMark.Halo);
    static bool Banded(HeadSpec s)=>s.Gear is "Band" or "Bandit";
    /// <summary>Whether a head can be put together from pieces: skulls, beasts and closed helms cannot.</summary>
    public static bool Mixes(string head)=>Mixes(Spec(head.Split('-')[^1]));
    static bool Mixes(HeadSpec s)=>s.Face is LookFace.Human or LookFace.Goblin or LookFace.Orc or LookFace.Troll && s.Gear is not ("Plague" or "Shroud" or "Sallet" or "Cowl" or "Corinth" or "Drape");
    public static IEnumerable<string> Keys()
    {
        foreach(var(race,count) in Banks) for(int i=0;i<count;i++) yield return $"face-{race}-{i:00}";
        foreach(var(race,cuts) in new[]{("w",Women),("m",Men),("g",Goblins),("o",Orcs),("t",Trolls)}) foreach(var c in cuts) yield return $"hair-{race}-{c}";
        foreach(string race in new[]{"w","m"}) foreach(string gear in new[]{"Hood","Helm"}) foreach(var c in Brim) yield return $"hair-{race}-{gear}-{c}";
        foreach(var b in Beards) foreach(string skull in Skulls.Keys) yield return $"beard-m-{b}-{skull}";
        foreach(var(race,cuts) in new[]{("g",GoblinBeards),("o",OrcBeards),("t",TrollBeards)}) foreach(var b in cuts) yield return $"beard-{race}-{b}";
        foreach(string id in Enumerable.Range(0,FighterLooks.All.Length).Select(i=>i.ToString()).Concat(Enumerable.Range(0,16).Select(i=>i/2+(i%2==0?"h":"k"))))
        {
            var s=Spec(id); if(!Mixes(s) || Bare(s)) continue; yield return "wear-"+id; if(Banded(s)) yield return $"wear-{id}-b";
        }
    }

    // ---- drawing lots ---------------------------------------------------------
    static readonly uint[] Common={0x1a1416,0x2a1a12,0x4a2a1a,0x6a3a1c,0x8a5a30,0xc89a5a,0xe0c080,0xb84a22},Old={0x8a8680,0xc8c4bc},Fair={0xd8b46a,0xe4e0d6,0xcfae6e,0x8a5a30,0xb9c6cf,0x4a3022},
        Moon={0xeae6e0,0xc8c4d8,0xa898c8,0x8a7ab0},Demon={0x3a2044,0x241828,0x6a1434,0x9a2030,0x6a5a9a,0xd8d4dc},North={0xb0461e,0x8a3a1c,0xd8b070,0x5a3a22,0xc86a30,0xc8c0b4},Wild={0x1c1612,0x2a2418,0x5a3a1a,0x8a1e1a,0xc8642a,0xc8c0b0};
    static readonly uint[] Iris={0x7a4a26,0x5a3420,0x8a5a2a,0x6a7a3a,0x4a8a4a,0x3f7fc0,0x7a92a8},ElfIris={0x3f8fd0,0x4aa06a,0x8a6ad0,0x5ab0b8,0xb08a3a};
    static bool? ready; public static bool Ready=>ready??=ResourceLoader.Exists("res://HeroArt/Baked/face-w-00.res") && !OS.GetCmdlineUserArgs().Contains("--same-heads");
    static readonly Dictionary<string,Head> drawn=new();

    /// <summary>The head of one fighter, or null when it keeps its single sculpted one.</summary>
    public static Head Of(Fighter f)
    {
        if(!Ready) return null;
        string id=$"{f.Name}/{f.Look}/{f.Kind}/{f.Human}"; if(drawn.TryGetValue(id,out var known)) return known;
        uint seed=2166136261; foreach(char c in id) seed=unchecked((seed^c)*16777619);
        return drawn[id]=Draw(f.Look>=0?f.Look.ToString():f.Kind+(f.Human?"h":"k"),(int)(seed&0x7fffffff));
    }
    public static Head Draw(string id,int seed)
    {
        var s=Spec(id); if(!Mixes(s)) return null;
        var r=new Random(seed); T Of<T>(IReadOnlyList<T> a)=>a[r.Next(a.Count)]; bool Chance(int percent)=>r.Next(100)<percent;
        LookDef look=char.IsLetter(id[^1])?null:FighterLooks.All[int.Parse(id)];
        bool brim=s.Gear is "Hood" or "Cap" or "Helm",beast=s.Ears is LookEars.Cat or LookEars.Fox or LookEars.Wolf or LookEars.Rabbit or LookEars.Bear,elf=s.Ears==LookEars.Elf,demon=look?.Tail==LookTail.Demon,
            people=s.Face==LookFace.Human || s.Fem,ghoul=people && !s.Fem && s.Eye==0x0169ff6a,dwarf=look!=null && look.Species.Contains("드워프"),north=dwarf || (look!=null && look.Species.Contains("북방")),fine=elf || look?.Wings==LookWings.Feather || (look!=null && (look.Species.Contains("뱀파이어") || look.Species.Contains("큐버스")));
        string race=s.Face switch{LookFace.Goblin=>"g",LookFace.Troll=>"t",LookFace.Orc when !s.Fem=>"o",_=>s.Marks.HasFlag(LookMark.Tusks)?s.Fem?"q":"h":ghoul?"z":elf?s.Fem?"x":"y":s.Ears==LookEars.None && !brim?s.Fem?"w":"m":s.Fem?"b":"c"};
        // A face that suits: slit pupils stay with beasts and demons, long chins out from under a mask.
        int count=Banks.First(b=>b.race==race).count,at=0; FaceCut face=null;
        for(int tries=0;tries<40;tries++)
        {
            at=r.Next(count); face=HeroFaces.Roll(race,at); if(!people) break;
            if(fine && tries<38 && (face.Age>0 || face.Head.ChinW>1.3f || face.Head.Jaw>1.12f)) continue;   // elves, angels and vampires stay handsome
            if(face.Eyes.Slit && !beast && !demon) continue; if(s.Gear is "Bandit" or "Mask" && face.Head.Len>1.06f) continue;
            if(dwarf && face.Head.Broad<1.02f && tries<30) continue; if(s.Ears==LookEars.Bear && face.Head.Broad<1 && tries<20) continue; break;
        }
        string sex=s.Fem?"w":"m"; HairCut cut; string hair=null;
        if(!people)
        {
            cut=Of(race=="g"?Goblins:race=="o"?Orcs:Trolls); if(!brim && s.HairColor!=0 && !Chance(race=="g"?30:15)) hair=$"hair-{race}-{cut}";
        }
        else if(brim){ cut=Of(Brim); if(s.Fem || Chance(65)) hair=$"hair-{sex}-{(s.Gear=="Hood"?"Hood":"Helm")}-{cut}"; }
        else
        {
            bool band=s.Gear is "Band" or "Circlet" or "Bandit" or "Halo" or "Crown"; var pool=(band?s.Fem?BandWomen:BandMen:s.Fem?Women:Men).AsEnumerable();
            if(elf || fine) pool=pool.Where(c=>c is not (HairCut.Receding or HairCut.Buzz or HairCut.Cornrows or HairCut.Dreads or HairCut.Shaggy)); if(s.Horns!=LookHorns.None || beast) pool=pool.Where(c=>c is not (HairCut.TopBun or HairCut.Receding or HairCut.Cornrows));
            cut=ghoul?Of(new[]{HairCut.Receding,HairCut.Receding,HairCut.Veiled,HairCut.Shaggy}):Of(pool.ToArray()); if(s.Fem || beast || fine || !Chance(8)) hair=$"hair-{sex}-{cut}";
        }
        BeardCut beard=BeardCut.None;
        if(!s.Fem && s.Gear is not ("Bandit" or "Mask") && !ghoul)
            beard=race=="g"?Chance(45)?Of(GoblinBeards):0:race=="o"?Chance(70)?Of(OrcBeards):0:race=="t"?Chance(60)?Of(TrollBeards):0:dwarf?Of(Dwarfish):fine?Chance(25)?Of(Neat):0:s.Marks.HasFlag(LookMark.Beard) || Chance(60)?Of(Beards):0;
        string skull=people?Skulls.First(p=>p.Value==face.Head).Key:null,beards=beard==BeardCut.None?null:people?$"beard-m-{beard}-{skull}":$"beard-{race}-{beard}";
        bool bulky=cut is HairCut.Curtain or HairCut.Mane or HairCut.Shaggy or HairCut.Curls or HairCut.Crown or HairCut.Dreads or HairCut.HalfUp; string wear=Bare(s)?null:"wear-"+id+(Banded(s) && bulky?"-b":"");
        uint own=s.HairColor==0?0x3a2f2au:s.HairColor,tone=beast || Chance(35)?own:!people?Of(Wild):elf?Of((s.Skin>>16&255)<0xa0?Moon:Fair):demon?Of(Demon):north?Of(North):fine || ghoul?own:!s.Fem && Chance(14)?Of(Old):Of(Common);
        bool glow=(s.Eye>>24&1)!=0; uint iris=glow?s.Eye&0xffffff:elf?Of(ElfIris):Of(Iris);
        return new($"face-{race}-{at:00}",hair,beards,wear,Readable(tone),iris,glow,face.Head.Broad,people?face.Head.Fore:1);
    }
    static readonly Dictionary<string,Vector3> eyes=new();
    /// <summary>Middle of the left iris of a baked face, for whatever has to cover the eyes.</summary>
    public static Vector3 Eye(string face)
    {
        if(eyes.TryGetValue(face,out var at)) return at;
        var a=((ArrayMesh)HeroModels.Parts(face)["Head"]).SurfaceGetArrays(0); var p=(Vector3[])a[(int)Mesh.ArrayType.Vertex]; var code=(Vector2[])a[(int)Mesh.ArrayType.TexUV2]; int n=0;
        for(int i=0;i<p.Length;i++) if(p[i].X>0 && (int)(code[i].Y*.5f+.001f)/8==4){ at+=p[i]; n++; }
        return eyes[face]=n==0?default:at/n;
    }
    /// <summary>Black hair still needs room for painted light.</summary>
    static uint Readable(uint c){ if((c>>16&255)+(c>>8&255)+(c&255)>=100) return c; uint B(int i)=>(uint)Math.Clamp((c>>i&255)*1.22f+14,0,255); return B(16)<<16|B(8)<<8|B(0); }
}

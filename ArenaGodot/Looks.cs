using System;

// Appearance-only roster. A look never changes stats, odds or rules: the class
// (Fighter.Kind) still decides the weapon and numbers. Kept free of Godot so the
// rule checks can build fighters with it.
public enum LookFace { Human, Goblin, Orc, Skull, Lizard, Bull, Wolf, Troll }
public enum LookEars { None, Elf, Goblin, Cat, Fox, Wolf, Rabbit, Bear, Small }
public enum LookHorns { None, Curl, Ram, Bull, Spike }
public enum LookHair { None, Short, Long, Tail, Braid, Mohawk, Bun, Wild }
public enum LookGear { None, Cap, Hood, Circlet, Crown, Band, Blind, Helm }
public enum LookTail { None, Cat, Fox, Wolf, Lizard, Demon, Rabbit, Bull }
public enum LookWings { None, Bat, Feather }
public enum LookTop { Class, Leather, Rags, Sack, Bare, Robe }
[Flags] public enum LookMark { None = 0, Fem = 1, Beard = 2, Shackles = 4, Halo = 8, Tusks = 16 }

public sealed record LookDef(string Species, string[] Names, string Kinds,
    uint Skin, uint Hair, uint Eye, LookFace Face, LookEars Ears, LookHorns Horns,
    LookHair HairStyle, LookGear Gear, LookTail Tail, LookWings Wings, LookTop Top,
    float Height, float Bulk, LookMark Marks, uint Cloth = 0, int Weight = 1)
{
    public bool Fem => (Marks & LookMark.Fem) != 0;
    public bool Has(LookMark m) => (Marks & m) != 0;
    // Cloaks hide wings and do not belong on rags.
    public bool Cape => Wings == LookWings.None && Top is not (LookTop.Rags or LookTop.Sack or LookTop.Bare);
}

public static class FighterLooks
{
    // Eye colours with the 0x01 high byte glow.
    const uint Dark = 0x2b1f1a, Glow = 0x01ff5317, Blue = 0x0148b8ff, Green = 0x0169ff6a, Red = 0x01ff2a2a,
        Gold = 0x01ffc640, Pink = 0x01ff4fb8, Amber = 0x01ffa21a;
    static string[] N(string s) => s.Split(',');
    static LookDef L(string sp, string names, string kinds, uint skin, uint hair, uint eye, LookFace face,
        LookEars ears, LookHorns horns, LookHair style, LookGear gear, LookTail tail, LookWings wings,
        LookTop top, float h, float b, LookMark m = LookMark.None, uint cloth = 0, int weight = 1)
        => new(sp, N(names), kinds, skin, hair, eye, face, ears, horns, style, gear, tail, wings, top, h, b, m, cloth, weight);
    // Sackcloth slave women: common in the pits, so each is drawn three times as often.
    static LookDef Slave(string sp, string names, string kinds, uint skin, uint hair, uint eye, LookEars ears,
        LookHair style, LookTail tail, float h, LookFace face = LookFace.Human, LookHorns horns = LookHorns.None, LookMark extra = 0)
        => L(sp, names, kinds, skin, hair, eye, face, ears, horns, style, LookGear.None, tail, LookWings.None,
            LookTop.Sack, h, .86f, F | Sh | extra, 0, 3);

    const LookFace Hu = LookFace.Human;
    const LookMark F = LookMark.Fem, Bd = LookMark.Beard, Sh = LookMark.Shackles;

    public static readonly LookDef[] All =
    {
        L("서큐버스","릴리스,모르가나,세라핀,베일","0347",0xb07a96,0x2a1630,Pink,Hu,LookEars.Small,LookHorns.Curl,LookHair.Long,LookGear.None,LookTail.Demon,LookWings.Bat,LookTop.Leather,.98f,.9f,F,0x4a1d3a),
        L("인큐버스","아즈렐,말렉,바엘,카심","0457",0x9a6a86,0x1a1020,Pink,Hu,LookEars.Small,LookHorns.Ram,LookHair.Short,LookGear.None,LookTail.Demon,LookWings.Bat,LookTop.Class,1.02f,1,0,0x3a1830),
        L("고블린 투사","그닉,쉬브,롯,니블","0346",0x7f9a3e,0x2a2418,Amber,LookFace.Goblin,LookEars.Goblin,LookHorns.None,LookHair.None,LookGear.Band,LookTail.None,LookWings.None,LookTop.Leather,.8f,.95f),
        L("고블린 노예","찍,무크,퍼그,뱁","03",0x8fa24a,0x2a2418,Amber,LookFace.Goblin,LookEars.Goblin,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.None,LookWings.None,LookTop.Sack,.76f,.9f,Sh),
        L("오크 전사","무르그,가쉬,토락,우즈","1256",0x6f8a4a,0x1c1612,Glow,LookFace.Orc,LookEars.Small,LookHorns.None,LookHair.Mohawk,LookGear.None,LookTail.None,LookWings.None,LookTop.Class,1.05f,1.12f,LookMark.Tusks),
        L("오크 여전사","샤가,우르사,모가,그리샤","2456",0x7c9452,0x2a1d14,Glow,LookFace.Orc,LookEars.Small,LookHorns.None,LookHair.Braid,LookGear.None,LookTail.None,LookWings.None,LookTop.Leather,1.02f,1.04f,F|LookMark.Tusks),
        L("오크 족장","바르가즈,카르녹,둠락,고르즈","16",0x5f7a3c,0x15100c,Red,LookFace.Orc,LookEars.Small,LookHorns.Bull,LookHair.Mohawk,LookGear.Helm,LookTail.None,LookWings.None,LookTop.Bare,1.12f,1.25f,LookMark.Tusks),
        L("스켈레톤 병사","뼈다귀,무명,칠흑,잿빛","0245",0xd8ccaa,0,Glow,LookFace.Skull,LookEars.None,LookHorns.None,LookHair.None,LookGear.Helm,LookTail.None,LookWings.None,LookTop.Class,1,.82f),
        L("해골 기사","서약자,망자공,침묵,잔해","15",0xcfc29e,0,Blue,LookFace.Skull,LookEars.None,LookHorns.None,LookHair.None,LookGear.Crown,LookTail.None,LookWings.None,LookTop.Class,1.04f,.9f),
        L("엘프 사냥꾼","엘라라,타린,실바,미렌","0234",0xe6c9a8,0xd8b46a,Dark,Hu,LookEars.Elf,LookHorns.None,LookHair.Long,LookGear.Band,LookTail.None,LookWings.None,LookTop.Leather,1.02f,.88f,0,0x3f5a2e),
        L("엘프 여검사","아리엘,세레나,이실,로엔","45",0xead0b4,0xe4e0d6,Dark,Hu,LookEars.Elf,LookHorns.None,LookHair.Tail,LookGear.Circlet,LookTail.None,LookWings.None,LookTop.Class,1,.86f,F,0x2f5e6e),
        L("엘프 노예","에일라,니엘,피아,루시엔","0",0xe3c4a4,0xcfae6e,Dark,Hu,LookEars.Elf,LookHorns.None,LookHair.Long,LookGear.None,LookTail.None,LookWings.None,LookTop.Rags,.97f,.84f,F|Sh),
        L("수인 노예","미야,나비,코코,루이","0346",0xc99a78,0x3a2a22,Dark,Hu,LookEars.Cat,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.Cat,LookWings.None,LookTop.Sack,.96f,.9f,F|Sh),
        L("늑대 수인 노예","하울,그레이,카엘,로보","046",0xb88a68,0x6b6660,Amber,Hu,LookEars.Wolf,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.Wolf,LookWings.None,LookTop.Sack,1.02f,1.02f,Sh),
        L("여우 수인 검사","요화,홍련,단풍,여울","45",0xe0b894,0xc0602a,Amber,Hu,LookEars.Fox,LookHorns.None,LookHair.Tail,LookGear.None,LookTail.Fox,LookWings.None,LookTop.Leather,.98f,.88f,F,0x8a2b20),
        L("토끼 수인 도적","토비,새하,콩이,보리","03",0xe8c8a8,0xefe8e0,Dark,Hu,LookEars.Rabbit,LookHorns.None,LookHair.Short,LookGear.None,LookTail.Rabbit,LookWings.None,LookTop.Leather,.92f,.84f,F),
        L("곰 수인 장사","곰보,우르스,바르,둔","16",0xa8805e,0x5a3a22,Dark,Hu,LookEars.Bear,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.None,LookWings.None,LookTop.Leather,1.1f,1.22f,Bd),
        L("호랑이 수인","범,호걸,산군,타이","046",0xc89670,0xd07a2a,Amber,Hu,LookEars.Cat,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.Cat,LookWings.None,LookTop.Leather,1.06f,1.06f),
        L("다크 엘프 노예","실린,뮤라,카엘라,녹시아","03",0x7d6f8a,0xeae6e0,Red,Hu,LookEars.Elf,LookHorns.None,LookHair.Long,LookGear.None,LookTail.None,LookWings.None,LookTop.Rags,.98f,.84f,F|Sh),
        L("하이 엘프 기사","엘로스,갈란,세렌딜,아마르","125",0xf0dcc4,0xe9c56e,Blue,Hu,LookEars.Elf,LookHorns.None,LookHair.Long,LookGear.Circlet,LookTail.None,LookWings.None,LookTop.Class,1.04f,.92f,0,0x2c4a7a),
        L("드워프 광부","굼린,도린,발크,토르","16",0xc08a66,0x8a3a1c,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Short,LookGear.Cap,LookTail.None,LookWings.None,LookTop.Leather,.8f,1.25f,Bd),
        L("드워프 여전사","브룬힐,히르다,델가,마그나","126",0xd0987a,0xb0461e,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Braid,LookGear.Helm,LookTail.None,LookWings.None,LookTop.Class,.8f,1.18f,F),
        L("하프오크 검투사","크로그,바샤,레크,드룩","456",0x9aa070,0x1a1410,Dark,Hu,LookEars.Small,LookHorns.None,LookHair.Tail,LookGear.None,LookTail.None,LookWings.None,LookTop.Leather,1.04f,1.1f,LookMark.Tusks),
        L("홉고블린","칼락,브릭스,다르그,조크","125",0xb5622e,0x1c1410,Amber,LookFace.Goblin,LookEars.Goblin,LookHorns.None,LookHair.Tail,LookGear.None,LookTail.None,LookWings.None,LookTop.Class,1,1.02f),
        L("코볼트","킥킥,야프,스크리,덥","03",0x8a5a3a,0,Gold,LookFace.Lizard,LookEars.None,LookHorns.Spike,LookHair.None,LookGear.None,LookTail.Lizard,LookWings.None,LookTop.Leather,.72f,.88f),
        L("리자드맨","스샤,크샤르,이주,사크","256",0x4f7a4a,0,Gold,LookFace.Lizard,LookEars.None,LookHorns.Spike,LookHair.None,LookGear.None,LookTail.Lizard,LookWings.None,LookTop.Leather,1.08f,1.06f),
        L("구울","굶주림,흐느낌,갈퀴,썩은손","036",0x8a9a86,0xd8d8cc,Green,Hu,LookEars.Small,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.None,LookWings.None,LookTop.Rags,.98f,.82f),
        L("뱀파이어 귀족","카밀,세바스,로젠,에르제","457",0xd8d0d4,0x121014,Red,Hu,LookEars.Small,LookHorns.None,LookHair.Long,LookGear.None,LookTail.None,LookWings.None,LookTop.Class,1.02f,.9f,0,0x5a1020),
        L("티플링 결투가","니마,카리스,레모,자헤","345",0xa8483e,0x161014,Gold,Hu,LookEars.Small,LookHorns.Curl,LookHair.Tail,LookGear.None,LookTail.Demon,LookWings.None,LookTop.Leather,1,.88f,F,0x2a1a30),
        L("임프 노예","핍,그리즐,자그,톡","03",0xb23a2a,0,Gold,LookFace.Goblin,LookEars.Small,LookHorns.Spike,LookHair.None,LookGear.None,LookTail.Demon,LookWings.Bat,LookTop.Sack,.7f,.84f,Sh),
        L("미노타우로스","아스테르,고르,황소,크레타","16",0x5a3a26,0x2a1a10,Red,LookFace.Bull,LookEars.Small,LookHorns.Bull,LookHair.None,LookGear.None,LookTail.Bull,LookWings.None,LookTop.Bare,1.2f,1.3f),
        L("트롤","투크,그락,불가,모그","16",0x5f8a8a,0xc8642a,Amber,LookFace.Troll,LookEars.Goblin,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.None,LookWings.None,LookTop.Rags,1.18f,1.2f,LookMark.Tusks),
        L("오거","우그,도르크,뭉크,가르","16",0xb09070,0x3a2a1a,Dark,LookFace.Troll,LookEars.Small,LookHorns.None,LookHair.None,LookGear.None,LookTail.None,LookWings.None,LookTop.Bare,1.22f,1.35f,Bd|LookMark.Tusks),
        L("하플링 도둑","버클,티미,로지,콥","03",0xd8a882,0x6a3a1c,Dark,Hu,LookEars.Small,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.None,LookWings.None,LookTop.Leather,.72f,.92f),
        L("아시마르","셀레스,우리엘,아미엘,라파","157",0xe8c8a0,0xf0d080,Gold,Hu,LookEars.None,LookHorns.None,LookHair.Long,LookGear.None,LookTail.None,LookWings.Feather,LookTop.Class,1.04f,.94f,LookMark.Halo,0xc8b070),
        L("타락천사","아자엘,노르엘,사멜,베리스","45",0xcfc0c0,0x101014,Red,Hu,LookEars.None,LookHorns.None,LookHair.Long,LookGear.None,LookTail.None,LookWings.Feather,LookTop.Class,1.04f,.94f,0,0x22202a),
        L("북방 전사","비요른,라그나,에릭,호르그","156",0xd8a888,0xd8b070,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Braid,LookGear.Helm,LookTail.None,LookWings.None,LookTop.Leather,1.06f,1.12f,Bd,0x5a4a3a),
        L("북방 여전사","시그리드,프레야,아스트리,잉가","245",0xe8c0a0,0xb84a22,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Braid,LookGear.Band,LookTail.None,LookWings.None,LookTop.Leather,1.02f,.96f,F,0x30486a),
        L("사막 쌍검사","자파르,카림,나디르,샤힌","34",0x8a5a3a,0x141010,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Short,LookGear.Hood,LookTail.None,LookWings.None,LookTop.Leather,1,.92f,Bd,0xc8a870),
        L("동방 낭인","무명,월하,청운,흑풍","45",0xd8b48e,0x141014,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Bun,LookGear.None,LookTail.None,LookWings.None,LookTop.Robe,1,.92f,0,0x2a3048),
        L("노예 검투사","스파르,크릭수스,오에노,갈루스","0456",0xc08a66,0x3a2618,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Short,LookGear.None,LookTail.None,LookWings.None,LookTop.Rags,1.02f,1.06f,Bd|Sh),
        L("여검투사 노예","나에비아,미라,사비나,루크레","0345",0xd2a07c,0x4a2a1a,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Tail,LookGear.None,LookTail.None,LookWings.None,LookTop.Rags,.98f,.9f,F|Sh),
        L("사슬 죄수","칠번,사슬,백오,무죄","16",0xb88866,0x2a2018,Dark,Hu,LookEars.None,LookHorns.None,LookHair.None,LookGear.Blind,LookTail.None,LookWings.None,LookTop.Rags,1.08f,1.18f,Bd|Sh),
        L("흑기사","흑철,모르드,발렌,그림자","15",0xb08870,0x101010,Red,Hu,LookEars.None,LookHorns.Spike,LookHair.None,LookGear.Helm,LookTail.None,LookWings.None,LookTop.Class,1.06f,1.04f,0,0x181418),
        L("리치","아크네르,볼레스,무덤군주,케이로스","7",0xcfc4a4,0,Blue,LookFace.Skull,LookEars.None,LookHorns.None,LookHair.None,LookGear.Crown,LookTail.None,LookWings.None,LookTop.Robe,1.04f,.84f,0,0x26304a),
        L("고양이 수인 검사","셰라,흑묘,나르,미르샤","45",0xe0b894,0x1e1a22,Gold,Hu,LookEars.Cat,LookHorns.None,LookHair.Long,LookGear.None,LookTail.Cat,LookWings.None,LookTop.Leather,.98f,.86f,F,0x3a2a4a),
        L("늑대인간","펜릭,루가,하울러,그림니르","046",0x5a5450,0x3a3634,Amber,LookFace.Wolf,LookEars.Wolf,LookHorns.None,LookHair.None,LookGear.None,LookTail.Wolf,LookWings.None,LookTop.Rags,1.12f,1.15f),
        L("사티로스","파우노,실레노,마르시,판토르","037",0xc89a72,0x5a3a22,Dark,Hu,LookEars.Small,LookHorns.Ram,LookHair.Wild,LookGear.None,LookTail.Bull,LookWings.None,LookTop.Leather,.98f,.96f,Bd),
        L("드라코니안","브라크,세르노스,이그니르,드라칸","125",0x7a2e2a,0,Amber,LookFace.Lizard,LookEars.None,LookHorns.Spike,LookHair.None,LookGear.None,LookTail.Lizard,LookWings.Bat,LookTop.Class,1.12f,1.15f),
        L("버그베어","뭉,부그,호그,덜","036",0x8a6a3a,0x5a3a1a,Amber,LookFace.Goblin,LookEars.Bear,LookHorns.None,LookHair.Wild,LookGear.None,LookTail.None,LookWings.None,LookTop.Leather,1.12f,1.12f),
        L("마녀","모르웬,헤카,일다,그웬","7",0xe0b898,0x3a1a3a,Green,Hu,LookEars.None,LookHorns.None,LookHair.Long,LookGear.Hood,LookTail.None,LookWings.None,LookTop.Robe,.98f,.88f,F,0x2a3a2a),
        L("야만족 여전사","카라,돌라,이르마,베사","1246",0xc8906a,0x2a1a12,Dark,Hu,LookEars.None,LookHorns.None,LookHair.Wild,LookGear.Band,LookTail.None,LookWings.None,LookTop.Leather,1.02f,1,F,0x7a2a1a),
        Slave("거적 노예","마야,소라,에다,리타","023456",0xd2a07c,0x4a2a1a,Dark,LookEars.None,LookHair.Long,LookTail.None,.97f),
        Slave("거적 노예","한나,제나,올가,베아","023456",0xe8c0a0,0xc89a5a,Dark,LookEars.None,LookHair.Braid,LookTail.None,.98f),
        Slave("거적 노예","누르,라일라,자라,아미나","02346",0x9a6a48,0x141010,Dark,LookEars.None,LookHair.Wild,LookTail.None,.96f),
        Slave("거적 노예","잉그리드,시바,카트야,릴","02345",0xf0d0b8,0xb84a22,Dark,LookEars.None,LookHair.Tail,LookTail.None,.99f),
        Slave("엘프 거적 노예","미리엘,시엘,에렌,타나","0234",0xe6c9a8,0xe2c07a,Dark,LookEars.Elf,LookHair.Long,LookTail.None,.97f),
        Slave("다크 엘프 거적 노예","자이나,벨리스,킬레,오르마","0345",0x7d6f8a,0xeae6e0,Red,LookEars.Elf,LookHair.Tail,LookTail.None,.98f),
        Slave("고양이 수인 거적 노예","나나,모모,치요,하루","0346",0xe0b894,0x2a2228,Gold,LookEars.Cat,LookHair.Short,LookTail.Cat,.94f),
        Slave("여우 수인 거적 노예","가을,노을,다홍,서리","034",0xe0b894,0xc0602a,Amber,LookEars.Fox,LookHair.Long,LookTail.Fox,.95f),
        Slave("늑대 수인 거적 노예","잿빛,새벽,눈발,바람","0246",0xc89a78,0x8a8680,Amber,LookEars.Wolf,LookHair.Wild,LookTail.Wolf,.98f),
        Slave("토끼 수인 거적 노예","솜이,달래,보미,하양","03",0xf0d0b8,0xefe8e0,Dark,LookEars.Rabbit,LookHair.Short,LookTail.Rabbit,.9f),
        Slave("하프오크 거적 노예","가라,무샤,토르카,우나","0456",0x9aa070,0x1a1410,Dark,LookEars.Small,LookHair.Braid,LookTail.None,1.02f,LookFace.Human,LookHorns.None,LookMark.Tusks),
        Slave("티플링 거적 노예","릴라,세트,마리스,노바","034",0xa8483e,0x161014,Gold,LookEars.Small,LookHair.Long,LookTail.Demon,.97f,LookFace.Human,LookHorns.Curl),
    };

    // A new fighter's look comes from its own stream so that names, stats and
    // the combat streams of older saves stay exactly where they were.
    public const int Chance = 60;
    public static int Pick(int seed, int day, int kind)
    {
        var r = new Random(unchecked(seed * 0x2c1b3c6d + day * 0x297a2d39 + kind * 0x6b43a9b5) ^ 0x1a7b0d3);
        if (r.Next(100) >= Chance) return -1;
        char k = (char)('0' + kind);
        int count = 0;
        foreach (var d in All) if (d.Kinds.IndexOf(k) >= 0) count += d.Weight;
        int pick = r.Next(count);
        for (int i = 0; i < All.Length; ++i)
            if (All[i].Kinds.IndexOf(k) >= 0 && (pick -= All[i].Weight) < 0) return i;
        return -1;
    }
    public static string NameFor(int seed, int day, int kind, int look, string avoid)
    {
        var names = All[look].Names;
        var r = new Random(unchecked(seed * 0x1f123bb5 + day * 0x5bd1e995 + kind) ^ 0x3c6ef372);
        string name = names[r.Next(names.Length)];
        if (name == avoid) name = names[(Array.IndexOf(names, name) + 1) % names.Length];
        return name;
    }
}

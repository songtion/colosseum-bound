using Godot;

public partial class Game
{
    // The first three use the same order as Fighter.Groups. Each 16 px glyph
    // uses 1–5 for its own shade ramp and 7–a for the shared bronze trim.
    static readonly (Color[] Ramp,string[] Rows)[] StatGlyphs=
    {
        // Strength · gauntlet
        (new Color[]{new("5e1822"),new("9d2327"),new("d7352e"),new("ff6340"),new("ffaa67")},
        new[]{
            "......000.......",
            "...00056000.....",
            "..05640540640...",
            "..0543053043050.",
            ".054320430420430",
            ".043210320310320",
            ".032010210100210",
            ".021010000000110",
            "..01220555443210",
            "..0232044322110.",
            "...02211011110..",
            "...0122332210...",
            "...0a99999880...",
            "...0844333280...",
            "...0a98778980...",
            "....00000000...."
        }),
        // Agility · quill
        (new Color[]{new("123629"),new("176040"),new("289950"),new("71db63"),new("cafa85")},
        new[]{
            "............000.",
            ".....4...005550.",
            "........0544540.",
            "......055445430.",
            "..5..0554453320.",
            ".5650544453300..",
            "..5.0544532340..",
            "...0444533440...",
            "...045532200....",
            "..044a333430....",
            "..034933200..4..",
            "..0390230.......",
            "...9800....45...",
            "..98...2345.....",
            ".a8.............",
            "................"
        }),
        // Intellect · cut crystal
        (new Color[]{new("192a76"),new("2450b0"),new("2889e3"),new("47cdff"),new("acffff")},
        new[]{
            ".......5........",
            "......565....4..",
            "..4..56445......",
            "....5644445.....",
            "...566555445....",
            "..56452223545...",
            ".5644422223345..",
            "..54443221323...",
            "...544322123.4..",
            "....5432213.565.",
            ".....53213...4..",
            "..8...521...8...",
            "...9...5...9....",
            "....898.898.....",
            "......9a9.......",
            ".......8........"
        }),
        // Attack · longsword
        (new Color[]{new("5a322c"),new("47495f"),new("748199"),new("b1c9e1"),new("e8faff")},
        new[]{
            ".............99a",
            "............9559",
            "...........96529",
            "......9...96538.",
            ".........96538..",
            "........96538...",
            "...9...96538..9.",
            "..a98.96538.....",
            "...a996538..9...",
            "....a9938.......",
            ".....a99........",
            "....710a99......",
            "...810..a98.....",
            ".8910....9......",
            ".a90............",
            "................"
        }),
        // Defence · heater shield
        (new Color[]{new("16223b"),new("284367"),new("47739c"),new("77afcd"),new("bbdef4")},
        new[]{
            ".......a9.......",
            "....a9999999....",
            ".a9985545438998.",
            ".98544465333288.",
            ".98534465322288.",
            ".98433465321278.",
            ".98455566555478.",
            ".98444465444378.",
            ".88433465321278.",
            "..983346532178..",
            "..884346532178..",
            "...8834653218...",
            "....88365218....",
            ".....884318.....",
            "......9878......",
            ".......98......."
        })
    };

    readonly ImageTexture[] statTextures=new ImageTexture[StatGlyphs.Length];

    void StatIcon(int kind,Rect2 rect)
    {
        pen.DrawTextureRect(statTextures[kind]??=MakeStatTexture(kind),rect,false);
    }

    static ImageTexture MakeStatTexture(int kind)
    {
        const int side=20;
        var (ramp,rows)=StatGlyphs[kind];
        Color ink=new("0d090e"),shade=new("533024"),bronze=new("ae6530"),
            gold=new("edab4f"),glint=new("ffefad"),light=new("fffbe5");
        using var image=Image.CreateEmpty(side,side,false,Image.Format.Rgba8);
        for(int y=0;y<side;y++)
        for(int x=0;x<side;x++)
        {
            int dx=Mathf.Min(x,side-x-1),dy=Mathf.Min(y,side-y-1);
            Color color;
            if(dx+dy==0)color=Colors.Transparent;
            else if(dx==0 || dy==0)color=ink;
            else if(dx==1 || dy==1)
                color=dx==dy?glint:y==1?gold:x==1?bronze:shade;
            else
            {
                float glow=(dx+dy-4)/14f;
                color=rows[y-2][x-2] switch
                {
                    '.'=>ink.Lerp(kind==3?bronze:ramp[2],glow*.49f),
                    '0'=>ink,'6'=>light,'7'=>shade,'8'=>bronze,'9'=>gold,'a'=>glint,
                    var c=>ramp[c-'1']
                };
            }
            image.SetPixel(x,y,color);
        }
        // Keep hard pixel edges under the HUD's linear sampling at fractional scales.
        image.Resize(side*4,side*4,Image.Interpolation.Nearest);
        return ImageTexture.CreateFromImage(image);
    }
}

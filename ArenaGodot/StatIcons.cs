using Godot;
using System;
using V=Godot.Vector2;

public partial class Game
{
    // Each 4x4 plate is read left to right. Card IDs remain the IDs in saved runs.
    static readonly string[] IconSheets={
        "Blades","Fortune","Blood","Abyss","Trophies","Sorcery",
        "Arsenal","Passives","Conditions","ArtsI","ArtsII","ArtsIII",
        "Supplies","Relics","Market","Medals",
        "Favors","Pacts","RedNotes","Warrants"
    };
    readonly Texture2D[] iconTextures=new Texture2D[IconSheets.Length];
    const int StatStart=27, WeaponStart=96, SkillStart=104, PassiveStart=112, UltimateStart=120,
        TemperStart=128, ElementStart=136, ThreatIcon=142, BribeIcon=143, ArtStart=144,
        SupplyStart=192, GoodsStart=227, TitleStart=244, DebtIcon=253, GoldIcon=254, TicketIcon=255;

    // Perk slots 0, 1 and 10 were retired and now hold the limit, pouch and luck symbols.
    const int PerkStart=256, ContractStart=288, ForgedIcon=310, RepeatIcon=311, SignedIcon=312,
        DropStart=313, DoomIcon=316, TargetIcon=317, WagerIcon=318, ThrowIcon=319;
    static int OfferIcon(Run.Offer offer)=>offer.Kind switch
    {
        0=>CardIconIndex(offer.Arg),
        1=>ForgedIcon, 3=>ContractStart+offer.Arg, 4=>PerkStart+10, 5=>PerkStart,
        6=>PerkStart+1, 7=>PerkStart+offer.Arg, 8=>RepeatIcon, 9=>SignedIcon,
        _=>DebtIcon
    };

    static int CardIconIndex(int id)=>id switch
    {
        <23=>id,
        <Run.HighRoller=>32+id-23,
        <=Run.Cautious=>23+id-Run.HighRoller,
        _=>75+id-Run.Pain
    };

    Texture2D IconSheet(int index) =>
        iconTextures[index]??=GD.Load<Texture2D>($"res://Art/Icons/{IconSheets[index]}.png");

    // A small inset keeps neighbouring cells out of filtered thumbnails.
    static Rect2 IconRegion(int index,Texture2D sheet)
    {
        var size=sheet.GetSize()/4;
        return new Rect2(new V(index%4,index/4%4)*size,size).Grow(-size.X*.032f);
    }

    void PaintIcon(int index,Rect2 frame,Color trim,float alpha=1)
    {
        var sheet=IconSheet(index/16);
        float side=Math.Min(frame.Size.X,frame.Size.Y);
        float bevel=side>=64?3:side>=30?2:1;
        var square=new Rect2(frame.GetCenter()-V.One*(side*.5f),V.One*side);
        var inner=square.Grow(-bevel);
        pen.DrawRect(square,new Color("090609",alpha));
        pen.DrawTextureRectRegion(sheet,inner,IconRegion(index,sheet),new Color(1,1,1,alpha));
        var edge=square.Grow(-.5f);
        pen.DrawRect(edge,new Color(trim.Darkened(.32f),alpha),false,1);
        if(side<26)return;
        var light=new Color(trim.Lightened(.20f),alpha);
        pen.DrawLine(edge.Position,new V(edge.End.X,edge.Position.Y),light,1);
        pen.DrawLine(edge.Position,new V(edge.Position.X,edge.End.Y),new Color(trim,alpha),1);
        if(side<55)return;
        for(int i=0;i<4;i++)
        {
            var d=new V(i%2==0?1:-1,i<2?1:-1);
            var p=edge.GetCenter()-edge.Size*d*.5f;
            pen.DrawLine(p+new V(d.X*8,0),p+new V(0,d.Y*8),light,1.5f,true);
        }
    }

    void StatIcon(int kind,Rect2 rect)=>PaintIcon(StatStart+kind,rect,Brass);
}

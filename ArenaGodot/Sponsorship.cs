using System;

// Thrown goods beyond the first three: weapon coatings and tonics for whoever
// picks them up, and traps and bursts that hinder whoever they reach. Every
// effect ends with the match and is recorded as a pickup, so replays match.
public sealed partial class Fighter
{
    // A weapon coating overrides the fighter's own element. -1 for none.
    public int Coating { get; internal set; } = -1;
    public bool Frenzy { get; internal set; }
    public bool Guard { get; internal set; }
    public float Haste { get; internal set; }
    public float Root { get; internal set; }
    public float Blind { get; internal set; }
    public float Hex { get; internal set; }
    public float Slick { get; internal set; }

    internal void ClearGoods()
    {
        Coating = -1;
        Relic=-1;RelicUntil=0;Pressured=false;
        Frenzy = Guard = false;
        Haste = Root = Blind = Hex = Slick = 0;
    }

    internal void TickGoods(float dt)
    {
        Haste = Math.Max(0, Haste - dt);
        Root = Math.Max(0, Root - dt);
        Blind = Math.Max(0, Blind - dt);
        Hex = Math.Max(0, Hex - dt);
        Slick = Math.Max(0, Slick - dt);
        SyncStrength();
    }

    // On attribute days haste, the berserker's brew and the hilt are 민첩 points instead.
    internal float GoodsTempo => (!AttrRules && Haste > 0 ? 1.35f : 1) * (!AttrRules && Frenzy ? 1.3f : 1) * (Cheered > 0 ? 1.15f : 1) * (!AttrRules && Relic==Battle.RelicStart+6?1.4f:1);
    internal float GoodsMove => Root > 0 ? 0 : (!AttrRules && Haste > 0 ? 1.35f : 1) * (Slick > 0 ? .8f : 1);
}

public sealed partial class Battle
{
    public const int ItemKinds = 35;

    void SupplyMore(Fighter f, int item)
    {
        bool trap = item >= 10;
        switch (item)
        {
            case 3: f.Coating = 0; break;
            case 4: f.Coating = 2; break;
            case 5: f.Coating = 4; break;
            case 6: f.Haste = 8; break;
            case 7: f.Frenzy = true; break;
            case 8: f.Smoke = Math.Max(f.Smoke, 5); break;
            case 9: f.Guard = true; break;
            case 10: f.Root = Math.Max(f.Root, 2.5f); break;
            case 11: f.Ailments[5] = Math.Max(f.Ailments[5], 6); break;
            case 12: f.Slick = Math.Max(f.Slick, 7); break;
            case 13: Stagger(f, 1.2f); break;
            case 14: f.Hex = Math.Max(f.Hex, 8); break;
            case 15: f.Root = Math.Max(f.Root, 3); break;
            case 16: f.Blind = Math.Max(f.Blind, 4); break;
            default: SupplyNew(f, item); return;
        }
        OnEvent?.Invoke(f, f, trap ? "함정" : "후원품", item);
    }
}

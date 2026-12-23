using Godot;
using V=Godot.Vector2;

public partial class Game
{
    // Inventory art is independent of the projectile mesh held and thrown in the arena.
    void ItemIcon(int i,V center,float s)
    {
        if((uint)i>=Run.Items.Length)return;
        Color tint=Run.Hostile(i)?Red:i==0?Green:i is 1 or 3 or 4 or 5?Yellow:Cyan;
        PaintIcon(SupplyStart+i,new Rect2(center-V.One*(s*.5f),V.One*s),tint);
    }
    void GoodBottle(int id,V bottom,float h,float alpha=1)
    {
        float side=h*.87f;
        PaintIcon(GoodsStart+id,new Rect2(bottom-new V(side*.5f,side),V.One*side),Brass,alpha);
    }
}

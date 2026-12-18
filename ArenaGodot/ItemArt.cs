using Godot;
using System;
using V=Godot.Vector2;

// Portraits of the thrown goods, rendered once from their own 3D models so the
// slots, shop and tooltips show exactly what flies across the arena.
public partial class Game
{
    Texture2D[] itemArt;

    void InitItemArt()
    {
        itemArt=new Texture2D[Run.Items.Length];
        for(int i=0;i<itemArt.Length;i++)
        {
            var view=new SubViewport{Size=new Vector2I(160,160),TransparentBg=true,OwnWorld3D=true,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Once,Msaa3D=Viewport.Msaa.Msaa4X};
            AddChild(view);
            var model=hand.MakeProjectile(i);
            model.Rotation=new Vector3(.32f,-.55f,Run.Hostile(i)?.12f:-.18f);
            if(i is 1 or 3 or 4 or 5)model.Rotation=new Vector3(.2f,-.4f,-.62f);
            if(i==10)model.Rotation=new Vector3(.75f,.3f,0);
            view.AddChild(model);
            var eye=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=.82f,Position=new Vector3(0,0,2),Current=true};
            view.AddChild(eye);
            itemArt[i]=view.GetTexture();
        }
    }

    // A slot portrait on a dark plate, tinted by what the item does.
    void ItemIcon(int i,V center,float s)
    {
        if(i<0 || i>=Run.Items.Length)return;
        Color tint=Run.Hostile(i)?Red:i==0?Green:i is 1 or 3 or 4 or 5?Yellow:Cyan;
        var plate=new Rect2(center-new V(s,s)*.5f,new V(s,s));
        pen.DrawRect(plate,Ink);
        pen.DrawRect(plate,new Color(tint,.16f));
        if(itemArt?[i]!=null)pen.DrawTextureRect(itemArt[i],plate.Grow(s*.08f),false);
        pen.DrawRect(plate,new Color(tint,.85f),false,2);
    }
}

using Godot;
using System.Linq;

// Opt-in model sheet: --lookbook=<folder> renders every look in pages of
// six, saves PNGs and quits. Normal sessions never touch this.
public partial class Game
{
    string lookBook;
    int bookPage=-1, bookFrame;
    Gladiator[] bookBodies;
    Label3D[] bookLabels;
    Battle bookBattle;
    bool InitLookBook()
    {
        var flag=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--lookbook="));
        if(flag==null) return false;
        lookBook=flag[11..];
        System.IO.Directory.CreateDirectory(lookBook);
        Visible=false;
        foreach(var a in actors) a.Show(false);
        bookBattle=new Battle(7);
        bookBodies=new Gladiator[6];
        bookLabels=new Label3D[6];
        for(int i=0;i<6;i++)
        {
            arena.AddChild(bookBodies[i]=new Gladiator{Name="Book"+i});
            arena.AddChild(bookLabels[i]=new Label3D{Font=font,FontSize=48,PixelSize=.0035f,OutlineSize=14,
                Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,NoDepthTest=true});
        }
        cam.Position=new(0,1.8f,10.6f);
        cam.LookAt(new Vector3(0,.95f,0));
        return true;
    }
    void ShowBookPage(int page)
    {
        for(int i=0;i<6;i++)
        {
            int look=page*6+i;
            bool on=look<FighterLooks.All.Length;
            bookBodies[i].Visible=bookLabels[i].Visible=on;
            if(!on) continue;
            var d=FighterLooks.All[look];
            int kind=d.Kinds[(page+i)%d.Kinds.Length]-'0';
            var f=bookBattle.Fighters.Find(x=>x.Kind==kind);
            f.Look=look;
            f.Species=d.Species;
            bookBodies[i].Build(f);
            var p=new Vector3((i-2.5f)*1.62f,0,0);
            bookBodies[i].Position=p;
            bookBodies[i].Rotation=new(0,i%2==0?.75f:-.12f*(i-2.5f),0);
            bookLabels[i].Position=p+new Vector3(0,-.2f,.6f);
            bookLabels[i].Text=(look+1)+". "+d.Species;
        }
    }
    void StepLookBook()
    {
        if(bookFrame++%8!=0) return;
        if(bookPage>=0)
        {
            RenderingServer.ForceDraw(false);
            using var image=GetViewport().GetTexture().GetImage();
            image.SavePng(System.IO.Path.Combine(lookBook,$"looks-{bookPage+1}.png"));
        }
        bookPage++;
        if(bookPage*6>=FighterLooks.All.Length){ GetTree().Quit(); return; }
        ShowBookPage(bookPage);
    }
}

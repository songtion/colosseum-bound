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
    int[] bookLooks;
    bool bookClose;
    bool InitLookBook()
    {
        var flag=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--lookbook="));
        if(flag==null) return false;
        lookBook=flag[11..];
        // --lookbook-fem-slaves keeps only enslaved women, shot closer.
        bool slaves=OS.GetCmdlineUserArgs().Contains("--lookbook-fem-slaves");
        bookLooks=Enumerable.Range(0,FighterLooks.All.Length).Where(i=>!slaves ||
            (FighterLooks.All[i].Fem && FighterLooks.All[i].Has(LookMark.Shackles))).ToArray();
        System.IO.Directory.CreateDirectory(lookBook);
        Visible=false;
        foreach(var a in actors) a.Show(false);
        bookBattle=new Battle(7);
        bookBodies=new Gladiator[6];
        bookLabels=new Label3D[6];
        for(int i=0;i<6;i++)
        {
            arena.AddChild(bookBodies[i]=new Gladiator{Name="Book"+i});
            arena.AddChild(bookLabels[i]=new Label3D{Font=font,FontSize=34,PixelSize=.0035f,OutlineSize=14,
                Billboard=BaseMaterial3D.BillboardModeEnum.Enabled,NoDepthTest=true});
        }
        bookClose=OS.GetCmdlineUserArgs().Contains("--lookbook-close");
        cam.Position=bookClose?new(0,1.62f,5.4f):new(0,1.8f,10.6f);
        cam.LookAt(bookClose?new Vector3(0,1.42f,0):new Vector3(0,.95f,0));
        return true;
    }
    void ShowBookPage(int page)
    {
        for(int i=0;i<6;i++)
        {
            int slot=page*6+i;
            bool on=slot<bookLooks.Length;
            bookBodies[i].Visible=bookLabels[i].Visible=on;
            if(!on) continue;
            int look=bookLooks[slot];
            var d=FighterLooks.All[look];
            int kind=d.Kinds[(page+i)%d.Kinds.Length]-'0';
            var f=bookBattle.Fighters.Find(x=>x.Kind==kind);
            f.Look=look;
            f.Species=d.Species;
            bookBodies[i].Build(f);
            var p=new Vector3((i-2.5f)*(bookClose?.95f:1.62f),0,0);
            bookBodies[i].Position=p;
            bookBodies[i].Rotation=new(0,bookClose?0:i%2==0?.75f:-.12f*(i-2.5f),0);
            bookLabels[i].Position=p+(bookClose?new Vector3(0,.95f,.6f):new Vector3(0,-.2f,.6f));
            bookLabels[i].Text=(look+1)+". "+d.Species;
            bookLabels[i].FontSize=bookClose?22:34;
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
        if(bookPage*6>=bookLooks.Length){ GetTree().Quit(); return; }
        ShowBookPage(bookPage);
    }
}

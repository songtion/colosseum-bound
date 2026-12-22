using Godot;
using System;
using System.Collections.Generic;
using V3=Godot.Vector3;

// The lender's papers as real sheets in the room. Each prop has its own small
// viewport where the usual 2D page is painted, shown on a quad that lies on
// the modelled desk or rises towards the eye.
public partial class Game
{
    sealed class Sheet3D
    {
        public SubViewport View;
        public PageCanvas Canvas;
        public MeshInstance3D Quad;
        public DeskProp Prop;
    }
    readonly Dictionary<int,Sheet3D> papers=new();

    Sheet3D SheetFor(DeskProp p)
    {
        int key=PropKey(p);
        if(papers.TryGetValue(key,out var paper) && paper.View.Size==new Vector2I((int)p.Px,(int)p.Py))return paper;
        if(paper!=null){paper.View.QueueFree();paper.Quad.QueueFree();}
        paper=new Sheet3D{Prop=p};
        paper.View=new SubViewport{Size=new Vector2I((int)p.Px,(int)p.Py),TransparentBg=true,Disable3D=true,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        paper.Canvas=new PageCanvas();
        var own=paper;
        paper.Canvas.Paint=c=>PaintSheet(c,own);
        paper.View.AddChild(paper.Canvas);
        AddChild(paper.View);
        var mat=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoTexture=paper.View.GetTexture(),Transparency=BaseMaterial3D.TransparencyEnum.AlphaScissor,
            AlphaScissorThreshold=.3f,CullMode=BaseMaterial3D.CullModeEnum.Back,
            TextureFilter=BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic};
        // Writing on the modelled scroll needs soft edges; it brings no paper of its own.
        if(p.Kind==PContract && HeroModels.Enabled)mat.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
        paper.Quad=new MeshInstance3D{Mesh=new QuadMesh{Size=Vector2.One},MaterialOverride=mat,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        cellar.AddChild(paper.Quad);
        papers[key]=paper;
        return paper;
    }

    void PaintSheet(PageCanvas c,Sheet3D paper)
    {
        if(!DeskLive)return;
        var keep=pen;
        pen=c;
        try
        {
            var p=paper.Prop;
            bool hot=PropKey(p)==hotProp;
            switch(p.Kind)
            {
                case PLedger: DrawLedgerBook(hot);break;
                case PBundle: DrawBundle(hot);break;
                case PBox: DrawPawnBox(hot);break;
                case PNote: DrawNote(p.Index,hot);break;
                case PCard: DrawDeskCard(p.Index,hot);break;
                case PSlip: DrawSlip(hot);break;
                case PContract: DrawContract();break;
            }
        }
        finally{pen=keep;}
    }

    void UpdatePapers()
    {
        var live=new HashSet<int>();
        DeskProp? contract=null;
        if(DeskLive && cellar!=null)
        {
            int order=0;
            foreach(var p in DeskProps())
            {
                var paper=SheetFor(p);
                paper.Prop=p;
                live.Add(PropKey(p));
                if(p.Kind==PContract)contract=p;
                var (c,x,u)=PropFrame(p);
                var n=x.Cross(u).Normalized();
                // Later (higher) papers sit a hair above earlier ones.
                paper.Quad.Transform=new Transform3D(new Basis(x*p.W,u*p.D,n),c+n*(.002f+.0015f*order++));
                paper.Quad.Visible=true;
                var mat=(StandardMaterial3D)paper.Quad.MaterialOverride;
                mat.RenderPriority=order;
                // Papers held up towards the eye are never hidden by the room.
                mat.NoDepthTest=Lift(p)>.04f;
                paper.Canvas.QueueRedraw();
            }
        }
        ShowContract(contract);
        foreach(var (key,paper) in papers)
            if(!live.Contains(key))paper.Quad.Visible=false;
    }
    void ClearPapers()
    {
        foreach(var paper in papers.Values){paper.View.QueueFree();if(IsInstanceValid(paper.Quad))paper.Quad.QueueFree();}
        papers.Clear();
    }
}

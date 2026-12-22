using Godot;
using System;
using System.Collections.Generic;
using static System.MathF;
using V=Godot.Vector3;
using V2=Godot.Vector2;

public partial class Cellar
{
    readonly List<Transform3D> hoard=new(), cups=new();
    static ShaderMaterial furnish;
    /// <summary>Painted finish under the cellar's lamps, for things that do not breathe.</summary>
    public static ShaderMaterial Furnish()
    {
        if(furnish==null){ furnish=HeroModels.Finish(); furnish.SetShaderParameter("cellar",2f); }
        return furnish;
    }
    public MeshInstance3D RollButton, Arm;
    void Money(V at,float r,float tilt=0,float spin=0)
        =>hoard.Add(new Transform3D((new Basis(V.Up,spin)*new Basis(V.Right,tilt)).Scaled(V.One*r),at+V.Up*(r*.17f*Cos(tilt)+r*Abs(Sin(tilt))*.9f)));
    /// <summary>A leaning stack: no two coins sit quite true.</summary>
    void Stack(V at,int n,float r)
    {
        float dx=0,dz=0;
        for(int i=0;i<n;i++){ dx+=R(-.05f,.05f)*r; dz+=R(-.05f,.05f)*r; Money(at+P(dx,i*r*.345f,dz),r*R(.96f,1.04f),0,R(0,Tau)); }
        if(rng.NextSingle()<.4f)Money(at+P(dx+r*.2f,n*r*.345f,dz),r,.35f,R(0,Tau));
    }
    /// <summary>A heap poured on the floor or the desk.</summary>
    void Heap(V at,float reach,float tall,int n,float r)
    {
        for(int i=0;i<n;i++)
        {
            float u=Sqrt((i+.5f)/n),a=i*2.39996f+R(-.2f,.2f),h=tall*(1-u)*(1-u*.3f); var flat=P(Cos(a)*u*reach,0,Sin(a)*u*reach*.8f);
            Money(at+flat+Y*(h*R(.86f,1)),r*R(.92f,1.08f),R(.05f,.75f)*(h>.02f?1:.25f),R(0,Tau));
        }
    }
    void CommitMoney()
    {
        if(hoard.Count==0)return;
        void Many(ArrayMesh mesh,List<Transform3D> at)
        {
            var many=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=mesh,InstanceCount=at.Count}; for(int i=0;i<at.Count;i++)many.SetInstanceTransform(i,at[i]);
            AddChild(new MultiMeshInstance3D{Multimesh=many,MaterialOverride=Furnish(),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        Many(Treasure.SmallCoin(),hoard);if(cups.Count>0)Many(Treasure.Goblet(),cups);hoard.Clear();cups.Clear();
    }
    MeshInstance3D Put(ArrayMesh mesh,V at,float turn=0,Node3D on=null)
    {
        var m=new MeshInstance3D{Mesh=mesh,MaterialOverride=Furnish(),Position=at,Rotation=P(0,turn,0),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off}; (on??this).AddChild(m); return m;
    }
    void SlotIdol()
    {
        var at=P(-5.25f,0,-.8f); var root=Put(Treasure.Machine(),at,PI*.5f);
        RollButton=Put(Treasure.Button(),P(.763f,1.386f,.836f),0,root); Arm=Put(Treasure.Lever(),P(1.235f,1.05f,.30f),0,root);
        // Tribute left on its head and at its feet.
        V On(float x,float y,float z)=>at+new Basis(Y,PI*.5f)*P(x,y,z);
        Heap(On(-.1f,2.75f,.1f),.72f,.20f,70,.062f);cups.Add(new Transform3D(new Basis(Z,.5f).Scaled(V.One*.8f),On(.45f,2.78f,.35f)));
        foreach(int q in new[]{-1,1}){ Heap(On(q*1.30f,0,.85f),.42f,.13f,52,.055f);Stack(On(q*1.55f,0,.45f),7,.055f); }
        cups.Add(new Transform3D(new Basis(X,1.35f),On(-1.15f,.11f,1.05f)));
    }
}

/// <summary>What the machine has in stock, standing behind its teeth.</summary>
public partial class VendorStock : Node3D
{
    sealed class Bay { public MeshInstance3D Good; public int Item=-1; public float Lift,Turn; }
    readonly Bay[] bays=new Bay[5];
    readonly SponsorHand hand;
    public VendorStock(SponsorHand hand){ this.hand=hand; Position=new V(-5.25f,0,-.8f); Rotation=new V(0,PI*.5f,0); }
    /// <summary>Bay 0-2: sponsor goods on the middle shelf. 3-4: black market below.</summary>
    public void Set(int bay,int item,float x,float shelf,bool hot,float dt)
    {
        var b=bays[bay]??=new Bay();
        if(item<0){ if(b.Good!=null)b.Good.Visible=false; return; }
        if(b.Item!=item)
        {
            b.Good?.QueueFree();b.Item=item;b.Turn=0;
            b.Good=bay<3?(MeshInstance3D)hand.MakeProjectile(item):new MeshInstance3D{Mesh=Treasure.Drink(item),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            b.Good.MaterialOverride=Cellar.Furnish();AddChild(b.Good);
        }
        b.Good.Visible=true;b.Lift+=((hot?1:0)-b.Lift)*(1-Exp(-13*dt));b.Turn=hot?b.Turn+dt*1.8f:Mathf.LerpAngle(b.Turn,0,1-Exp(-6*dt));
        var box=b.Good.Mesh.GetAabb();float high=bay<3?.225f:.315f,wide=bay<3?.33f:.27f,fit=Min(high/Max(.01f,box.Size.Y),wide/Max(.01f,Max(box.Size.X,box.Size.Z)));
        var turn=new Basis(V.Up,-.3f+b.Turn);var mid=box.GetCenter();
        // Sponsor goods stand as high as the top of their name plate.
        b.Good.Transform=new Transform3D(turn.Scaled(V.One*fit),turn*(new V(-mid.X,-box.Position.Y,-mid.Z)*fit)+new V(x,shelf+(bay<3?.108f:.044f)+.022f*b.Lift,.70f));
    }
}

public partial class Game
{
    // ---- sprites taken from the models ----
    /// <summary>One sheet of small pictures of 3D models, photographed once and kept with mipmaps.</summary>
    sealed class Sheet3
    {
        SubViewport view; ImageTexture art; readonly int cols; readonly V2 cell; int wait=3;
        public Sheet3(Node host,int count,int cols,Vector2I cell,Func<int,Node3D> pose)
        {
            this.cols=cols;this.cell=cell;int rows=(count+cols-1)/cols;float aspect=(float)cell.X/cell.Y;
            view=new SubViewport{Size=new Vector2I(cols*cell.X,rows*cell.Y),TransparentBg=true,OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Once,Msaa3D=Viewport.Msaa.Msaa4X};host.AddChild(view);
            for(int i=0;i<count;i++){ var spot=new Node3D{Position=new V((i%cols-(cols-1)*.5f)*aspect,(rows-1)*.5f-i/cols,0)};spot.AddChild(pose(i));view.AddChild(spot); }
            view.AddChild(new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=rows,Position=new V(0,0,3),Current=true});
        }
        public void Tick()
        {
            if(art!=null || --wait>0)return;
            var im=view.GetTexture().GetImage();if(showShots)im.SavePng($"user://sheet-{im.GetWidth()}.png");im.GenerateMipmaps();art=ImageTexture.CreateFromImage(im);view.QueueFree();view=null;
        }
        public bool Ready=>art!=null;
        public void Draw(CanvasItem pen,int i,Rect2 to,Color tint)=>pen.DrawTextureRectRegion(art,to,new Rect2(new V2(i%cols,i/cols)*cell,cell),tint);
    }
    const int CoinTurns=16, CoinRests=8;
    Sheet3 coinArt, drinkArt;
    static MeshInstance3D Shown(ArrayMesh m)=>new(){Mesh=m,MaterialOverride=Gladiator.PartFinish(),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
    void InitTreasure()
    {
        var coin=Treasure.Coin();
        // Sixteen steps of a spin, then eight ways of lying in a heap.
        coinArt=new Sheet3(this,CoinTurns+CoinRests,8,new Vector2I(112,112),i=>
        {
            var m=Shown(coin);
            m.Basis=i<CoinTurns?new Basis(V.Up,PI*i/CoinTurns)*new Basis(V.Right,.10f):new Basis(V.Right,-.92f+.13f*(i%3))*new Basis(V.Up,.38f*Sin(i*2.1f))*new Basis(V.Back,i*.9f);
            return m;
        });
        drinkArt=new Sheet3(this,Run.Goods.Length,6,new Vector2I(192,256),i=>
        {
            var mesh=Treasure.Drink(i);var box=mesh.GetAabb();float fit=Min(.90f/box.Size.Y,.68f/Max(box.Size.X,box.Size.Z*.8f));
            var root=new Node3D{Position=new V(0,-.46f,0)};var m=Shown(mesh);m.Basis=(new Basis(V.Right,.10f)*new Basis(V.Up,-.32f)).Scaled(V.One*fit);m.Position=new V(-box.GetCenter().X*fit,-box.Position.Y*fit,0);root.AddChild(m);return root;
        });
    }
    /// <summary>A coin turned by `turn` radians, radius r.</summary>
    void SpinCoin(V2 p,float r,float turn)
    {
        if(coinArt is not {Ready:true}){FlatCoin(p,r);return;}
        float s=r*1.12f/.44f;coinArt.Draw(pen,Mathf.PosMod((int)MathF.Round(turn/PI*CoinTurns),CoinTurns),new Rect2(p-new V2(s,s)*.5f,new V2(s,s)),new Color(1.25f,1.22f,1.15f));
    }
    void LyingCoin(V2 p,float r,int pose)
    {
        if(coinArt is not {Ready:true}){FlatCoin(p,r);return;}
        float s=r*1.12f/.44f;coinArt.Draw(pen,CoinTurns+Mathf.PosMod(pose,CoinRests),new Rect2(p-new V2(s,s)*.5f,new V2(s,s)),new Color(1.25f,1.22f,1.15f));
    }
    // ---- the purse ----
    /// <summary>Everything owned lies in the purse: the richer, the deeper the heap.</summary>
    void DrawHoard()
    {
        if(coinArt is not {Ready:true} || run==null)return;
        int gold=Math.Max(0,phase==Phase.Shop?CashNumber:run.Gold);if(gold==0)return;
        int n=Math.Min(150,4+(int)(MathF.Sqrt(gold)*2.6f));float full=n/150f,tall=12+54*full,half=70+92*Math.Min(1,full*2.4f);
        for(int i=0;i<n;i++)
        {
            // Back rows first, so the front ones overlap them.
            float row=(float)i/n,x=((i*.6180339f)%1)*2-1,y=862-tall*(1-x*x)*(1-row)-3*((i*7)%3);
            LyingCoin(new V2(1386+x*half,y),10+(i*5)%4,i*3+(int)(row*5));
        }
    }

    // ---- the machine's stock ----
    VendorStock stockModels; Cellar stockCellar;
    void TickStock(float dt)
    {
        coinArt?.Tick();drinkArt?.Tick();
        if(cellar==null || run==null || !HeroModels.Enabled || !cellar.Visible)return;
        if(stockCellar!=cellar){cellar.AddChild(stockModels=new VendorStock(hand));stockCellar=cellar;}
        bool near=phase==Phase.Shop && station==Station.Machine;var stock=run.ItemStock;
        for(int j=0;j<3;j++)
        {
            int item=j<stock.Length?stock[j]:-1;if(item>=0 && run.Inventory[item]>0)item=-1;
            stockModels.Set(j,item,SlotX(1,j),ShelfY(1),near && item>=0 && GoodsBtn(j).HasPoint(mouse),dt);
        }
        for(int j=0;j<2;j++)
        {
            int id=j<run.GoodsSale.Length?run.GoodsSale[j]:-1;
            stockModels.Set(3+j,id,SlotX(0,j)-ColW(0)*.23f,ShelfY(0),near && id>=0 && BlackBtn(j).HasPoint(mouse),dt);
        }
        if(cellar.RollButton is {} b)
        {
            bool down=near && RefreshBtn.HasPoint(mouse) && run.Gold>=run.ShuffleCost;float z=down?(Input.IsMouseButtonPressed(MouseButton.Left)?.812f:.824f):.836f;
            b.Position=new V(.763f,1.386f,Mathf.Lerp(b.Position.Z,z,1-Exp(-22*dt)));
        }
        if(cellar.Arm is {} arm)arm.Rotation=new V(reelAge<.45f?1.1f*Sin(PI*reelAge/.45f):0,0,0);
    }
}

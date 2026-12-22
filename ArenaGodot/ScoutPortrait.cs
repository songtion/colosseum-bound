using Godot;

// The inspector and the arena share the same head, clothing and shoulder
// meshes. Cache a neutral bust when the roster is built, before combat poses.
public partial class Gladiator
{
    static readonly int[] PortraitParts={Chest,Head,Cape,Arm,Arm+SideStride};
    SubViewport portraitView;
    MeshInstance3D[] portraitBones;
    Camera3D portraitCamera;
    public Texture2D Portrait=>portraitView?.GetTexture();

    public void RefreshPortrait()
    {
        if(portraitView==null)
        {
            portraitView=new SubViewport
            {
                Size=new Vector2I(168,168),TransparentBg=true,OwnWorld3D=true,
                Msaa3D=Viewport.Msaa.Msaa4X
            };
            AddChild(portraitView);
            portraitCamera=new Camera3D{Projection=Camera3D.ProjectionType.Orthogonal,Size=.83f,Current=true};
            portraitView.AddChild(portraitCamera);
            var metal=new ShaderMaterial{Shader=finish.Shader};
            metal.SetShaderParameter("reaction",new Vector3(0,.54f,0));
            portraitBones=new MeshInstance3D[PortraitParts.Length];
            for(int i=0;i<portraitBones.Length;i++)
            {
                portraitBones[i]=new MeshInstance3D{MaterialOverride=metal};
                portraitView.AddChild(portraitBones[i]);
            }
        }
        for(int i=0;i<portraitBones.Length;i++)
        {
            var source=bones[PortraitParts[i]];
            portraitBones[i].Mesh=source.Mesh;
            if(painted!=null) portraitBones[i].MaterialOverride=PortraitPaint();
            portraitBones[i].Transform=source.Transform;
        }
        PortraitExtras();
        var target=bones[Head].Position-Vector3.Up*.045f;
        portraitCamera.Position=target+new Vector3(-.69f,.13f,2.3f);
        portraitCamera.LookAt(target);
        portraitView.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
    }
}

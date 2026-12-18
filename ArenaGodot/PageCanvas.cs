using Godot;
using System;

// A 2D page rendered into its own viewport, so the desk's papers can be real
// textured quads in the 3D room with correct perspective.
public partial class PageCanvas : Node2D
{
    public Action<PageCanvas> Paint;
    public override void _Draw() => Paint?.Invoke(this);
}

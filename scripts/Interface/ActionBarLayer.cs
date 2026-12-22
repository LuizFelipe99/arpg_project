using Godot;

namespace ArpgBase.Interface;

public partial class ActionBarLayer : Node2D
{
    private Action<CanvasItem> _paint = static _ => { };

    public void Initialize(Action<CanvasItem> paint)
    {
        _paint = paint;
    }

    public override void _Draw()
    {
        _paint(this);
    }
}

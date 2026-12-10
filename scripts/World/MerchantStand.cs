using Godot;

namespace ArpgBase.World;

public partial class MerchantStand : Interactable
{
    private const float FramesPerSecond = 5f;

    [Export] private Sprite2D _body = null!;

    public override void _Process(double delta)
    {
        base._Process(delta);
        _body.Frame = (int)(ElapsedSeconds * FramesPerSecond) % _body.Hframes;
    }
}

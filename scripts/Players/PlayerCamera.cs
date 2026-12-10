using Godot;

namespace ArpgBase.Players;

public partial class PlayerCamera : Camera2D
{
    public void ConfigureLimits(Rect2 bounds)
    {
        LimitLeft = (int)bounds.Position.X;
        LimitTop = (int)bounds.Position.Y;
        LimitRight = (int)bounds.End.X;
        LimitBottom = (int)bounds.End.Y;
    }
}

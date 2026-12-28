using Godot;

namespace ArpgBase.Players.Motions;

public sealed class HeroFacing
{
    private const float ViewAngle = Mathf.Pi / 4f;
    private const float TurnMargin = 0.1f;

    public HeroView View { get; private set; }

    public bool IsFlipped => View.IsMirrored;

    public Vector2 Direction => Vector2.FromAngle(Mathf.Pi / 2f - Yaw);

    private float Yaw => View.Index * ViewAngle * (IsFlipped ? -1f : 1f);

    public void Face(Vector2 direction)
    {
        if (direction.IsZeroApprox())
        {
            return;
        }

        var yaw = Mathf.AngleDifference(direction.Angle(), Mathf.Pi / 2f);
        if (Mathf.Abs(Mathf.AngleDifference(Yaw, yaw)) <= ViewAngle / 2f + TurnMargin)
        {
            return;
        }

        var viewIndex = Mathf.RoundToInt(Mathf.Abs(yaw) / ViewAngle);
        View = new HeroView(viewIndex, yaw < 0f && viewIndex is > 0 and < HeroView.Count - 1);
    }
}

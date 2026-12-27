using Godot;

namespace ArpgBase.Combat.Visuals;

public sealed record OrbitStyle(int Count, float Scale, bool IsUpright, float HeroTurnRatio, float TurnSpeed)
{
    public required Action<CanvasItem> PaintPiece { get; init; }

    public float FindTurn(EffectMoment moment)
    {
        return HeroTurnRatio > 0f ? moment.Angle * HeroTurnRatio : moment.ElapsedSeconds * TurnSpeed;
    }
}

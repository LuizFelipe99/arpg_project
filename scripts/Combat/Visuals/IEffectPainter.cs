using Godot;

namespace ArpgBase.Combat.Visuals;

public interface IEffectPainter
{
    void Paint(CanvasItem canvas, EffectMoment moment);
}

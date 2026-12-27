using ArpgBase.Combat;
using ArpgBase.Combat.Visuals;
using Godot;

namespace ArpgBase.Players.Motions;

public partial class CastSigil : Node2D
{
    private const float Opacity = 0.9f;

    private ElementPalette _palette;
    private float _strength;
    private float _elapsedSeconds;

    public void Show(ElementPalette palette)
    {
        _palette = palette;
    }

    public void Advance(float strength, float elapsedSeconds)
    {
        if (strength <= 0f && _strength <= 0f)
        {
            return;
        }

        _strength = strength;
        _elapsedSeconds += elapsedSeconds;
        SelfModulate = new Color(1f, 1f, 1f, Opacity * strength);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_strength <= 0f)
        {
            return;
        }

        SigilPainter.Paint(this, _palette, _elapsedSeconds, _strength);
    }
}

using ArpgBase.Combat.Visuals;
using Godot;

namespace ArpgBase.Players.Motions;

public partial class WeaponTrail : Node2D
{
    private const int SampleCount = 9;
    private const int StepsPerSample = 3;
    private const float Opacity = 0.3f;
    private const float InnerRatio = 0.45f;
    private const float MinimumSweep = 0.02f;
    private const float GlowRadius = 34f;
    private const float GlowOpacity = 0.6f;

    private readonly List<Sample> _samples = [];
    private Color _color = Colors.White;
    private Color _glowColor = Colors.White;
    private Vector2 _tip;
    private float _glowStrength;

    public void Tint(Color color)
    {
        _color = color;
    }

    public void TintGlow(Color color)
    {
        _glowColor = color;
    }

    public void Glow(Vector2 tip, float strength)
    {
        if (strength <= 0f && _glowStrength <= 0f)
        {
            return;
        }

        _tip = tip;
        _glowStrength = strength;
        QueueRedraw();
    }

    public void Record(Vector2 hand, float angle, float reach, bool isActive)
    {
        if (!isActive)
        {
            Shorten();
            return;
        }

        _samples.Insert(0, new Sample(hand, angle, reach));
        if (_samples.Count > SampleCount)
        {
            _samples.RemoveAt(_samples.Count - 1);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_glowStrength > 0f)
        {
            SoftMeshes.DrawGlow(
                this, _tip, GlowRadius * (0.6f + 0.4f * _glowStrength), new Color(_glowColor, GlowOpacity * _glowStrength));
        }

        for (var sampleIndex = 0; sampleIndex < _samples.Count - 1; sampleIndex++)
        {
            DrawSweep(sampleIndex);
        }
    }

    private void Shorten()
    {
        if (_samples.Count == 0)
        {
            return;
        }

        _samples.RemoveAt(_samples.Count - 1);
        QueueRedraw();
    }

    private void DrawSweep(int sampleIndex)
    {
        var newer = _samples[sampleIndex];
        var older = _samples[sampleIndex + 1];
        if (Mathf.Abs(Mathf.AngleDifference(older.Angle, newer.Angle)) < MinimumSweep)
        {
            return;
        }

        for (var stepIndex = 0; stepIndex < StepsPerSample; stepIndex++)
        {
            var startAge = sampleIndex + (float)stepIndex / StepsPerSample;
            var endAge = sampleIndex + (stepIndex + 1f) / StepsPerSample;
            var start = Blend(newer, older, startAge - sampleIndex);
            var end = Blend(newer, older, endAge - sampleIndex);
            DrawQuad(start, FadeAt(startAge), end, FadeAt(endAge));
        }
    }

    private static float FadeAt(float age) => 1f - age / (SampleCount - 1);

    private void DrawQuad(Sample start, float startFade, Sample end, float endFade)
    {
        var startColor = new Color(_color, Opacity * startFade);
        var endColor = new Color(_color, Opacity * endFade);
        DrawPrimitive(
            [start.Tip, end.Tip, end.PointAt(ThinOut(endFade)), start.PointAt(ThinOut(startFade))],
            [startColor, endColor, new Color(endColor, 0f), new Color(startColor, 0f)],
            []);
    }

    private static float ThinOut(float fade) => Mathf.Lerp(1f, InnerRatio, fade);

    private static Sample Blend(Sample newer, Sample older, float ratio)
    {
        return new Sample(
            newer.Hand.Lerp(older.Hand, ratio),
            Mathf.LerpAngle(newer.Angle, older.Angle, ratio),
            Mathf.Lerp(newer.Reach, older.Reach, ratio));
    }

    private readonly record struct Sample(Vector2 Hand, float Angle, float Reach)
    {
        public Vector2 Tip => PointAt(1f);

        public Vector2 PointAt(float ratio) => Hand + Vector2.FromAngle(Angle) * Reach * ratio;
    }
}

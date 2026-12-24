using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Spells;

public partial class LeapTrail : Node2D
{
    private const float CopySpacing = 24f;
    private const float FadeSeconds = 0.26f;
    private const float Opacity = 0.26f;
    private const float TintStrength = 0.45f;

    private readonly List<FadingCopy> _copies = [];
    private Player _hero = null!;
    private Color _tint;
    private Vector2 _lastCopyPosition;

    public void Initialize(Player hero, ElementPalette palette)
    {
        _hero = hero;
        _tint = Colors.White.Lerp(palette.Main, TintStrength);
        _lastCopyPosition = hero.GlobalPosition;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsInstanceValid(_hero) || !_hero.IsLeaping)
        {
            return;
        }

        if (_lastCopyPosition.DistanceTo(_hero.GlobalPosition) < CopySpacing)
        {
            return;
        }

        AddCopy();
        _lastCopyPosition = _hero.GlobalPosition;
    }

    public override void _Process(double delta)
    {
        foreach (var copy in _copies)
        {
            copy.RemainingSeconds -= (float)delta;
            copy.Sprite.SelfModulate = new Color(_tint, Mathf.Max(0f, Opacity * copy.RemainingSeconds / FadeSeconds));
        }

        foreach (var copy in _copies.Where(copy => copy.RemainingSeconds <= 0f))
        {
            copy.Sprite.QueueFree();
        }

        _copies.RemoveAll(copy => copy.RemainingSeconds <= 0f);
        if (_copies.Count == 0 && (!IsInstanceValid(_hero) || !_hero.IsLeaping))
        {
            QueueFree();
        }
    }

    private void AddCopy()
    {
        var sprite = (Sprite2D)_hero.BodySprite.Duplicate();
        sprite.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        AddChild(sprite);
        sprite.GlobalPosition = _hero.GlobalPosition + _hero.BodySprite.Position;
        sprite.SelfModulate = new Color(_tint, Opacity);
        _copies.Add(new FadingCopy(sprite, FadeSeconds));
    }

    private sealed class FadingCopy(Sprite2D sprite, float seconds)
    {
        public Sprite2D Sprite { get; } = sprite;

        public float RemainingSeconds { get; set; } = seconds;
    }
}

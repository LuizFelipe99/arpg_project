using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public partial class FlickerTrail : Node2D
{
    private const float CopySpacing = 16f;

    private readonly List<FadingCopy> _copies = [];
    private Player _hero = null!;
    private FlickerTuning _tuning = null!;
    private int _flickerId;
    private Vector2 _previousPosition;
    private Vector2 _currentPosition;
    private Vector2 _lastCopyPosition;

    public void Initialize(Player hero, int flickerId, FlickerTuning tuning)
    {
        _hero = hero;
        _flickerId = flickerId;
        _tuning = tuning;
        _previousPosition = hero.GlobalPosition;
        _currentPosition = hero.GlobalPosition;
        _lastCopyPosition = hero.GlobalPosition;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsHeroFlickering())
        {
            return;
        }

        _previousPosition = _currentPosition;
        _currentPosition = _hero.GlobalPosition;
    }

    public override void _Process(double delta)
    {
        FadeCopies((float)delta);
        if (IsHeroFlickering())
        {
            FollowHero();
            return;
        }

        if (_copies.Count == 0)
        {
            QueueFree();
        }
    }

    private bool IsHeroFlickering() => IsInstanceValid(_hero) && _hero.IsInFlicker(_flickerId);

    private void FollowHero()
    {
        var heroPosition = _previousPosition.Lerp(
            _currentPosition, (float)Engine.GetPhysicsInterpolationFraction());
        while (_lastCopyPosition.DistanceTo(heroPosition) >= CopySpacing)
        {
            AddCopy(_lastCopyPosition);
            _lastCopyPosition = _lastCopyPosition.MoveToward(heroPosition, CopySpacing);
        }
    }

    private void FadeCopies(float elapsedSeconds)
    {
        for (var copyIndex = _copies.Count - 1; copyIndex >= 0; copyIndex--)
        {
            var copy = _copies[copyIndex];
            copy.RemainingSeconds -= elapsedSeconds;
            if (copy.RemainingSeconds <= 0f)
            {
                copy.Sprite.QueueFree();
                _copies.RemoveAt(copyIndex);
                continue;
            }

            SetOpacity(copy);
        }
    }

    private void AddCopy(Vector2 heroPosition)
    {
        var sprite = (Sprite2D)_hero.BodySprite.Duplicate();
        sprite.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        AddChild(sprite);
        sprite.GlobalPosition = heroPosition + _hero.BodySprite.Position;
        var copy = new FadingCopy(sprite, _tuning.TrailSeconds);
        SetOpacity(copy);
        _copies.Add(copy);
    }

    private void SetOpacity(FadingCopy copy)
    {
        var opacity = _tuning.TrailOpacity * copy.RemainingSeconds / _tuning.TrailSeconds;
        copy.Sprite.SelfModulate = new Color(1f, 1f, 1f, opacity);
    }

    private sealed class FadingCopy(Sprite2D sprite, float seconds)
    {
        public Sprite2D Sprite { get; } = sprite;

        public float RemainingSeconds { get; set; } = seconds;
    }
}

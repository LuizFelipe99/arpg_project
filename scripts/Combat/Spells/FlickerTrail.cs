using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Spells;

public partial class FlickerTrail : Node2D
{
    private const int TrailLength = 5;
    private const int HistorySpacing = 2;
    private const float TrailOpacity = 0.4f;
    private const float MinimumVisibleDistance = 6f;

    private readonly List<Sprite2D> _copies = [];
    private readonly List<Vector2> _history = [];
    private Player _hero = null!;
    private int _flickerId;
    private Vector2 _previousPosition;
    private Vector2 _currentPosition;

    public void Initialize(Player hero, int flickerId)
    {
        _hero = hero;
        _flickerId = flickerId;
        _previousPosition = hero.GlobalPosition;
        _currentPosition = hero.GlobalPosition;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        for (var trailIndex = 1; trailIndex <= TrailLength; trailIndex++)
        {
            AddCopy(TrailOpacity * (1f - (float)trailIndex / (TrailLength + 1)));
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!IsInstanceValid(_hero))
        {
            return;
        }

        _previousPosition = _currentPosition;
        _currentPosition = _hero.GlobalPosition;
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_hero) || !_hero.IsInFlicker(_flickerId))
        {
            QueueFree();
            return;
        }

        var heroPosition = _previousPosition.Lerp(
            _currentPosition, (float)Engine.GetPhysicsInterpolationFraction());
        GlobalPosition = heroPosition;
        _history.Insert(0, heroPosition);
        if (_history.Count > TrailLength * HistorySpacing + 1)
        {
            _history.RemoveAt(_history.Count - 1);
        }

        for (var copyIndex = 0; copyIndex < _copies.Count; copyIndex++)
        {
            var historyIndex = Math.Min((copyIndex + 1) * HistorySpacing, _history.Count - 1);
            ShowCopy(_copies[copyIndex], _history[historyIndex] - heroPosition);
        }
    }

    private void ShowCopy(Sprite2D copy, Vector2 offset)
    {
        copy.Visible = offset.Length() > MinimumVisibleDistance;
        copy.Position = _hero.BodySprite.Position + offset;
        copy.FlipH = _hero.BodySprite.FlipH;
    }

    private void AddCopy(float opacity)
    {
        var copy = (Sprite2D)_hero.BodySprite.Duplicate();
        copy.SelfModulate = new Color(1f, 1f, 1f, opacity);
        copy.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        copy.Visible = false;
        AddChild(copy);
        _copies.Add(copy);
    }
}

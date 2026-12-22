using Godot;

namespace ArpgBase.Combat.Spells;

public partial class FlickerGhost : Node2D
{
    private const int TrailLength = 5;
    private const int HistorySpacing = 2;
    private const float GhostOpacity = 0.75f;
    private const float TrailOpacity = 0.4f;

    private readonly List<Sprite2D> _trail = [];
    private readonly List<Vector2> _history = [];
    private Sprite2D _ghost = null!;
    private Vector2 _bodyOffset;
    private Vector2 _startPosition;
    private Tween? _travel;

    public void Initialize(Sprite2D bodyTemplate, Vector2 startPosition)
    {
        _startPosition = startPosition;
        _bodyOffset = bodyTemplate.Position;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        for (var trailIndex = TrailLength; trailIndex >= 1; trailIndex--)
        {
            var opacity = TrailOpacity * (1f - (float)trailIndex / (TrailLength + 1));
            _trail.Insert(0, AddCopy(bodyTemplate, opacity));
        }

        _ghost = AddCopy(bodyTemplate, GhostOpacity);
    }

    public override void _Ready()
    {
        GlobalPosition = _startPosition;
    }

    public override void _Process(double delta)
    {
        _history.Insert(0, GlobalPosition);
        if (_history.Count > TrailLength * HistorySpacing + 1)
        {
            _history.RemoveAt(_history.Count - 1);
        }

        for (var trailIndex = 0; trailIndex < _trail.Count; trailIndex++)
        {
            var historyIndex = Math.Min((trailIndex + 1) * HistorySpacing, _history.Count - 1);
            _trail[trailIndex].Position = _bodyOffset + _history[historyIndex] - GlobalPosition;
        }
    }

    public void TravelTo(Vector2 destination, float seconds, Action arrived)
    {
        Face(destination);
        _travel?.Kill();
        _travel = CreateTween();
        _travel.TweenProperty(this, "global_position", destination, seconds)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.Out);
        _travel.TweenCallback(Callable.From(arrived));
    }

    public void Rejoin(Node2D owner, float seconds, Action arrived)
    {
        var departure = GlobalPosition;
        Face(owner.GlobalPosition);
        _travel?.Kill();
        _travel = CreateTween();
        _travel.TweenMethod(
            Callable.From<float>(progress => GlobalPosition = departure.Lerp(owner.GlobalPosition, progress)),
            0f,
            1f,
            seconds);
        _travel.TweenCallback(Callable.From(arrived));
    }

    private void Face(Vector2 destination)
    {
        var isFacingLeft = destination.X < GlobalPosition.X;
        _ghost.FlipH = isFacingLeft;
        foreach (var trailSprite in _trail)
        {
            trailSprite.FlipH = isFacingLeft;
        }
    }

    private Sprite2D AddCopy(Sprite2D template, float opacity)
    {
        var copy = (Sprite2D)template.Duplicate();
        copy.SelfModulate = new Color(1f, 1f, 1f, opacity);
        copy.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        AddChild(copy);
        return copy;
    }
}

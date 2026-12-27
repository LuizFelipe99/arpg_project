using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.World;

public partial class TreasureMonsterTrail : MapMechanicSite
{
    private TreasureMonsterRules _rules = null!;
    private Enemy _monster = null!;
    private Action<Vector2> _grantReward = null!;
    private Action<Enemy> _letEscape = null!;
    private float _remainingSeconds;

    public void Prepare(
        TreasureMonsterRules rules,
        Color markerColor,
        Enemy monster,
        Action<Vector2> grantReward,
        Action<Enemy> letEscape)
    {
        _rules = rules;
        _monster = monster;
        _grantReward = grantReward;
        _letEscape = letEscape;
        _remainingSeconds = rules.EscapeSeconds;
        BuildSite(markerColor, rules.Title);
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!IsMarked)
        {
            return;
        }

        if (!IsInstanceValid(_monster) || !_monster.IsAlive)
        {
            Finish(Localize("Tesouro conquistado"));
            _grantReward(GlobalPosition);
            ReportCompletion();
            return;
        }

        GlobalPosition = _monster.GlobalPosition;
        CountDown((float)delta);
    }

    public override void _Draw()
    {
        if (!IsMarked)
        {
            return;
        }

        DrawArc(Vector2.Zero, 34f, 0f, Mathf.Tau, 40, new Color(MarkerColor, 0.6f), 3f);
        var coinAngle = ElapsedSeconds * 1.2f;
        for (var coinIndex = 0; coinIndex < 3; coinIndex++)
        {
            var angle = coinAngle + Mathf.Tau * coinIndex / 3f;
            DrawCircle(Vector2.FromAngle(angle) * 34f, 5f, MarkerColor);
        }
    }

    private void CountDown(float elapsedSeconds)
    {
        if (!_monster.IsAwake || _monster.IsReplica)
        {
            return;
        }

        _remainingSeconds -= elapsedSeconds;
        SetPrompt($"{_rules.Title}: {Mathf.CeilToInt(Mathf.Max(0f, _remainingSeconds))} s");
        if (_remainingSeconds > 0f)
        {
            return;
        }

        Finish(Localize($"{_rules.Title} fugiu"));
        _letEscape(_monster);
    }

    private void Finish(string message)
    {
        IsMarked = false;
        SetPrompt(message);
        QueueRedraw();
    }
}

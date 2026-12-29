using ArpgBase.Combat;
using ArpgBase.Combat.Hazards;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.World;

public partial class MiniBossLair : MapMechanicSite
{
    private MiniBossRules _rules = null!;
    private Enemy _miniBoss = null!;
    private HazardField _hazards = null!;
    private Action<Vector2> _grantReward = null!;
    private float _slamCountdown;

    public void Prepare(
        MiniBossRules rules,
        Color markerColor,
        Enemy miniBoss,
        HazardField hazards,
        Action<Vector2> grantReward)
    {
        _rules = rules;
        _miniBoss = miniBoss;
        _hazards = hazards;
        _grantReward = grantReward;
        _slamCountdown = rules.SlamIntervalSeconds;
        BuildSite(markerColor, $"{rules.Title}: {miniBoss.Definition.Name}");
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (!IsMarked)
        {
            return;
        }

        if (!IsInstanceValid(_miniBoss) || !_miniBoss.IsAlive)
        {
            Defeat();
            return;
        }

        GlobalPosition = _miniBoss.GlobalPosition;
        AdvanceSlam((float)delta);
    }

    public override void _Draw()
    {
        if (!IsMarked)
        {
            return;
        }

        DrawArc(Vector2.Zero, 44f, 0f, Mathf.Tau, 48, new Color(MarkerColor, 0.55f), 3f);
    }

    private void AdvanceSlam(float elapsedSeconds)
    {
        if (!_miniBoss.IsAwake || _miniBoss.IsReplica)
        {
            return;
        }

        _slamCountdown -= elapsedSeconds;
        if (_slamCountdown > 0f)
        {
            return;
        }

        _slamCountdown = _rules.SlamIntervalSeconds;
        _hazards.Add(new BlastHazard(
            _miniBoss.GlobalPosition,
            _rules.SlamRadius,
            _rules.SlamDelaySeconds,
            _miniBoss.AttackDamage * _rules.SlamDamageMultiplier), _miniBoss.Definition.AttackElement);
    }

    private void Defeat()
    {
        IsMarked = false;
        SetPrompt(string.Empty);
        QueueRedraw();
        _grantReward(GlobalPosition);
        ReportCompletion();
    }
}

using Godot;

namespace ArpgBase.Combat.Spells;

public partial class SpellEcho : Node2D
{
    private int _remainingCount;
    private float _interval;
    private float _timeUntilNext;
    private Action _repeat = null!;

    public void Initialize(int count, float interval, Action repeat)
    {
        _remainingCount = count;
        _interval = interval;
        _timeUntilNext = interval;
        _repeat = repeat;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_remainingCount <= 0)
        {
            QueueFree();
            return;
        }

        _timeUntilNext -= (float)delta;
        if (_timeUntilNext > 0f)
        {
            return;
        }

        _timeUntilNext += _interval;
        _remainingCount--;
        _repeat();
    }
}

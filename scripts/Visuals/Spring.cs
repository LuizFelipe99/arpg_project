namespace ArpgBase.Visuals;

public struct Spring(float stiffness, float damping)
{
    private const float LongestStep = 1f / 60f;

    private float _velocity;

    public float Value { get; private set; }

    public void Push(float velocity)
    {
        _velocity += velocity;
    }

    public void Advance(float target, float elapsedSeconds)
    {
        var remainingSeconds = Math.Min(elapsedSeconds, LongestStep * 4f);
        while (remainingSeconds > 0f)
        {
            var step = Math.Min(remainingSeconds, LongestStep);
            _velocity += ((target - Value) * stiffness - _velocity * damping) * step;
            Value += _velocity * step;
            remainingSeconds -= step;
        }
    }
}

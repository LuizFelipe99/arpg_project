namespace ArpgBase.Enemies;

public sealed class TrainingGroup
{
    private readonly HashSet<TrainingDummy> _struckDummies = [];

    public DamageMeter Meter { get; } = new();
    public int StruckCount => _struckDummies.Count;

    public void Register(TrainingDummy dummy, float damage)
    {
        if (Meter.IsFinished)
        {
            _struckDummies.Clear();
        }

        _struckDummies.Add(dummy);
        Meter.Register(damage);
    }
}

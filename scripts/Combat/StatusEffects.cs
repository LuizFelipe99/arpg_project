namespace ArpgBase.Combat;

public sealed class StatusEffects
{
    public const int MaximumPoisonStacks = 5;
    public const float WoundSeconds = 3f;

    private const float ChillSeconds = 2f;
    private const float CurseSeconds = 4f;
    private const float PoisonSeconds = 5f;
    private const float TickInterval = 0.5f;
    private const float MaximumSlow = 0.75f;
    private const float ResistedControlMultiplier = 0.4f;

    private readonly bool _resistsControl;

    private float _burnDamagePerSecond;
    private float _burnTimeLeft;
    private float _bleedDamagePerSecond;
    private float _bleedTimeLeft;
    private float _stunTimeLeft;
    private float _poisonDamagePerStack;
    private int _poisonStacks;
    private float _poisonTimeLeft;
    private float _slow;
    private float _chillTimeLeft;
    private float _freezeTimeLeft;
    private float _curseBonus;
    private float _curseTimeLeft;
    private float _timeUntilTick = TickInterval;

    public StatusEffects(bool resistsControl)
    {
        _resistsControl = resistsControl;
    }

    public bool IsBurning => _burnTimeLeft > 0f;
    public bool IsPoisoned => _poisonTimeLeft > 0f;
    public bool IsBleeding => _bleedTimeLeft > 0f;
    public bool IsStunned => _stunTimeLeft > 0f;
    public bool IsFrozen => _freezeTimeLeft > 0f;
    public bool IsImmobilized => IsFrozen || IsStunned;
    public bool IsChilled => IsImmobilized || _chillTimeLeft > 0f;
    public bool IsCursed => _curseTimeLeft > 0f;
    public float SpeedMultiplier => IsImmobilized ? 0f : IsChilled ? 1f - _slow : 1f;
    public float DamageTakenMultiplier => IsCursed ? 1f + _curseBonus : 1f;

    public void Ignite(float damagePerSecond)
    {
        _burnDamagePerSecond = IsBurning ? Math.Max(_burnDamagePerSecond, damagePerSecond) : damagePerSecond;
        _burnTimeLeft = WoundSeconds;
    }

    public void Bleed(float damagePerSecond)
    {
        _bleedDamagePerSecond = IsBleeding ? Math.Max(_bleedDamagePerSecond, damagePerSecond) : damagePerSecond;
        _bleedTimeLeft = WoundSeconds;
    }

    public void Stun(float seconds)
    {
        if (_resistsControl)
        {
            return;
        }

        _stunTimeLeft = Math.Max(_stunTimeLeft, seconds);
    }

    public void Chill(float slow)
    {
        var effectiveSlow = _resistsControl ? slow * ResistedControlMultiplier : slow;
        _slow = Math.Min(MaximumSlow, effectiveSlow);
        _chillTimeLeft = ChillSeconds;
    }

    public void Freeze(float seconds)
    {
        if (_resistsControl)
        {
            return;
        }

        _freezeTimeLeft = Math.Max(_freezeTimeLeft, seconds);
    }

    public void Curse(float damageBonus)
    {
        _curseBonus = damageBonus;
        _curseTimeLeft = CurseSeconds;
    }

    public void AddPoison(float damagePerSecond)
    {
        _poisonDamagePerStack = IsPoisoned ? Math.Max(_poisonDamagePerStack, damagePerSecond) : damagePerSecond;
        _poisonStacks = Math.Min(MaximumPoisonStacks, (IsPoisoned ? _poisonStacks : 0) + 1);
        _poisonTimeLeft = PoisonSeconds;
    }

    public void Advance(float elapsedSeconds, Action<float, Element> dealPeriodicDamage)
    {
        _timeUntilTick -= elapsedSeconds;
        if (_timeUntilTick <= 0f)
        {
            _timeUntilTick += TickInterval;
            DealTick(dealPeriodicDamage);
        }

        _burnTimeLeft = Math.Max(0f, _burnTimeLeft - elapsedSeconds);
        _bleedTimeLeft = Math.Max(0f, _bleedTimeLeft - elapsedSeconds);
        _stunTimeLeft = Math.Max(0f, _stunTimeLeft - elapsedSeconds);
        _poisonTimeLeft = Math.Max(0f, _poisonTimeLeft - elapsedSeconds);
        _chillTimeLeft = Math.Max(0f, _chillTimeLeft - elapsedSeconds);
        _freezeTimeLeft = Math.Max(0f, _freezeTimeLeft - elapsedSeconds);
        _curseTimeLeft = Math.Max(0f, _curseTimeLeft - elapsedSeconds);
    }

    private void DealTick(Action<float, Element> dealPeriodicDamage)
    {
        if (IsBurning)
        {
            dealPeriodicDamage(_burnDamagePerSecond * TickInterval, Element.Fire);
        }

        if (IsBleeding)
        {
            dealPeriodicDamage(_bleedDamagePerSecond * TickInterval, Element.Physical);
        }

        if (IsPoisoned)
        {
            dealPeriodicDamage(_poisonDamagePerStack * _poisonStacks * TickInterval, Element.Poison);
        }
    }
}

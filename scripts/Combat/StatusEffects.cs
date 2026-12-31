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
    private const float MirrorHoldSeconds = 0.25f;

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

    public event Action<StatusApplication>? Applied;

    public bool IsBurning => _burnTimeLeft > 0f;
    public bool IsPoisoned => _poisonTimeLeft > 0f;
    public bool IsBleeding => _bleedTimeLeft > 0f;
    public bool IsStunned => _stunTimeLeft > 0f;
    public bool IsFrozen => _freezeTimeLeft > 0f;
    public bool IsImmobilized => IsFrozen || IsStunned;
    public bool IsChilled => IsImmobilized || _chillTimeLeft > 0f;
    public bool IsCursed => _curseTimeLeft > 0f;
    public bool IsAfflicted => IsBurning || IsPoisoned || IsBleeding || IsChilled || IsCursed;
    public float SpeedMultiplier => IsImmobilized ? 0f : IsChilled ? 1f - _slow : 1f;
    public float DamageTakenMultiplier => IsCursed ? 1f + _curseBonus : 1f;

    public StatusMask Mask =>
        (IsBurning ? StatusMask.Burning : StatusMask.None)
        | (IsBleeding ? StatusMask.Bleeding : StatusMask.None)
        | (IsStunned ? StatusMask.Stunned : StatusMask.None)
        | (IsChilled ? StatusMask.Chilled : StatusMask.None)
        | (IsFrozen ? StatusMask.Frozen : StatusMask.None)
        | (IsCursed ? StatusMask.Cursed : StatusMask.None)
        | (IsPoisoned ? StatusMask.Poisoned : StatusMask.None);

    public void Apply(StatusApplication application)
    {
        switch (application.Kind)
        {
            case StatusKind.Burn:
                Ignite(application.Value);
                return;
            case StatusKind.Bleed:
                Bleed(application.Value);
                return;
            case StatusKind.Stun:
                Stun(application.Value);
                return;
            case StatusKind.Chill:
                Chill(application.Value);
                return;
            case StatusKind.Freeze:
                Freeze(application.Value);
                return;
            case StatusKind.Curse:
                Curse(application.Value);
                return;
            case StatusKind.Poison:
                AddPoison(application.Value);
                return;
        }
    }

    public void Mirror(StatusMask mask)
    {
        _burnTimeLeft = Hold(_burnTimeLeft, mask, StatusMask.Burning);
        _bleedTimeLeft = Hold(_bleedTimeLeft, mask, StatusMask.Bleeding);
        _stunTimeLeft = Hold(_stunTimeLeft, mask, StatusMask.Stunned);
        _chillTimeLeft = Hold(_chillTimeLeft, mask, StatusMask.Chilled);
        _freezeTimeLeft = Hold(_freezeTimeLeft, mask, StatusMask.Frozen);
        _curseTimeLeft = Hold(_curseTimeLeft, mask, StatusMask.Cursed);
        _poisonTimeLeft = Hold(_poisonTimeLeft, mask, StatusMask.Poisoned);
    }

    public void Ignite(float damagePerSecond)
    {
        Applied?.Invoke(new StatusApplication(StatusKind.Burn, damagePerSecond));
        _burnDamagePerSecond = IsBurning ? Math.Max(_burnDamagePerSecond, damagePerSecond) : damagePerSecond;
        _burnTimeLeft = WoundSeconds;
    }

    public void Bleed(float damagePerSecond)
    {
        Applied?.Invoke(new StatusApplication(StatusKind.Bleed, damagePerSecond));
        _bleedDamagePerSecond = IsBleeding ? Math.Max(_bleedDamagePerSecond, damagePerSecond) : damagePerSecond;
        _bleedTimeLeft = WoundSeconds;
    }

    public void Stun(float seconds)
    {
        Applied?.Invoke(new StatusApplication(StatusKind.Stun, seconds));
        if (_resistsControl)
        {
            return;
        }

        _stunTimeLeft = Math.Max(_stunTimeLeft, seconds);
    }

    public void Chill(float slow)
    {
        Applied?.Invoke(new StatusApplication(StatusKind.Chill, slow));
        var effectiveSlow = _resistsControl ? slow * ResistedControlMultiplier : slow;
        _slow = Math.Min(MaximumSlow, effectiveSlow);
        _chillTimeLeft = ChillSeconds;
    }

    public void Freeze(float seconds)
    {
        Applied?.Invoke(new StatusApplication(StatusKind.Freeze, seconds));
        if (_resistsControl)
        {
            return;
        }

        _freezeTimeLeft = Math.Max(_freezeTimeLeft, seconds);
    }

    public void Curse(float damageBonus)
    {
        Applied?.Invoke(new StatusApplication(StatusKind.Curse, damageBonus));
        _curseBonus = IsCursed ? Math.Max(_curseBonus, damageBonus) : damageBonus;
        _curseTimeLeft = CurseSeconds;
    }

    public void AddPoison(float damagePerSecond)
    {
        Applied?.Invoke(new StatusApplication(StatusKind.Poison, damagePerSecond));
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

    private static float Hold(float timeLeft, StatusMask mask, StatusMask flag)
    {
        return mask.HasFlag(flag) ? Math.Max(timeLeft, MirrorHoldSeconds) : timeLeft;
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

using ArpgBase.Items;

namespace ArpgBase.Players;

public sealed class EffectPotionBelt
{
    public const int SlotCount = 2;

    private readonly EffectPotionRules _rules;
    private readonly EffectPotionDefinition?[] _slots;
    private readonly Dictionary<string, int> _charges;
    private readonly Dictionary<EffectPotionDefinition, float> _remainingSeconds = [];

    public EffectPotionBelt(
        EffectPotionRules rules,
        IReadOnlyList<string?> savedSlotIds,
        IReadOnlyDictionary<string, int> savedCharges,
        CharacterClass characterClass)
    {
        _rules = rules;
        _slots = savedSlotIds.Count == 0
            ? ChooseStartingPotions(rules, characterClass)
            : Enumerable.Range(0, SlotCount).Select(slotIndex => rules.Find(savedSlotIds.ElementAtOrDefault(slotIndex))).ToArray();
        _charges = savedCharges
            .Where(entry => rules.Find(entry.Key) is not null)
            .ToDictionary(entry => entry.Key, entry => Math.Clamp(entry.Value, 0, rules.MaximumCharges));
    }

    public event Action? Changed;
    public event Action? EffectsChanged;

    public EffectPotionRules Rules => _rules;
    public IReadOnlyList<string?> SlotIds => _slots.Select(potion => potion?.Id).ToList();
    public IReadOnlyDictionary<string, int> Charges => _charges;
    public bool HasActiveEffects => _remainingSeconds.Count > 0;
    public IEnumerable<EffectPotionDefinition> ActivePotions => _remainingSeconds.Keys;

    public IReadOnlyDictionary<StatType, float> ActiveBonuses => _remainingSeconds.Keys
        .GroupBy(potion => potion.Stat)
        .ToDictionary(group => group.Key, group => group.Sum(potion => potion.Bonus));

    public EffectPotionDefinition? FindInSlot(int slotIndex) => _slots.ElementAtOrDefault(slotIndex);

    public int CountCharges(EffectPotionDefinition potion) => _charges.GetValueOrDefault(potion.Id);

    public int CountUses(EffectPotionDefinition potion) => CountCharges(potion) / _rules.ChargesPerUse;

    public float GetRemainingSeconds(EffectPotionDefinition potion) => _remainingSeconds.GetValueOrDefault(potion);

    public bool TryDrink(int slotIndex)
    {
        if (FindInSlot(slotIndex) is not { } potion || CountCharges(potion) < _rules.ChargesPerUse)
        {
            return false;
        }

        _charges[potion.Id] = CountCharges(potion) - _rules.ChargesPerUse;
        var wasActive = _remainingSeconds.ContainsKey(potion);
        _remainingSeconds[potion] = potion.Duration;
        Changed?.Invoke();
        if (!wasActive)
        {
            EffectsChanged?.Invoke();
        }

        return true;
    }

    public void AddCharges(int amount)
    {
        var slottedPotions = _slots.OfType<EffectPotionDefinition>().Distinct().ToList();
        if (amount <= 0 || slottedPotions.Count == 0)
        {
            return;
        }

        foreach (var potion in slottedPotions)
        {
            _charges[potion.Id] = Math.Min(_rules.MaximumCharges, CountCharges(potion) + amount);
        }

        Changed?.Invoke();
    }

    public void FillCharges()
    {
        AddCharges(_rules.MaximumCharges);
    }

    public void Advance(float elapsedSeconds)
    {
        if (_remainingSeconds.Count == 0)
        {
            return;
        }

        foreach (var potion in _remainingSeconds.Keys.ToList())
        {
            _remainingSeconds[potion] -= elapsedSeconds;
        }

        var expiredPotions = _remainingSeconds.Where(entry => entry.Value <= 0f).Select(entry => entry.Key).ToList();
        if (expiredPotions.Count == 0)
        {
            return;
        }

        expiredPotions.ForEach(potion => _remainingSeconds.Remove(potion));
        EffectsChanged?.Invoke();
    }

    public void EndEffects()
    {
        if (_remainingSeconds.Count == 0)
        {
            return;
        }

        _remainingSeconds.Clear();
        EffectsChanged?.Invoke();
    }

    private static EffectPotionDefinition?[] ChooseStartingPotions(EffectPotionRules rules, CharacterClass characterClass)
    {
        return rules.StartingStats
            .Select(stat => rules.Potions.FirstOrDefault(potion => potion.Stat == characterClass.ResolveStat(stat)))
            .Concat(Enumerable.Repeat<EffectPotionDefinition?>(null, SlotCount))
            .Take(SlotCount)
            .ToArray();
    }
}

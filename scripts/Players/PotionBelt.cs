using ArpgBase.Items;

namespace ArpgBase.Players;

public sealed class PotionBelt
{
    public const int SlotCount = 4;
    public const string HealthId = "health";
    public const string ManaId = "mana";

    private static readonly string[] BasicIds = [HealthId, ManaId];
    private const int LegacyEffectSlotCount = 2;

    private readonly EffectPotionRules _rules;
    private readonly string?[] _slotIds;
    private readonly HashSet<string> _ownedIds;
    private readonly Dictionary<string, int> _charges;
    private readonly Dictionary<EffectPotionDefinition, float> _remainingSeconds = [];

    public PotionBelt(EffectPotionRules rules, PotionBeltSave save, CharacterClass characterClass)
    {
        _rules = rules;
        var startingIds = ChooseStartingEffects(rules, characterClass);
        _slotIds = ReadSlots(rules, save.SlotIds, startingIds);
        _ownedIds = save.OwnedEffectIds
            .Concat(save.OwnedEffectIds.Count == 0 ? startingIds : [])
            .Concat(_slotIds.OfType<string>())
            .Where(potionId => rules.Find(potionId) is not null)
            .ToHashSet();
        _charges = save.Charges
            .Where(entry => rules.Find(entry.Key) is not null)
            .ToDictionary(entry => entry.Key, entry => Math.Clamp(entry.Value, 0, rules.MaximumCharges));
    }

    public event Action? Changed;
    public event Action? EffectsChanged;

    public EffectPotionRules Rules => _rules;
    public IReadOnlyList<string?> SlotIds => _slotIds;
    public IReadOnlyCollection<string> OwnedEffectIds => _ownedIds;
    public IReadOnlyDictionary<string, int> Charges => _charges;
    public IEnumerable<EffectPotionDefinition> ActivePotions => _remainingSeconds.Keys;
    public IEnumerable<EffectPotionDefinition> ActiveBlessings => _remainingSeconds.Keys.Where(effect => _rules.Find(effect.Id) is null);

    public IReadOnlyDictionary<StatType, float> ActiveBonuses => _remainingSeconds.Keys
        .GroupBy(potion => potion.Stat)
        .ToDictionary(group => group.Key, group => group.Sum(potion => potion.Bonus));

    public IEnumerable<string> Choices => BasicIds.Concat(_rules.Potions.Select(potion => potion.Id).Where(_ownedIds.Contains));

    public string? GetSlotId(int slotIndex) => _slotIds.ElementAtOrDefault(slotIndex);

    public EffectPotionDefinition? FindInSlot(int slotIndex) => _rules.Find(GetSlotId(slotIndex));

    public PotionType? FindBasicInSlot(int slotIndex) => GetSlotId(slotIndex) switch
    {
        HealthId => PotionType.Health,
        ManaId => PotionType.Mana,
        _ => null
    };

    public bool Owns(EffectPotionDefinition potion) => _ownedIds.Contains(potion.Id);

    public int CountCharges(EffectPotionDefinition potion) => _charges.GetValueOrDefault(potion.Id);

    public int CountUses(EffectPotionDefinition potion) => CountCharges(potion) / _rules.ChargesPerUse;

    public float GetRemainingSeconds(EffectPotionDefinition potion) => _remainingSeconds.GetValueOrDefault(potion);

    public void Unlock(EffectPotionDefinition potion)
    {
        if (!_ownedIds.Add(potion.Id))
        {
            return;
        }

        var emptySlotIndex = Array.IndexOf(_slotIds, null);
        if (emptySlotIndex >= 0)
        {
            _slotIds[emptySlotIndex] = potion.Id;
        }

        Changed?.Invoke();
    }

    public void Assign(int slotIndex, string? potionId)
    {
        var isValidChoice = potionId is null || Choices.Contains(potionId);
        if (slotIndex is < 0 or >= SlotCount || !isValidChoice || _slotIds[slotIndex] == potionId)
        {
            return;
        }

        var occupiedIndex = potionId is null ? -1 : Array.IndexOf(_slotIds, potionId);
        if (occupiedIndex >= 0)
        {
            _slotIds[occupiedIndex] = _slotIds[slotIndex];
        }

        _slotIds[slotIndex] = potionId;
        Changed?.Invoke();
    }

    public bool TryDrink(EffectPotionDefinition potion)
    {
        if (CountCharges(potion) < _rules.ChargesPerUse)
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

    public void Bless(IEnumerable<EffectPotionDefinition> effects)
    {
        foreach (var effect in effects)
        {
            _remainingSeconds[effect] = effect.Duration;
        }

        EffectsChanged?.Invoke();
    }

    public void AddCharges(int amount)
    {
        var slottedPotions = Enumerable.Range(0, SlotCount).Select(FindInSlot).OfType<EffectPotionDefinition>().ToList();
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

    public void EndPotionEffects()
    {
        var potionEffects = _remainingSeconds.Keys.Where(effect => _rules.Find(effect.Id) is not null).ToList();
        if (potionEffects.Count == 0)
        {
            return;
        }

        potionEffects.ForEach(effect => _remainingSeconds.Remove(effect));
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

    private static string?[] ReadSlots(EffectPotionRules rules, IReadOnlyList<string?> savedSlotIds, IReadOnlyList<string> startingIds)
    {
        IEnumerable<string?> slotIds = savedSlotIds.Count switch
        {
            0 => BasicIds.Concat(startingIds),
            LegacyEffectSlotCount => BasicIds.Concat(savedSlotIds),
            _ => savedSlotIds
        };
        var acceptedIds = new HashSet<string>();
        return slotIds
            .Select(slotId => IsKnown(rules, slotId) && acceptedIds.Add(slotId!) ? slotId : null)
            .Concat(Enumerable.Repeat<string?>(null, SlotCount))
            .Take(SlotCount)
            .ToArray();
    }

    private static bool IsKnown(EffectPotionRules rules, string? slotId)
    {
        return slotId is not null && (BasicIds.Contains(slotId) || rules.Find(slotId) is not null);
    }

    private static List<string> ChooseStartingEffects(EffectPotionRules rules, CharacterClass characterClass)
    {
        return rules.StartingStats
            .Select(stat => rules.Potions.FirstOrDefault(potion => potion.Stat == characterClass.ResolveStat(stat)))
            .OfType<EffectPotionDefinition>()
            .Select(potion => potion.Id)
            .ToList();
    }
}

using ArpgBase.Skills;

namespace ArpgBase.Players;

public sealed class PlayerVitals
{
    private readonly Character _character;

    public PlayerVitals(Character character)
    {
        _character = character;
        RestoreAll();
        character.Changed += ClampToMaximum;
        character.LeveledUp += RestoreAll;
        character.ParagonLeveledUp += RestoreAll;
    }

    public float Health { get; private set; }
    public ResourcePool? Resource { get; private set; }
    public float Mana { get; private set; }
    public float HealingMultiplier { get; set; } = 1f;
    public bool IsAlive => Health > 0f;
    public float HealthRatio => Health / _character.Stats.MaximumHealth;
    public float ManaRatio => Mana / _character.Stats.MaximumMana;
    public bool IsHealthFull => Health >= _character.Stats.MaximumHealth;
    public bool IsManaFull => Mana >= _character.Stats.MaximumMana;

    public void RestoreAll()
    {
        Health = _character.Stats.MaximumHealth;
        Mana = _character.Stats.MaximumMana;
    }

    public void Heal(float amount)
    {
        if (!IsAlive)
        {
            return;
        }

        Health = Math.Min(_character.Stats.MaximumHealth, Health + amount * HealingMultiplier);
    }

    public void RestoreMana(float amount)
    {
        Mana = Math.Min(_character.Stats.MaximumMana, Mana + amount);
    }

    public void LoseHealth(float amount)
    {
        Health = Math.Max(0f, Health - amount);
        Resource?.Gain(amount / _character.Stats.MaximumHealth * 100f * Resource.Definition.GainPerLifeLostPercent);
    }

    public bool TrySpendFor(SkillProfile profile)
    {
        if (profile.Skill.ResourceCost <= 0f)
        {
            return TrySpendMana(profile.ManaCost);
        }

        return Resource is not null && Resource.Current >= profile.Skill.ResourceCost
            && (profile.Skill.ConsumesResource || Resource.TrySpend(profile.Skill.ResourceCost));
    }

    private void RefreshResource()
    {
        var definition = _character.Skills.FindResource();
        if (definition == Resource?.Definition)
        {
            return;
        }

        Resource = definition is null ? null : new ResourcePool(definition);
    }

    public bool TrySpendMana(float amount)
    {
        if (Mana < amount)
        {
            return false;
        }

        Mana -= amount;
        return true;
    }

    public bool TrySacrifice(float lifeFraction)
    {
        var amount = _character.Stats.MaximumHealth * lifeFraction;
        if (Health <= amount)
        {
            return false;
        }

        Health -= amount;
        return true;
    }

    public void Regenerate(float elapsedSeconds)
    {
        RefreshResource();
        Resource?.Tick(elapsedSeconds);
        Heal(_character.Stats.HealthRegeneration * elapsedSeconds);
        RestoreMana(_character.Stats.ManaRegeneration * elapsedSeconds);
    }

    private void ClampToMaximum()
    {
        Health = Math.Min(Health, _character.Stats.MaximumHealth);
        Mana = Math.Min(Mana, _character.Stats.MaximumMana);
    }
}

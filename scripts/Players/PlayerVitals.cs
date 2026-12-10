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
    }

    public float Health { get; private set; }
    public float Mana { get; private set; }
    public bool IsAlive => Health > 0f;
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

        Health = Math.Min(_character.Stats.MaximumHealth, Health + amount);
    }

    public void RestoreMana(float amount)
    {
        Mana = Math.Min(_character.Stats.MaximumMana, Mana + amount);
    }

    public void LoseHealth(float amount)
    {
        Health = Math.Max(0f, Health - amount);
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

    public void Regenerate(float elapsedSeconds)
    {
        Heal(_character.Stats.HealthRegeneration * elapsedSeconds);
        RestoreMana(_character.Stats.ManaRegeneration * elapsedSeconds);
    }

    private void ClampToMaximum()
    {
        Health = Math.Min(Health, _character.Stats.MaximumHealth);
        Mana = Math.Min(Mana, _character.Stats.MaximumMana);
    }
}

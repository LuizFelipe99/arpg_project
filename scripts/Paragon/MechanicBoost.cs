namespace ArpgBase.Paragon;

public sealed record MechanicBoost(float SpawnChance, float Rarity, float Intensity, float Reward)
{
    public static MechanicBoost None { get; } = new(0f, 0f, 0f, 0f);

    public MechanicBoost Add(ParagonEffect effect, float value)
    {
        return effect switch
        {
            ParagonEffect.SpawnChance => this with { SpawnChance = SpawnChance + value },
            ParagonEffect.Rarity => this with { Rarity = Rarity + value },
            ParagonEffect.Intensity => this with { Intensity = Intensity + value },
            ParagonEffect.Reward => this with { Reward = Reward + value },
            _ => this
        };
    }
}

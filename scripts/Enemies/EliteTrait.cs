using Godot;

namespace ArpgBase.Enemies;

public enum EliteTrait
{
    None,
    Swift,
    Armored,
    Explosive
}

public static class EliteTraits
{
    public const float SwiftSpeedMultiplier = 1.35f;
    public const float ArmoredResistance = 0.15f;
    public const float ExplosiveBlastRadius = 120f;

    private static readonly EliteTrait[] Choices = [EliteTrait.Swift, EliteTrait.Armored, EliteTrait.Explosive];

    public static EliteTrait PickFor(Vector2 spawnPosition)
    {
        var seed = Mathf.RoundToInt(spawnPosition.X) * 73856093 ^ Mathf.RoundToInt(spawnPosition.Y) * 19349663;
        return Choices[Math.Abs(seed % Choices.Length)];
    }

    public static string Describe(EliteTrait trait)
    {
        return trait switch
        {
            EliteTrait.Swift => Localize("Veloz"),
            EliteTrait.Armored => Localize("Blindado"),
            EliteTrait.Explosive => Localize("Explosivo"),
            _ => string.Empty
        };
    }

    public static Color FindColor(EliteTrait trait)
    {
        return trait switch
        {
            EliteTrait.Swift => new Color(0.55f, 0.95f, 1f),
            EliteTrait.Armored => new Color(0.8f, 0.82f, 0.9f),
            EliteTrait.Explosive => new Color(1f, 0.55f, 0.3f),
            _ => Colors.White
        };
    }
}

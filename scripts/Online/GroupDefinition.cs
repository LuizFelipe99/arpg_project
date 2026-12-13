namespace ArpgBase.Online;

public sealed record GroupDefinition(float HealthPerExtraPlayer)
{
    public float CalculateHealthMultiplier(int playerCount) => 1f + HealthPerExtraPlayer * Math.Max(0, playerCount - 1);
}

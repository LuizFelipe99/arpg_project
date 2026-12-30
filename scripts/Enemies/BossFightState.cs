namespace ArpgBase.Enemies;

public readonly record struct BossFightState(int Phase, bool IsVulnerable, bool IsSubmerged, float Heat);

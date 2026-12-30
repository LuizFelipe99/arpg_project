namespace ArpgBase.Enemies;

public readonly record struct BossFightState(int Phase, bool IsShielded, bool IsVulnerable, bool IsSubmerged, float Heat);

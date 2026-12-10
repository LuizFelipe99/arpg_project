using ArpgBase.Players;

namespace ArpgBase.Online;

public sealed record CharacterSummary(PlayerLook Look, string TownId)
{
    public bool IsInSameTownAs(CharacterSummary other) => TownId.Length > 0 && TownId == other.TownId;
}

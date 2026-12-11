using ArpgBase.Players;

namespace ArpgBase.Online;

public sealed record CharacterSummary(PlayerLook Look, string PlaceKey)
{
    public bool IsInSamePlaceAs(CharacterSummary other) => PlaceKey.Length > 0 && PlaceKey == other.PlaceKey;
}

using System.Text.Json.Serialization;

namespace ArpgBase.Items;

public sealed record StatRoll(StatType Stat, float Value);

public sealed record SocketedGem(string GemId, StatRoll Roll);

public sealed record ItemInstance(
    Guid Id,
    string DefinitionId,
    string RarityId,
    int ItemLevel,
    IReadOnlyList<StatRoll> Stats,
    int SocketCount = 0,
    IReadOnlyList<SocketedGem>? Gems = null,
    bool IsSealed = false,
    StatType? AnchoredStat = null)
{
    public static string UnidentifiedRejection => Localize("Identifique o item antes: botão direito nele, na mochila.");

    [JsonIgnore]
    public bool IsUnidentified => Stats.Count == 0;

    public IReadOnlyList<SocketedGem> SocketedGems => Gems ?? [];
    public int FreeSocketCount => Math.Max(0, SocketCount - SocketedGems.Count);
    public IEnumerable<StatRoll> AllStats => Stats.Concat(SocketedGems.Select(gem => gem.Roll));
}

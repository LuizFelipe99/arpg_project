using ArpgBase.Core;
using ArpgBase.Paragon;

namespace ArpgBase.Players;

public sealed class Wardrobe<TCosmetic>
    where TCosmetic : class, ICosmetic
{
    private readonly GameCatalog _catalog;
    private readonly WorldProgress _world;
    private readonly ParagonProgress _paragon;

    public Wardrobe(
        IReadOnlyList<TCosmetic> options, GameCatalog catalog, WorldProgress world, ParagonProgress paragon, string? wornId)
    {
        _catalog = catalog;
        _world = world;
        _paragon = paragon;
        Options = options;
        Worn = options.FirstOrDefault(option => option.Id == wornId && IsUnlocked(option)) ?? options[0];
    }

    public event Action? Changed;

    public IReadOnlyList<TCosmetic> Options { get; }
    public TCosmetic Worn { get; private set; }

    public bool IsUnlocked(TCosmetic cosmetic)
    {
        return cosmetic.Unlock switch
        {
            CosmeticUnlock.CompletedAct => _world.HasCompletedAct(cosmetic.Amount),
            CosmeticUnlock.ClearedDifficulty => _world.ClearedDifficultyIds.Contains(cosmetic.TargetId!),
            CosmeticUnlock.RiftLevel => _world.HighestRiftLevel >= cosmetic.Amount,
            CosmeticUnlock.ParagonLevel => _paragon.Level >= cosmetic.Amount,
            CosmeticUnlock.TormentSeals => _world.HasAllTormentSeals,
            _ => true
        };
    }

    public void Wear(TCosmetic cosmetic)
    {
        if (cosmetic == Worn || !IsUnlocked(cosmetic))
        {
            return;
        }

        Worn = cosmetic;
        Changed?.Invoke();
    }

    public string DescribeUnlock(TCosmetic cosmetic)
    {
        return cosmetic.Unlock switch
        {
            CosmeticUnlock.CompletedAct => Localize($"Vença o chefe do Ato {cosmetic.Amount}"),
            CosmeticUnlock.ClearedDifficulty =>
                Localize($"Vença a dificuldade {_catalog.GetDifficultyOrDefault(cosmetic.TargetId).Name}"),
            CosmeticUnlock.RiftLevel => Localize($"Vença a Fenda {cosmetic.Amount}"),
            CosmeticUnlock.ParagonLevel => Localize($"Chegue ao Paragon {cosmetic.Amount}"),
            CosmeticUnlock.TormentSeals => Localize("Junte os quatro Selos do Tormento"),
            _ => string.Empty
        };
    }
}

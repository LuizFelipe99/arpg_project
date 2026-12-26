using ArpgBase.Core;
using ArpgBase.Paragon;

namespace ArpgBase.Players;

public sealed class AuraWardrobe
{
    private readonly GameCatalog _catalog;
    private readonly WorldProgress _world;
    private readonly ParagonProgress _paragon;

    public AuraWardrobe(GameCatalog catalog, WorldProgress world, ParagonProgress paragon, string? auraId)
    {
        _catalog = catalog;
        _world = world;
        _paragon = paragon;
        var saved = catalog.GetAuraOrDefault(auraId);
        Worn = IsUnlocked(saved) ? saved : catalog.Auras[0];
    }

    public event Action? Changed;

    public AuraDefinition Worn { get; private set; }

    public bool IsUnlocked(AuraDefinition aura)
    {
        return aura.Unlock switch
        {
            AuraUnlock.CompletedAct => _world.HasCompletedAct(aura.Amount),
            AuraUnlock.ClearedDifficulty => _world.ClearedDifficultyIds.Contains(aura.TargetId!),
            AuraUnlock.RiftLevel => _world.HighestRiftLevel >= aura.Amount,
            AuraUnlock.ParagonLevel => _paragon.Level >= aura.Amount,
            AuraUnlock.TormentSeals => _world.HasAllTormentSeals,
            _ => true
        };
    }

    public void Wear(AuraDefinition aura)
    {
        if (aura == Worn || !IsUnlocked(aura))
        {
            return;
        }

        Worn = aura;
        Changed?.Invoke();
    }

    public string DescribeUnlock(AuraDefinition aura)
    {
        return aura.Unlock switch
        {
            AuraUnlock.CompletedAct => $"Vença o chefe do Ato {aura.Amount}",
            AuraUnlock.ClearedDifficulty => $"Vença a dificuldade {_catalog.GetDifficultyOrDefault(aura.TargetId).Name}",
            AuraUnlock.RiftLevel => $"Vença a Fenda {aura.Amount}",
            AuraUnlock.ParagonLevel => $"Chegue ao Paragon {aura.Amount}",
            AuraUnlock.TormentSeals => "Junte os quatro Selos do Tormento",
            _ => string.Empty
        };
    }
}

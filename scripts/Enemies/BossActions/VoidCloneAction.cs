using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class VoidCloneAction(float explosionDelay) : IBossAction
{
    private const int CloneCount = 3;
    private const float SpriteScale = 5.5f;
    private const float ChannelExtraSeconds = 0.4f;

    private float _elapsedSeconds;
    private bool _hasSplit;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasSplit)
        {
            Split(boss);
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= explosionDelay + ChannelExtraSeconds;
    }

    private void Split(Boss boss)
    {
        _hasSplit = true;
        var spots = boss.Layout.CrystalCells
            .OrderBy(_ => boss.Random.Next())
            .Take(CloneCount + 1)
            .Select(ZoneLayout.ToPosition)
            .ToList();
        if (spots.Count < CloneCount + 1)
        {
            return;
        }

        boss.Hazards.Effects.EmitBurst(boss.GlobalPosition, VoidPoolHazard.VoidColor, 20, 260f);
        boss.GlobalPosition = spots[0];
        boss.Hazards.Effects.EmitBurst(boss.GlobalPosition, VoidPoolHazard.VoidColor, 20, 260f);
        var traits = boss.Traits;
        boss.Hazards.Add(new VoidCloneHazard(spots.Skip(1).ToList(), explosionDelay, traits.BlastRadius, traits.BlastDamage, SpriteScale));
        boss.Announce(Localize("Cópias do Vazio! Só a verdadeira faz sombra no chão."));
    }
}

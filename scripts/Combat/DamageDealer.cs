using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Players.Powers;
using ArpgBase.Players.Styles;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat;

public readonly record struct ChainPath(int TargetCount, int Width = 1, SkillVisual Visual = SkillVisual.Default);

public sealed class DamageDealer(GameCatalog catalog, EnemyHorde horde, CombatEffects effects, Random random)
{
    private const float ChainRange = 190f;
    private const float CombustionRadius = 95f;

    public void Strike(Enemy enemy, Player source, Vector2 direction, HitPower basePower)
    {
        if (!enemy.IsAlive)
        {
            return;
        }

        enemy.Provoke(source, basePower.TauntSeconds);
        if (source.IsEcho)
        {
            return;
        }

        var target = MeasureTarget(enemy, source);
        var power = source.Powers.Sharpen(source.Style.Sharpen(basePower, target), CapturePowerMoment(enemy, source));
        source.Style.RecordStrike(target);
        var hit = RollHit(enemy, source, direction, power);
        source.Powers.RecordHit(hit.IsCritical);
        enemy.TakeDamage(hit);
        source.Vitals.Resource?.Gain(power.ResourceGain);
        var stats = source.Character.Stats;
        source.Vitals.Heal(stats.MaximumHealth * power.HealingFraction + stats.LifeOnHit);
        if (!enemy.IsAlive)
        {
            return;
        }

        if (enemy.CanBeExecuted(power.ExecutionThreshold))
        {
            enemy.Execute(source, power.Element);
            return;
        }

        Immobilize(enemy, power);
        ApplyEffect(enemy, source, power);
    }

    private static PowerMoment CapturePowerMoment(Enemy enemy, Player source)
    {
        return new PowerMoment(
            enemy.HealthRatio, enemy.Status.IsAfflicted, source.Vitals.HealthRatio, source.Vitals.ManaRatio);
    }

    public static StrikeTarget MeasureTarget(Enemy enemy, Player source)
    {
        return new StrikeTarget(
            enemy, enemy.GlobalPosition.DistanceTo(source.GlobalPosition), enemy.MaximumHealth);
    }

    public IReadOnlyCollection<Enemy> ChainFrom(Enemy firstEnemy, Player source, ChainPath path, HitPower power)
    {
        var palette = source.Character.GetPalette(power.Element);
        var struckEnemies = new HashSet<Enemy> { firstEnemy };
        var pendingEnemies = new Queue<Enemy>([firstEnemy]);
        while (pendingEnemies.TryDequeue(out var currentEnemy) && struckEnemies.Count <= path.TargetCount)
        {
            var origin = currentEnemy.Center;
            var nextEnemies = horde.FindWithin(origin, ChainRange)
                .Where(enemy => !struckEnemies.Contains(enemy))
                .OrderBy(enemy => enemy.Center.DistanceSquaredTo(origin))
                .Take(Math.Min(path.Width, path.TargetCount + 1 - struckEnemies.Count))
                .ToList();
            foreach (var nextEnemy in nextEnemies)
            {
                struckEnemies.Add(nextEnemy);
                pendingEnemies.Enqueue(nextEnemy);
                effects.ShowLink(origin, nextEnemy.Center, palette, path.Visual, power.Element);
                Strike(nextEnemy, source, origin.DirectionTo(nextEnemy.Center), power);
            }
        }

        return struckEnemies;
    }

    public float GetEffectPower(Player source, HitPower power)
    {
        return DamageFormula.CalculateEffectPower(
            source.Character, catalog.GetElement(power.Element), power.EffectBonus);
    }

    public void TriggerDeathEffects(Enemy enemy, Player source)
    {
        var skillBook = source.Character.Skills.Book;
        var combustionChance = skillBook.GetPassiveBonus(PassiveEffectKind.CombustionChance);
        if (!enemy.Status.IsBurning || random.NextSingle() >= combustionChance)
        {
            return;
        }

        var combustionMultiplier = skillBook.GetPassiveBonus(PassiveEffectKind.Combustion);
        var power = new HitPower(Element.Fire, combustionMultiplier) { SkipsEffect = true, IsDeathEffect = true };
        effects.ShowExplosion(enemy.Center, CombustionRadius, source.Character.GetPalette(Element.Fire));
        foreach (var neighbor in horde.FindWithin(enemy.Center, CombustionRadius))
        {
            Strike(neighbor, source, enemy.Center.DirectionTo(neighbor.Center), power);
        }
    }

    private DamageHit RollHit(Enemy enemy, Player source, Vector2 direction, HitPower power)
    {
        var stats = source.Character.Stats;
        var isCritical = random.NextSingle() < DamageFormula.CalculateCriticalChance(stats, power);
        var variation = Mathf.Lerp(
            DamageFormula.MinimumVariation, DamageFormula.MaximumVariation, random.NextSingle());
        var criticalMultiplier = isCritical ? DamageFormula.CalculateCriticalMultiplier(stats, power) : 1f;
        var shatterBonus = enemy.Status.IsChilled
            ? source.Character.Skills.Book.GetPassiveBonus(PassiveEffectKind.Shatter)
            : 0f;
        var rawDamage = DamageFormula.CalculateBase(stats, power) * variation * criticalMultiplier * (1f + shatterBonus);
        var damage = DamageFormula.ApplyResistance(
            rawDamage, enemy.GetResistance(power.Element), stats.GetBonus(StatType.ResistancePenetration));
        return new DamageHit(damage, isCritical, direction, source, power.Element, IsDeathEffect: power.IsDeathEffect);
    }

    private static void Immobilize(Enemy enemy, HitPower power)
    {
        if (power.Element == Element.Physical)
        {
            enemy.Status.Stun(power.FreezeSeconds);
            return;
        }

        enemy.Status.Freeze(power.FreezeSeconds);
    }

    private void ApplyEffect(Enemy enemy, Player source, HitPower power)
    {
        if (power.SkipsEffect)
        {
            return;
        }

        var effectPower = GetEffectPower(source, power);
        var averageDamage = DamageFormula.ApplyResistance(
            DamageFormula.CalculateAverage(source.Character.Stats, power),
            enemy.GetResistance(power.Element),
            source.Character.Stats.GetBonus(StatType.ResistancePenetration));
        switch (power.Element)
        {
            case Element.Fire:
                enemy.Status.Ignite(averageDamage * effectPower);
                return;
            case Element.Physical:
                enemy.Status.Bleed(averageDamage * effectPower);
                return;
            case Element.Ice:
                enemy.Status.Chill(effectPower);
                return;
            case Element.Death:
                enemy.Status.Curse(effectPower);
                return;
            case Element.Poison:
                enemy.Status.AddPoison(averageDamage * effectPower);
                return;
        }
    }
}

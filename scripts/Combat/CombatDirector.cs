using ArpgBase.Audio;
using ArpgBase.Combat.Spells;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Players.Styles;
using ArpgBase.Skills;
using ArpgBase.Visuals;
using Godot;

namespace ArpgBase.Combat;

public partial class CombatDirector : Node2D
{
    private const float ShotSpeed = 760f;
    private const float ShotLifetime = 1.1f;
    private const float ShotSpreadRadians = 0.14f;
    private const int AttackChainCount = 1;
    private const float SwingHalfAngle = 0.95f;
    private const float ContactLightening = 0.35f;
    private const int ContactSparkCount = 5;
    private const int CriticalSparkCount = 12;
    private const float ContactSparkSpeed = 300f;
    private const float CriticalSparkSpeed = 460f;

    private static readonly Color CriticalColor = new(1f, 0.82f, 0.25f);
    private static readonly Color DangerColor = new(1f, 0.35f, 0.35f);
    private static readonly Color ImmuneColor = new(0.6f, 0.6f, 0.66f);
    private static readonly Color ResistedColor = new(0.62f, 0.66f, 0.78f);
    private static readonly Color WeakColor = new(1f, 0.62f, 0.25f);
    private static readonly Color MessageColor = new(0.8f, 0.85f, 1f);

    private static readonly CanvasItemMaterial UnshadedMaterial = new()
    {
        LightMode = CanvasItemMaterial.LightModeEnum.Unshaded
    };

    [Export] private PackedScene _projectileScene = null!;
    [Export] private EnemyHorde _horde = null!;
    [Export] private CombatEffects _effects = null!;
    [Export] private LootSpawner _lootSpawner = null!;

    private DamageDealer _damageDealer = null!;
    private SpellCaster _spellCaster = null!;
    private CombatSounds _sounds = null!;
    private SpellVisuals _spellVisuals = null!;
    private CombatEffects _spellEffects = null!;
    private readonly DamageNumberThrottle _damageNumbers = new();
    private readonly List<Player> _players = [];

    public void Initialize(GameCatalog catalog, Random random, SoundBoard soundBoard)
    {
        _sounds = new CombatSounds(soundBoard);
        _spellVisuals = new SpellVisuals(catalog.SpellBrightness, catalog.Visuals);
        _spellEffects = CreateSpellEffects(catalog.Visuals);
        _damageDealer = new DamageDealer(catalog, _horde, _spellEffects, random);
        _spellCaster = new SpellCaster(new SpellToolkit(
            _damageDealer, _horde, _spellEffects, random, LaunchProjectile, AddArea));
        _horde.EnemyDamaged += ShowEnemyDamage;
        _horde.EnemyDied += HandleEnemyDeath;
        GameSettings.SpellBrightnessChanged += RefreshSpellVisuals;
        GameSettings.VisualsChanged += RefreshSpellVisuals;
    }

    public override void _ExitTree()
    {
        GameSettings.SpellBrightnessChanged -= RefreshSpellVisuals;
        GameSettings.VisualsChanged -= RefreshSpellVisuals;
    }

    public override void _PhysicsProcess(double delta)
    {
        _spellCaster.Minions.FollowCharacterChanges();
        foreach (var player in _players)
        {
            player.Style.Observe(new StyleSurroundings(
                _horde.FindWithin(player.GlobalPosition, player.Style.Definition.Range).Count,
                _horde.CountDecoys(player)));
        }
    }

    public void RegisterPlayer(Player player)
    {
        _players.Add(player);
        player.ShotRequested += Attack;
        player.SkillCast += CastSpell;
        player.Damaged += ShowPlayerDamage;
        player.MessageRaised += message =>
            _effects.ShowText(player.GlobalPosition + Vector2.Up * 70f, message, MessageColor, 16);
    }

    public void Replay(ShotRequest request)
    {
        Attack(request);
    }

    public void Replay(SkillCast cast)
    {
        CastSpell(cast);
    }

    public void ReconcileMinions(
        Player summoner, SkillDefinition skill, int generation, IReadOnlySet<MinionKey> standingKeys)
    {
        _spellCaster.Minions.Reconcile(summoner, skill, generation, standingKeys);
    }

    public void Clear()
    {
        _damageNumbers.Clear();
        _spellEffects.Clear();
        foreach (var node in GetChildren().Where(node => node is not Minion { FollowsAcrossZones: true }))
        {
            node.QueueFree();
        }
    }

    private CombatEffects CreateSpellEffects(VisualRules visualRules)
    {
        var lights = new SpellLights();
        lights.Initialize(visualRules);
        _effects.CallDeferred(Node.MethodName.AddChild, lights);
        var spellEffects = new CombatEffects { UseParentMaterial = true, ShowBehindParent = true, Lights = lights };
        _spellVisuals.Register(spellEffects);
        _effects.CallDeferred(Node.MethodName.AddChild, spellEffects);
        return spellEffects;
    }

    private void RefreshSpellVisuals()
    {
        _spellVisuals.Refresh(GetTree());
    }

    private void CastSpell(SkillCast cast)
    {
        _sounds.PlaySpell(cast);
        _spellCaster.Cast(cast);
    }

    private void Attack(ShotRequest request)
    {
        _sounds.PlayAttack(request);
        if (request.Shooter.Character.Class.IsMelee)
        {
            SwingWeapon(request);
            return;
        }

        FireShots(request);
    }

    private static HitPower CreateAttackPower(Player attacker, Element element)
    {
        var power = new HitPower(element, 1f)
        {
            ResourceGain = attacker.Vitals.Resource?.Definition.GainPerAttackHit ?? 0f
        };
        return attacker.Style.EmpowerAttack(power);
    }

    private void SwingWeapon(ShotRequest request)
    {
        var attacker = request.Shooter;
        var element = attacker.Character.AttackElement;
        var shape = new ConeShape(
            request.Origin, request.Direction, attacker.Character.Class.AttackRange, SwingHalfAngle);
        _spellEffects.ShowSlash(shape, attacker.Character.GetPalette(element));
        foreach (var enemy in _horde.FindWithin(shape.Origin, shape.Range).Where(enemy => shape.Contains(enemy)))
        {
            _damageDealer.Strike(enemy, attacker, request.Direction, CreateAttackPower(attacker, element));
        }
    }

    private void FireShots(ShotRequest request)
    {
        var shooter = request.Shooter;
        var element = shooter.Character.AttackElement;
        var palette = shooter.Character.GetPalette(element);
        var power = CreateAttackPower(shooter, element);
        var projectileCount = shooter.Character.Stats.ProjectileCount;
        var firstAngle = -ShotSpreadRadians * (projectileCount - 1) / 2f;
        for (var projectileIndex = 0; projectileIndex < projectileCount; projectileIndex++)
        {
            var direction = request.Direction.Rotated(firstAngle + ShotSpreadRadians * projectileIndex);
            var projectile = LaunchProjectile(
                new ProjectileSpec(
                    request.Origin,
                    direction,
                    ShotSpeed,
                    ShotLifetime,
                    1f,
                    palette,
                    Look: shooter.Character.Class.ProjectileLook,
                    IsInfused: element != Element.Physical));
            projectile.Impacted += (position, enemy) =>
            {
                _spellEffects.EmitBurst(position, palette.Main, 5, 170f);
                HitWithShot(enemy, shooter, direction, power);
            };
        }
    }

    private void HitWithShot(Enemy? enemy, Player shooter, Vector2 direction, HitPower power)
    {
        if (enemy is null)
        {
            return;
        }

        _damageDealer.Strike(enemy, shooter, direction, power);
        if (power.Element != Element.Lightning)
        {
            return;
        }

        var chainPower = power with { Multiplier = _damageDealer.GetEffectPower(shooter, power) };
        _damageDealer.ChainFrom(enemy, shooter, new ChainPath(AttackChainCount), chainPower);
    }

    private Projectile LaunchProjectile(ProjectileSpec spec)
    {
        var projectile = _projectileScene.Instantiate<Projectile>();
        projectile.Initialize(spec);
        _spellVisuals.Register(projectile);
        CallDeferred(Node.MethodName.AddChild, projectile);
        return projectile;
    }

    private void AddArea(Node2D area)
    {
        area.Material = UnshadedMaterial;
        if (area is not Minion)
        {
            _spellVisuals.Register(area);
        }

        AddChild(area);
    }

    private void ShowEnemyDamage(Enemy enemy, DamageHit hit)
    {
        _sounds.PlayEnemyHit(hit);
        if (hit.IsFromAlly || !_damageNumbers.ShouldShow(enemy, hit.IsCritical))
        {
            return;
        }

        var position = enemy.Center + Vector2.Up * 30f;
        var elementColor = hit.Source.Character.GetPalette(hit.Element).Main;
        ShowContact(enemy, hit, elementColor);
        if (hit.Amount < 0.5f)
        {
            _effects.ShowText(position, Localize("Imune"), ImmuneColor, 13);
            return;
        }

        var amount = DamageText.Describe(hit.Amount, GameSettings.AbbreviatesDamage);
        if (hit.IsPeriodic)
        {
            _effects.ShowText(position, amount, elementColor, 13);
            return;
        }

        var resistance = enemy.GetResistance(hit.Element);
        var color = hit.IsCritical ? CriticalColor : elementColor.Lightened(0.55f);
        var fontSize = hit.IsCritical ? 28 : 18;
        if (resistance > 0f)
        {
            _effects.ShowText(position, Localize($"{amount} resistiu"), ResistedColor, fontSize - 4);
            return;
        }

        var text = resistance < 0f ? Localize($"{amount} fraco!") : amount;
        _effects.ShowText(
            position,
            text,
            resistance < 0f ? WeakColor : color,
            resistance < 0f ? fontSize + 2 : fontSize,
            hit.IsCritical);
    }

    private void ShowContact(Enemy enemy, DamageHit hit, Color color)
    {
        if (!VisualQuality.IsEnhanced || hit.IsPeriodic || hit.Amount < 0.5f)
        {
            return;
        }

        _spellEffects.EmitSpray(
            enemy.Center,
            hit.Direction,
            color.Lightened(ContactLightening),
            hit.IsCritical ? CriticalSparkCount : ContactSparkCount,
            hit.IsCritical ? CriticalSparkSpeed : ContactSparkSpeed);
    }

    private void HandleEnemyDeath(Enemy enemy, DamageHit hit)
    {
        _damageNumbers.Forget(enemy);
        _sounds.PlayEnemyDeath();
        var particleCount = enemy.IsElite ? 50 : 16;
        _effects.EmitBurst(enemy.Center, Color.FromHtml(enemy.Definition.BloodColor), particleCount, 300f);
        var character = hit.Source.Character;
        _lootSpawner.DropFrom(enemy);
        ChargeEffectPotions(character, enemy);
        if (hit.IsFromAlly)
        {
            return;
        }

        hit.Source.Vitals.Heal(character.Stats.LifeOnKill);
        hit.Source.Style.RecordKill(DamageDealer.MeasureTarget(enemy, hit.Source));
        if (!hit.IsDeathEffect)
        {
            _damageDealer.TriggerDeathEffects(enemy, hit.Source);
        }
    }

    private static void ChargeEffectPotions(Character character, Enemy enemy)
    {
        if (enemy is Boss)
        {
            return;
        }

        var rules = character.PotionBelt.Rules;
        character.PotionBelt.AddCharges(enemy.IsElite ? rules.ChargesPerEliteKill : rules.ChargesPerKill);
    }

    private void ShowPlayerDamage(Player player)
    {
        _sounds.PlayPlayerHurt();
        _effects.EmitBurst(player.GlobalPosition + Vector2.Up * 20f, DangerColor, 8, 200f);
    }
}

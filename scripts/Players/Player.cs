using ArpgBase.Combat;
using ArpgBase.Combat.Spells;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Players.Powers;
using ArpgBase.Players.Styles;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Players;

public partial class Player : CharacterBody2D, IEnemyTarget
{
    private const float DashSpeed = 820f;
    private const float EffectGlowAlpha = 0.45f;
    private const float PortalRingRadius = 30f;
    private const float DashDuration = 0.16f;
    private const float DashCooldownSeconds = 0.9f;
    private const float DamageImmunityDuration = 0.18f;
    private const float SlowSeconds = 1.3f;
    private const float MessageInterval = 0.8f;
    private const float MinimumLeapSeconds = 0.15f;
    private const float Acceleration = 14f;
    private const float AttackMotionSeconds = 0.25f;
    private const float ParalysisImmunitySeconds = 3f;
    private const float ParalysisRingRadius = 24f;
    private const float MaximumBlockChance = 0.6f;
    private const float PercentScale = 100f;

    private static readonly Vector2 HandPosition = new(0f, -16f);
    public static readonly Color DashTint = new(0.6f, 0.85f, 1f, 0.7f);

    private static readonly Color SlowedTint = new(0.55f, 0.8f, 1.3f);
    private static readonly Color ParalyzedTint = new(1.1f, 0.95f, 0.55f);
    private static readonly Color ParalysisRingColor = new(1f, 0.85f, 0.35f, 0.85f);

    private readonly Cooldown _attackCooldown = new();
    private readonly Cooldown _dashDuration = new();
    private readonly PortalChannel _portalChannel = new();

    private static readonly Color PortalRingColor = new(0.55f, 0.78f, 1f, 0.7f);
    private readonly Cooldown _damageImmunity = new();
    private readonly Cooldown _messageCooldown = new();
    private readonly Cooldown _slowDuration = new();
    private readonly Cooldown _wardDuration = new();
    private readonly Cooldown _leapDuration = new();
    private readonly Cooldown _flickDuration = new();
    private readonly Cooldown _flickerRecovery = new();
    private readonly Cooldown _paralysisDuration = new();
    private readonly Cooldown _paralysisImmunity = new();
    private readonly Dictionary<string, Cooldown> _skillCooldowns = [];
    private readonly WalkOrder _walkOrder = new();
    private readonly SustainedSkills _sustainedSkills = new();

    private IPlayerCommandSource _commandSource = null!;
    private GameCatalog _catalog = null!;
    private PlayerAppearance _appearance = null!;
    private Vector2 _dashDirection = Vector2.Right;
    private Vector2 _pullVelocity;
    private float _slow;
    private float _wardFraction;
    private Vector2 _leapVelocity;
    private Action? _land;
    private bool _isFlickering;
    private Vector2 _flickDestination;
    private float _flickSpeed;
    private Action? _flickArrived;
    private bool _isShowingParalysis;
    private int _flickerId;
    private float _aimAngle;
    private int _attackCount;
    private AuraSprite[] _auraLayers = [];

    public event Action<ShotRequest>? ShotRequested;
    public event Action<SkillCast>? SkillCast;
    public event Action<Player>? Damaged;
    public event Action<Player>? Died;
    public event Action<string>? MessageRaised;
    public event Action? PotionDrunk;
    public event Action<Player>? PortalRequested;

    public Character Character { get; private set; } = null!;
    public PlayerVitals Vitals { get; private set; } = null!;
    public CombatStyle Style { get; private set; } = null!;
    public ItemPowers Powers { get; private set; } = null!;
    public MinionRoster Minions { get; } = new();
    public PlayerCamera Camera { get; private set; } = null!;
    public Sprite2D BodySprite { get; private set; } = null!;
    public Cooldown DashCooldown { get; } = new();
    public IReadOnlyDictionary<PotionType, Cooldown> PotionCooldowns { get; } =
        Enum.GetValues<PotionType>().ToDictionary(type => type, _ => new Cooldown());

    public bool IsAlive => Vitals.IsAlive;
    public bool CanBeTargeted => IsAlive;
    public bool IsInTown { get; set; }
    public bool IsTraveling { get; set; }
    public bool IsEcho { get; private set; }
    public bool IsParalyzed => !_paralysisDuration.IsReady;
    public PlayerMotion Motion => new(GlobalPosition, _aimAngle, LiftRatio, !_dashDuration.IsReady, _attackCount);

    public float? WhirlAngle => _appearance.WhirlAngle;
    public bool IsLeaping => !_leapDuration.IsReady;
    public float SkillMotionSeconds => _appearance.SkillSeconds;

    private float LiftRatio => _isFlickering || _leapDuration.IsReady
        ? 0f
        : Mathf.Sin(_leapDuration.RemainingRatio * Mathf.Pi);

    public void Initialize(Character character, GameCatalog catalog, IPlayerCommandSource commandSource)
    {
        Character = character;
        Vitals = new PlayerVitals(character);
        Style = CombatStyle.Create(catalog.GetCombatStyle(character.Class));
        Powers = new ItemPowers(catalog);
        EquipPowers();
        Camera = GetNode<PlayerCamera>("Camera");
        _catalog = catalog;
        _commandSource = commandSource;
        var body = GetNode<Sprite2D>("Body");
        var weapon = GetNode<Sprite2D>("Staff");
        BodySprite = body;
        _appearance = new PlayerAppearance(body, weapon, character.Look, catalog);
        SkillCast += cast => ShowSkill(cast.Profile, cast.Direction);
        AddOverheadBars();
        _auraLayers = AuraSprite.Attach(this, character.Look.Aura);
        character.Changed += () => Wear(character.Look);
        character.Changed += EquipPowers;
        character.PotionBelt.EffectsChanged += QueueRedraw;
        foreach (var skill in catalog.Skills)
        {
            _skillCooldowns[skill.Id] = new Cooldown();
        }
    }

    private void EquipPowers() => Powers.Equip(Character.ListEquippedPowers());

    private void Wear(PlayerLook look)
    {
        _appearance.Wear(look);
        foreach (var auraLayer in _auraLayers)
        {
            auraLayer.Wear(look.Aura);
        }
    }

    public void InitializeEcho(Character character, GameCatalog catalog)
    {
        Initialize(character, catalog, new IdleCommandSource());
        IsEcho = true;
        CollisionLayer = 0;
        CollisionMask = 0;
        Visible = false;
        Camera.Enabled = false;
    }

    public void AdoptEchoCharacter(Character character)
    {
        if (!IsEcho)
        {
            return;
        }

        Character = character;
        Vitals = new PlayerVitals(character);
        Style = CombatStyle.Create(_catalog.GetCombatStyle(character.Class));
    }

    public void Shadow(Vector2 position)
    {
        if (!_leapDuration.IsReady)
        {
            return;
        }

        GlobalPosition = position;
    }

    public Cooldown GetCooldown(SkillDefinition skill) => _skillCooldowns[skill.Id];

    public bool IsSustaining(SkillDefinition skill) => _sustainedSkills.IsActive(skill.Id);

    public override void _PhysicsProcess(double delta)
    {
        if (!IsAlive || IsTraveling)
        {
            return;
        }

        var elapsedSeconds = (float)delta;
        var command = _walkOrder.Steer(_commandSource.ReadCommand(this), GlobalPosition);
        var aimDirection = ToGlobal(HandPosition).DirectionTo(command.AimPosition);
        _aimAngle = aimDirection.Angle();
        AdvanceTimers(elapsedSeconds);
        Character.PotionBelt.Advance(elapsedSeconds);
        Vitals.Regenerate(elapsedSeconds);
        Style.Advance(new StyleMoment(elapsedSeconds, IsOnTheMove(command)));
        Powers.Advance(elapsedSeconds);
        if (IsParalyzed && _leapDuration.IsReady)
        {
            StayParalyzed(command, aimDirection, elapsedSeconds);
            return;
        }

        HideParalysis();
        AdvancePortalChannel(command, elapsedSeconds);
        UpdateMovement(command, elapsedSeconds);
        UsePotions(command);
        UpdateCombat(command, aimDirection);
        _appearance.Advance(Velocity, aimDirection, GetBodyTint(), elapsedSeconds);
        _appearance.Lift(LiftRatio);
    }

    public void ReturnTo(Vector2 position)
    {
        if (!IsAlive || IsTraveling)
        {
            return;
        }

        _portalChannel.Cancel();
        _walkOrder.Cancel();
        GlobalPosition = position;
        _flickDestination = position;
        Velocity = Vector2.Zero;
        MessageRaised?.Invoke(Localize("Rebobinado!"));
    }

    private bool IsOnTheMove(PlayerCommand command)
    {
        return command.MoveDirection != Vector2.Zero || !_dashDuration.IsReady || !_leapDuration.IsReady;
    }

    public bool StrikeAndParalyze(float damage, Element element, float paralysisSeconds)
    {
        if (!IsAlive || IsTraveling || !_damageImmunity.IsReady)
        {
            return false;
        }

        TakeDamage(damage, element);
        Paralyze(paralysisSeconds);
        return true;
    }

    private void Paralyze(float seconds)
    {
        if (!IsAlive || !_paralysisImmunity.IsReady || seconds <= 0f)
        {
            return;
        }

        _paralysisDuration.Start(seconds);
        _paralysisImmunity.Start(seconds + ParalysisImmunitySeconds);
        _walkOrder.Cancel();
        InterruptPortal(Localize("Portal interrompido"));
        MessageRaised?.Invoke(Localize("Paralisado!"));
        QueueRedraw();
    }

    private void HideParalysis()
    {
        if (!_isShowingParalysis)
        {
            return;
        }

        _isShowingParalysis = false;
        QueueRedraw();
    }

    private void StayParalyzed(PlayerCommand command, Vector2 aimDirection, float elapsedSeconds)
    {
        _isShowingParalysis = true;
        Velocity = Vector2.Zero;
        UsePotions(command);
        _appearance.Advance(Velocity, aimDirection, ParalyzedTint, elapsedSeconds);
        _appearance.Lift(LiftRatio);
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, 0.45f));
        DrawCircle(Vector2.Zero, 20f, new Color(0f, 0f, 0f, 0.4f));
        if (IsParalyzed)
        {
            var paralysisSweep = Mathf.Tau * _paralysisDuration.RemainingRatio;
            DrawArc(Vector2.Zero, ParalysisRingRadius, -Mathf.Pi / 2f, -Mathf.Pi / 2f + paralysisSweep, 40, ParalysisRingColor, 3f);
        }

        foreach (var potion in Character.PotionBelt.ActiveEffects)
        {
            DrawArc(Vector2.Zero, 26f, 0f, Mathf.Tau, 40, new Color(Color.FromHtml(potion.ColorHex), EffectGlowAlpha), 3f);
        }

        if (!_portalChannel.IsActive)
        {
            return;
        }

        var sweep = Mathf.Tau * _portalChannel.Progress;
        DrawArc(Vector2.Zero, PortalRingRadius, -Mathf.Pi / 2f, -Mathf.Pi / 2f + sweep, 48, PortalRingColor, 3f);
    }

    public void ChannelPortal(float durationSeconds, Action open)
    {
        if (_portalChannel.IsActive)
        {
            return;
        }

        _portalChannel.Begin(durationSeconds, () =>
        {
            QueueRedraw();
            open();
        });
        RaiseMessage(Localize("Abrindo portal... fique parado"));
    }

    public void TakeDamage(float amount, Element element, float slow = 0f)
    {
        if (!IsAlive || IsTraveling || !_damageImmunity.IsReady)
        {
            return;
        }

        _damageImmunity.Start(DamageImmunityDuration);
        Style.RecordWound(amount / Character.Stats.MaximumHealth * PercentScale);
        Powers.RecordWound();
        if (GD.Randf() < Math.Min(MaximumBlockChance, Character.Stats.BlockChance + Style.BlockChanceBonus))
        {
            Style.RecordBlock();
            MessageRaised?.Invoke(Localize("Bloqueado!"));
            return;
        }

        var wardMultiplier = _wardDuration.IsReady ? 1f : 1f - _wardFraction;
        Vitals.LoseHealth(
            Character.Stats.CalculateDamageTaken(amount, element) * wardMultiplier * Style.DamageTakenMultiplier);
        if (slow > 0f)
        {
            _slow = slow;
            _slowDuration.Start(SlowSeconds);
        }

        InterruptPortal(Localize("Portal interrompido"));
        Damaged?.Invoke(this);
        if (IsAlive)
        {
            return;
        }

        StopFlicker();
        Visible = false;
        _sustainedSkills.Clear();
        Character.PotionBelt.EndEffects();
        Died?.Invoke(this);
    }

    public void Ward(float fraction, float seconds)
    {
        _wardFraction = fraction;
        _wardDuration.Start(seconds);
    }

    public void Leap(Vector2 offset, float speed, Action land)
    {
        var leapSeconds = Mathf.Max(MinimumLeapSeconds, offset.Length() / speed);
        _leapVelocity = offset / leapSeconds;
        _land = land;
        _leapDuration.Start(leapSeconds);
        _appearance.FitLeap(leapSeconds);
        _damageImmunity.Start(leapSeconds);
    }

    public int BeginFlicker(FlickerTuning tuning, float maximumSeconds)
    {
        _isFlickering = true;
        _flickArrived = null;
        _flickDestination = GlobalPosition;
        Velocity = Vector2.Zero;
        _walkOrder.Cancel();
        _leapDuration.Start(maximumSeconds);
        Camera.FollowLoosely(tuning.CameraSlack, tuning.CameraGlideSeconds, tuning.CameraMaximumSpeed);
        return ++_flickerId;
    }

    public bool IsInFlicker(int flickerId) => _isFlickering && flickerId == _flickerId;

    public void FlickTo(Vector2 destination, float seconds, Action arrived)
    {
        _flickDestination = destination;
        _flickSpeed = GlobalPosition.DistanceTo(destination) / seconds;
        _flickArrived = arrived;
        _flickDuration.Start(seconds);
    }

    public void EndFlicker(float recoverySeconds)
    {
        if (!_isFlickering)
        {
            return;
        }

        _flickerRecovery.Start(recoverySeconds);
        StopFlicker();
    }

    private void StopFlicker()
    {
        if (!_isFlickering)
        {
            return;
        }

        _isFlickering = false;
        _flickArrived = null;
        _leapDuration.Start(0f);
        Velocity = Vector2.Zero;
        Camera.Settle();
    }

    private void AdvanceFlick(float elapsedSeconds)
    {
        var offset = _flickDestination - GlobalPosition;
        Velocity = offset.LimitLength(_flickSpeed * elapsedSeconds) / elapsedSeconds;
        MoveAndSlide();
        if (!_flickDuration.IsReady)
        {
            return;
        }

        Velocity = Vector2.Zero;
        var arrived = _flickArrived;
        _flickArrived = null;
        arrived?.Invoke();
    }

    public void WalkTo(Node2D target, float reachDistance, Action reached)
    {
        _walkOrder.Start(target, reachDistance, reached);
    }

    private void AddOverheadBars()
    {
        var overheadBars = new OverheadBars();
        overheadBars.Initialize(() => Vitals.HealthRatio, () => Vitals.ManaRatio);
        AddChild(overheadBars);
    }

    public void Pull(Vector2 velocity)
    {
        _pullVelocity = velocity;
    }

    public void ArriveAt(Vector2 position)
    {
        _portalChannel.Cancel();
        GlobalPosition = position;
        Minions.Regroup();
        _sustainedSkills.Clear();
        _walkOrder.Cancel();
        Velocity = Vector2.Zero;
        _land = null;
        _leapDuration.Start(0f);
        StopFlicker();
        _appearance.StopMotion();
        Camera.Recenter();
        ResetPhysicsInterpolation();
        if (IsAlive)
        {
            return;
        }

        Vitals.RestoreAll();
        Style.Reset();
        Visible = true;
    }

    private void AdvancePortalChannel(PlayerCommand command, float elapsedSeconds)
    {
        if (!_portalChannel.IsActive)
        {
            return;
        }

        var isActing = command.MoveDirection != Vector2.Zero
            || command.IsAttacking
            || command.IsDashRequested
            || command.RequestedSkillSlots.Count > 0;
        if (isActing)
        {
            InterruptPortal(Localize("Portal cancelado"));
            return;
        }

        _portalChannel.Advance(elapsedSeconds);
        QueueRedraw();
    }

    private void InterruptPortal(string message)
    {
        if (!_portalChannel.Cancel())
        {
            return;
        }

        QueueRedraw();
        MessageRaised?.Invoke(message);
    }

    public void RecordKill(StrikeTarget target)
    {
        Style.RecordKill(target);
        HastenSkills(Powers.RecordKill());
    }

    private void HastenSkills(float seconds)
    {
        if (seconds <= 0f)
        {
            return;
        }

        foreach (var skillCooldown in _skillCooldowns.Values)
        {
            skillCooldown.Advance(seconds);
        }
    }

    public bool CanPayFor(SkillProfile profile)
    {
        return Powers.IsFedByLife(profile)
            ? Vitals.HealthRatio > Powers.LifeCostFraction
            : Vitals.Mana >= profile.ManaCost;
    }

    private bool TryPayFor(SkillProfile profile)
    {
        return Powers.IsFedByLife(profile)
            ? Vitals.TrySacrifice(Powers.LifeCostFraction)
            : Vitals.TrySpendFor(profile);
    }

    private void AdvanceTimers(float elapsedSeconds)
    {
        _attackCooldown.Advance(elapsedSeconds);
        _dashDuration.Advance(elapsedSeconds);
        _damageImmunity.Advance(elapsedSeconds);
        _messageCooldown.Advance(elapsedSeconds);
        _slowDuration.Advance(elapsedSeconds);
        _wardDuration.Advance(elapsedSeconds);
        _leapDuration.Advance(elapsedSeconds);
        _flickDuration.Advance(elapsedSeconds);
        _flickerRecovery.Advance(elapsedSeconds);
        _paralysisDuration.Advance(elapsedSeconds);
        _paralysisImmunity.Advance(elapsedSeconds);
        DashCooldown.Advance(elapsedSeconds);
        foreach (var skillCooldown in _skillCooldowns.Values)
        {
            skillCooldown.Advance(elapsedSeconds);
        }

        foreach (var potionCooldown in PotionCooldowns.Values)
        {
            potionCooldown.Advance(elapsedSeconds);
        }

        foreach (var dueSkill in _sustainedSkills.Advance(elapsedSeconds))
        {
            RenewSustainedSkill(dueSkill);
        }
    }

    private void UpdateMovement(PlayerCommand command, float elapsedSeconds)
    {
        if (_isFlickering && !_leapDuration.IsReady)
        {
            AdvanceFlick(elapsedSeconds);
            return;
        }

        if (!_leapDuration.IsReady)
        {
            Velocity = _leapVelocity;
            MoveAndSlide();
            return;
        }

        Land();
        if (command.IsDashRequested && DashCooldown.IsReady)
        {
            StartDash(command);
        }

        var slowMultiplier = _slowDuration.IsReady ? 1f : 1f - _slow;
        var targetVelocity = command.MoveDirection * Character.Stats.MoveSpeed * Style.MoveSpeedMultiplier * slowMultiplier
            + _pullVelocity;
        _pullVelocity = Vector2.Zero;
        Velocity = _dashDuration.IsReady
            ? Velocity.Lerp(targetVelocity, Mathf.Min(1f, Acceleration * elapsedSeconds))
            : _dashDirection * DashSpeed;
        MoveAndSlide();
    }

    private void Land()
    {
        var land = _land;
        _land = null;
        land?.Invoke();
        StopFlicker();
    }

    private void StartDash(PlayerCommand command)
    {
        var isMoving = command.MoveDirection.LengthSquared() > 0f;
        _dashDirection = isMoving
            ? command.MoveDirection.Normalized()
            : GlobalPosition.DirectionTo(command.AimPosition);
        _dashDuration.Start(DashDuration);
        _damageImmunity.Start(DashDuration);
        DashCooldown.Start(DashCooldownSeconds);
        Powers.RecordDash();
    }

    private void UsePotions(PlayerCommand command)
    {
        foreach (var slotIndex in command.RequestedPotionSlots)
        {
            DrinkFromSlot(slotIndex);
        }
    }

    private void DrinkFromSlot(int slotIndex)
    {
        var belt = Character.PotionBelt;
        if (belt.FindBasicInSlot(slotIndex) is { } basicType)
        {
            DrinkBasicPotion(basicType);
            return;
        }

        if (belt.FindInSlot(slotIndex) is not { } potion)
        {
            return;
        }

        if (!belt.TryDrink(potion))
        {
            RaiseMessage(Localize($"{potion.Name}: faltam cargas"));
            return;
        }

        PotionDrunk?.Invoke();
        MessageRaised?.Invoke(potion.Name);
    }

    private void DrinkBasicPotion(PotionType type)
    {
        if (type == PotionType.Health)
        {
            DrinkPotion(PotionType.Health, Vitals.IsHealthFull, Character.Stats.MaximumHealth, Vitals.Heal);
            return;
        }

        DrinkPotion(PotionType.Mana, Vitals.IsManaFull, Character.Stats.MaximumMana, Vitals.RestoreMana);
    }

    private void DrinkPotion(PotionType type, bool isResourceFull, float maximumResource, Action<float> restore)
    {
        if (isResourceFull || !PotionCooldowns[type].IsReady)
        {
            return;
        }

        var potion = _catalog.GetPotion(type);
        if (!Character.TryConsumePotion(type))
        {
            RaiseMessage(Localize($"Sem {potion.Name}"));
            return;
        }

        var restoredAmount = Character.GetPotionRestoration(potion, maximumResource);
        restore(restoredAmount);
        PotionCooldowns[type].Start(potion.Cooldown);
        PotionDrunk?.Invoke();
        MessageRaised?.Invoke($"+{restoredAmount:0}");
    }

    private void UpdateCombat(PlayerCommand command, Vector2 aimDirection)
    {
        if (command.IsPortalRequested && !IsInTown)
        {
            PortalRequested?.Invoke(this);
        }

        if (_isFlickering || !_flickerRecovery.IsReady)
        {
            return;
        }

        foreach (var slotIndex in command.RequestedSkillSlots)
        {
            TryCastSkill(slotIndex, command.AimPosition, aimDirection);
        }

        _sustainedSkills.RememberHeld(command.RequestedSkillSlots);

        if (!command.IsAttacking || !_attackCooldown.IsReady)
        {
            return;
        }

        _attackCooldown.Start(1f / (Character.Stats.AttacksPerSecond * Style.AttackSpeedMultiplier));
        ShowAttack();
        ShotRequested?.Invoke(new ShotRequest(this, ToGlobal(HandPosition), aimDirection));
    }

    private void TryCastSkill(int slotIndex, Vector2 aimPosition, Vector2 aimDirection)
    {
        if (Character.Skills.FindInSlot(slotIndex) is not { } profile)
        {
            RaiseMessage(Localize("Espaço vazio: aprenda magias na árvore (K)"));
            return;
        }

        if (profile.IsSustained)
        {
            ToggleSustainedSkill(slotIndex, profile);
            return;
        }

        var skillCooldown = GetCooldown(profile.Skill);
        if (!skillCooldown.IsReady)
        {
            return;
        }

        if (!IsInTown && !TryPayFor(profile))
        {
            RaiseMessage(DescribeMissingCost(profile));
            return;
        }

        skillCooldown.Start(profile.Skill.IsQuick ? profile.Cooldown / Style.AttackSpeedMultiplier : profile.Cooldown);
        ShowAttack();
        Vitals.Resource?.Gain(profile.Skill.ResourceOnCast);
        var empoweredProfile = Powers.Empower(Style.Empower(EmpowerWithResource(profile)));
        SkillCast?.Invoke(
            new SkillCast(this, empoweredProfile, ToGlobal(HandPosition), aimDirection, aimPosition));
    }

    private void ToggleSustainedSkill(int slotIndex, SkillProfile profile)
    {
        if (_sustainedSkills.WasHeld(slotIndex))
        {
            return;
        }

        var skillCooldown = GetCooldown(profile.Skill);
        if (_sustainedSkills.IsActive(profile.Skill.Id))
        {
            skillCooldown.Start(_sustainedSkills.Stop(profile.Skill.Id));
            RaiseMessage(Localize($"{profile.Skill.Name} desligado"));
            return;
        }

        if (!skillCooldown.IsReady)
        {
            return;
        }

        CastSustainedSkill(profile);
    }

    private void RenewSustainedSkill(SkillDefinition skill)
    {
        var profile = Character.Skills.CreateProfile(skill);
        if (!IsAlive || !profile.IsSustained || !Character.Skills.IsLearned(skill.Id))
        {
            _sustainedSkills.Stop(skill.Id);
            return;
        }

        CastSustainedSkill(profile);
    }

    private void CastSustainedSkill(SkillProfile profile)
    {
        if (!IsInTown && !TryPayFor(profile))
        {
            _sustainedSkills.Stop(profile.Skill.Id);
            RaiseMessage(Powers.IsFedByLife(profile)
                ? Localize($"Sem vida: {profile.Skill.Name} desligado")
                : Localize($"Sem mana: {profile.Skill.Name} desligado"));
            return;
        }

        _sustainedSkills.Schedule(profile.Skill, profile.Duration);
        SkillCast?.Invoke(new SkillCast(
            this, Powers.Fortify(profile), ToGlobal(HandPosition), Vector2.Right, GlobalPosition));
    }

    private string DescribeMissingCost(SkillProfile profile)
    {
        if (Powers.IsFedByLife(profile))
        {
            return Localize("Vida insuficiente");
        }

        return profile.Skill.ResourceCost > 0f && Vitals.Resource is { } resource
            ? Localize($"{resource.Definition.Name} insuficiente")
            : Localize("Mana insuficiente");
    }

    private SkillProfile EmpowerWithResource(SkillProfile profile)
    {
        if (!profile.Skill.ConsumesResource || Vitals.Resource is not { } resource || IsInTown)
        {
            return profile;
        }

        var bonus = 1f + resource.SpendAll() * profile.Skill.DamagePerResourceSpent;
        return profile with { DamageMultiplier = profile.DamageMultiplier * bonus };
    }

    public void ShowAttack()
    {
        _attackCount++;
        _appearance.PlayAttack(_attackCooldown.IsReady ? AttackMotionSeconds : _attackCooldown.RemainingSeconds);
    }

    public void ShowSkill(SkillProfile profile, Vector2 direction)
    {
        _appearance.PlaySkill(profile, direction.Angle());
    }

    private Color GetBodyTint()
    {
        if (!_dashDuration.IsReady)
        {
            return DashTint;
        }

        return _slowDuration.IsReady ? Colors.White : SlowedTint;
    }

    public void RaiseMessage(string message)
    {
        if (!_messageCooldown.IsReady)
        {
            return;
        }

        _messageCooldown.Start(MessageInterval);
        MessageRaised?.Invoke(message);
    }
}

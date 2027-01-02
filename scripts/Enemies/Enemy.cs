using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Visuals;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies;

public partial class Enemy : CharacterBody2D
{
    private const float DamageGrowthPerLevel = 0.13f;
    private const float EliteHealthMultiplier = 5f;
    private const float EliteDamageMultiplier = 1.6f;
    private const float EliteScaleMultiplier = 1.45f;
    private const float EliteSpeedMultiplier = 1.25f;
    private const float EliteMaximumSpeed = 235f;
    private const float KnockbackSpeed = 230f;
    private const float KnockbackDecay = 9f;
    private const float FlashDuration = 0.08f;
    private const float HopSpeed = 10f;
    private const float HopHeight = 5f;
    private const float MinimumRunningSpeed = 20f;
    private const float BodyLift = 0.85f;
    private const float ReplicaSmoothing = 14f;
    private const float ReplicaTeleportDistance = 260f;
    private const float MinimumReplicaHealth = 1f;
    private const float ProvokedReach = 70f;
    private const float MaximumChaseSpeed = 245f;
    private const float MaximumFreeStep = 24f;

    private static readonly Color EliteTint = new(1f, 0.78f, 0.35f);
    private static readonly Color FrozenTint = new(0.45f, 0.8f, 1.5f);
    private static readonly Color StunnedTint = new(0.75f, 0.72f, 0.62f);
    private static readonly Color BleedingTint = new(1.2f, 0.72f, 0.7f);
    private static readonly Color ChilledTint = new(0.7f, 0.9f, 1.25f);
    private static readonly Color PoisonedTint = new(0.65f, 1.25f, 0.55f);
    private static readonly Color CursedTint = new(0.85f, 0.6f, 1.25f);
    private static readonly Color FallbackBurningTint = new(1.35f, 0.85f, 0.55f);
    private static readonly Action<float, Element> IgnorePeriodicDamage = (_, _) => { };
    private Action<float, Element>? _takePeriodicDamage;

    private Sprite2D _body = null!;
    private EnemyAnimator? _animator;
    private Color _baseTint = Colors.White;
    private Vector2 _bodyRestPosition;
    private Vector2 _bodyScale;
    private BodyMotion _motion = null!;
    private Vector2 _lastHitDirection;
    private Vector2 _knockback;
    private float _damage;
    private float _groupHealthMultiplier = 1f;
    private float _attackCooldown;
    private float _flashTimeLeft;
    private float _hopTime;
    private float _halfSize;
    private float _scaleMultiplier = 1f;
    private Vector2 _mirroredPosition;
    private bool _facesLeft;
    private Player? _allyPeriodicSource;
    private Player? _provoker;
    private float _provokedSecondsLeft;

    public event Action<Enemy, DamageHit>? Damaged;
    public event Action<Enemy, DamageHit>? Died;
    public event Action<Enemy, Vector2>? ShotFired;
    public event Action<Enemy, DamageHit>? HitReported;
    public event Action<Enemy, StatusApplication>? StatusReported;
    public event Action<Enemy, Vector2, float>? DragReported;

    public EnemyDefinition Definition { get; private set; } = null!;
    public DifficultyDefinition Difficulty { get; private set; } = null!;
    public StatusEffects Status { get; private set; } = null!;
    public Player? LastAttacker { get; set; }
    public int Level { get; private set; }
    public int NetworkId { get; set; }
    public int AttackCount { get; private set; }
    public bool IsReplica { get; private set; }
    public bool IsElite { get; private set; }
    public EliteTrait EliteTrait { get; private set; }
    public float DeathBlastRadius => EliteTrait == EliteTrait.Explosive
        ? Math.Max(Definition.DeathBlastRadius, EliteTraits.ExplosiveBlastRadius)
        : Definition.DeathBlastRadius;
    private float MoveSpeed => CalculateBaseSpeed() * Difficulty.MonsterSpeedMultiplier * SpeedFactor;
    public bool IsAwake { get; set; }
    public float FleeSpeed { get; set; }
    public Player? Provoker => _provokedSecondsLeft > 0f && IsInstanceValid(_provoker) ? _provoker : null;
    public virtual bool IgnoresDecoys => false;
    public float Health { get; private set; }
    public float MaximumHealth { get; private set; }
    public float HurtRadius { get; private set; }
    public float AttackDamage => _damage;
    public bool IsAlive => Health > 0f;
    public float HealthRatio => Health / MaximumHealth;
    public float ShadowRadius => _halfSize * 0.8f;
    public Vector2 HealthBarOffset => new(-ShadowRadius, _bodyRestPosition.Y * 2f - 10f);
    public bool DisplaysHealthBar => ShowsHealthBar && Health < MaximumHealth;
    public Vector2 Center => GlobalPosition + _bodyRestPosition;

    protected float AirHeight { get; set; }

    private Player? PeriodicSource => LastAttacker ?? _allyPeriodicSource;

    private bool HasEliteTexture => IsElite && Definition.Animation?.EliteTexturePath is not null;

    protected virtual bool ResistsControl => Definition.Speed <= 0f;
    protected virtual float HealthGrowthPerLevel => 0.38f;
    protected virtual float HealthMultiplier => Difficulty.HealthMultiplier;
    protected virtual ProgressionStep ProgressionStep => Difficulty.FindProgressionStep(Level);
    protected virtual bool ShowsHealthBar => true;

    protected virtual Color BodyShade => Colors.White;
    protected virtual float SpeedFactor => 1f;
    protected virtual Color HitTint => new(1.6f, 1.6f, 1.6f);

    private Color GetHitTint()
    {
        return GameSettings.ReducesFlashes ? _baseTint * GetStatusTint() : HitTint;
    }

    public bool HasAlertedAllies { get; set; }

    public void ScaleHealthForGroup(float multiplier)
    {
        if (!IsAlive || Mathf.IsEqualApprox(multiplier, _groupHealthMultiplier))
        {
            return;
        }

        var ratio = HealthRatio;
        MaximumHealth = MaximumHealth / _groupHealthMultiplier * multiplier;
        Health = MaximumHealth * ratio;
        _groupHealthMultiplier = multiplier;
        QueueRedraw();
    }

    public void Initialize(EnemySpawn spawn)
    {
        Definition = spawn.Definition;
        Level = spawn.Level;
        Difficulty = spawn.Difficulty;
        IsElite = spawn.IsElite;
        EliteTrait = IsElite ? EliteTraits.PickFor(spawn.Position) : EliteTrait.None;
        Position = spawn.Position;
        Status = new StatusEffects(ResistsControl);
        Status.Applied += ReportStatus;
        _scaleMultiplier = IsElite ? EliteScaleMultiplier : 1f;
        _baseTint = Definition.BodyTint * (IsElite && !HasEliteTexture ? EliteTint : Colors.White);
        MaximumHealth = Definition.Health
            * (1f + HealthGrowthPerLevel * (Level - 1))
            * HealthMultiplier
            * ProgressionStep.HealthMultiplier
            * (IsElite ? EliteHealthMultiplier : 1f);
        Health = MaximumHealth;
        _damage = Definition.Damage
            * CalculateDamageGrowth(Level)
            * Difficulty.DamageMultiplier
            * ProgressionStep.DamageMultiplier
            * (IsElite ? EliteDamageMultiplier : 1f);
        _hopTime = GD.Randf() * Mathf.Tau;
        ConfigureBody();
    }

    public void Empower(float healthMultiplier, float damageMultiplier)
    {
        MaximumHealth *= healthMultiplier;
        Health = MaximumHealth;
        _damage *= damageMultiplier;
        QueueRedraw();
    }

    public float GetResistance(Element element)
    {
        var baseResistance = Definition.Resistances?.GetValueOrDefault(element) ?? 0f;
        var armoredResistance = EliteTrait == EliteTrait.Armored ? EliteTraits.ArmoredResistance : 0f;
        var resistance = baseResistance + armoredResistance;
        return resistance > 0f
            ? Math.Min(DamageFormula.MaximumResistance, resistance + Difficulty.ResistanceBonus)
            : resistance;
    }

    public static float CalculateDamageGrowth(int level) => 1f + DamageGrowthPerLevel * (level - 1);

    public void AdvanceStatus(float elapsedSeconds)
    {
        _provokedSecondsLeft = Mathf.Max(0f, _provokedSecondsLeft - elapsedSeconds);
        _takePeriodicDamage ??= TakePeriodicDamage;
        Status.Advance(elapsedSeconds, IsReplica ? IgnorePeriodicDamage : _takePeriodicDamage);
    }

    public virtual void Advance(IEnemyTarget target, EnemySteering steering, float elapsedSeconds)
    {
        Pursue(target, steering, elapsedSeconds);
        RefreshAppearance(steering.TargetPosition.X < GlobalPosition.X, elapsedSeconds);
    }

    public void TakeDamage(DamageHit hit)
    {
        if (!IsAlive)
        {
            return;
        }

        var damageTakenMultiplier = IsReplica ? 1f : Status.DamageTakenMultiplier;
        var finalHit = hit with { Amount = LimitDamage(hit.Amount * damageTakenMultiplier) };
        if (!IsReplica)
        {
            LoseHealth(finalHit.Amount);
        }

        RememberAttacker(hit);
        QueueRedraw();
        ReactToHit(finalHit);
        Damaged?.Invoke(this, finalHit);
        if (IsReplica)
        {
            HitReported?.Invoke(this, finalHit);
            return;
        }

        if (IsAlive)
        {
            return;
        }

        Collapse(finalHit);
    }

    public void Provoke(Player provoker, float seconds)
    {
        if (seconds <= 0f || IsReplica || ResistsControl)
        {
            return;
        }

        _provoker = provoker;
        _provokedSecondsLeft = seconds;
    }

    public void Animate(float elapsedSeconds)
    {
        _animator?.Advance(elapsedSeconds);
        if (!VisualQuality.IsEnhanced)
        {
            PlaceBodyPlainly();
            return;
        }

        var visualSeconds = Status.IsFrozen ? 0f : elapsedSeconds * Status.SpeedMultiplier;
        var pose = _motion.Advance(IsAwake ? Velocity : Vector2.Zero, _facesLeft, visualSeconds);
        _body.Position = pose.Place(_bodyRestPosition) + Vector2.Up * AirHeight;
        _body.Rotation = pose.Lean;
        _body.Scale = _bodyScale * pose.Stretch;
        _body.FlipH = _motion.FacesLeft;
    }

    private void PlaceBodyPlainly()
    {
        var hopHeight = Definition.Speed > 0f && _animator is null ? HopHeight : 0f;
        _body.Position = _bodyRestPosition + Vector2.Up * (Mathf.Abs(Mathf.Sin(_hopTime)) * hopHeight + AirHeight);
        _body.Rotation = 0f;
        _body.Scale = _bodyScale;
        _body.FlipH = _facesLeft;
    }

    protected void ShowStrike(Vector2 direction)
    {
        _animator?.PlayAttack();
        _motion.Strike(direction);
    }

    public void Collapse(DamageHit hit)
    {
        if (IsQueuedForDeletion())
        {
            return;
        }

        Health = 0f;
        Died?.Invoke(this, hit);
        QueueFree();
    }

    public void BecomeReplica()
    {
        IsReplica = true;
        _mirroredPosition = GlobalPosition;
    }

    public void ClaimAuthority()
    {
        IsReplica = false;
    }

    public void Mirror(EnemyReplicaState state)
    {
        _mirroredPosition = state.Position;
        Health = Mathf.Clamp(state.Health, MinimumReplicaHealth, MaximumHealth);
        Status.Mirror(state.Statuses);
        QueueRedraw();
        if (state.AttackCount == AttackCount)
        {
            return;
        }

        AttackCount = state.AttackCount;
        ShowStrike(_facesLeft ? Vector2.Left : Vector2.Right);
    }

    public void SettleMirroredAttacks(int attackCount)
    {
        AttackCount = attackCount;
    }

    public void AdvanceReplica(float elapsedSeconds)
    {
        var previousPosition = GlobalPosition;
        var offset = _mirroredPosition - GlobalPosition;
        GlobalPosition = offset.Length() > ReplicaTeleportDistance
            ? _mirroredPosition
            : GlobalPosition.Lerp(_mirroredPosition, Mathf.Min(1f, ReplicaSmoothing * elapsedSeconds));
        Velocity = elapsedSeconds > 0f ? (GlobalPosition - previousPosition) / elapsedSeconds : Vector2.Zero;
        if (Mathf.Abs(Velocity.X) > MinimumRunningSpeed)
        {
            _facesLeft = Velocity.X < 0f;
        }

        RefreshAppearance(_facesLeft, elapsedSeconds);
    }

    public void ApplyAllyStatus(StatusApplication application, Player localPlayer)
    {
        _allyPeriodicSource = localPlayer;
        Status.Apply(application);
    }

    public bool CanBeExecuted(float healthThreshold)
    {
        return IsAlive && !ResistsControl && HealthRatio <= healthThreshold;
    }

    public void Execute(Player source, Element element)
    {
        TakeDamage(new DamageHit(Health, true, Vector2.Zero, source, element));
    }

    public FallenBody? CreateFallenBody()
    {
        return Definition.Animation is { } animation
            ? FallenBody.Create(Position, _body, animation.Death, VisualQuality.IsEnhanced ? _lastHitDirection : Vector2.Zero)
            : null;
    }

    public void Drag(Vector2 destination, float speed)
    {
        if (ResistsControl)
        {
            return;
        }

        if (IsReplica)
        {
            DragReported?.Invoke(this, destination, speed);
            return;
        }

        var offset = destination - Center;
        _knockback = offset.Normalized() * Mathf.Min(speed, offset.Length() * KnockbackDecay);
    }

    protected virtual float LimitDamage(float amount) => amount;

    protected void RestoreHealth()
    {
        Health = MaximumHealth;
        QueueRedraw();
    }

    protected void Heal(float amount, float limit)
    {
        Health = Mathf.Max(Health, Mathf.Min(Health + amount, limit));
        QueueRedraw();
    }

    protected virtual void LoseHealth(float amount)
    {
        Health -= amount;
    }

    protected void Pursue(IEnemyTarget target, EnemySteering steering, float elapsedSeconds)
    {
        _attackCooldown = Mathf.Max(0f, _attackCooldown - elapsedSeconds);
        _knockback = _knockback.Lerp(Vector2.Zero, Mathf.Min(1f, KnockbackDecay * elapsedSeconds));
        var velocity = (CalculatePursuit(steering) + steering.Separation) * Status.SpeedMultiplier + _knockback;
        Velocity = velocity;
        if (Definition.Speed > 0f)
        {
            Move(velocity, steering.IsAwayFromWalls, elapsedSeconds);
        }

        TryAttack(target, steering);
    }

    private void Move(Vector2 velocity, bool isAwayFromWalls, float elapsedSeconds)
    {
        var displacement = velocity * elapsedSeconds;
        if (isAwayFromWalls && displacement.LengthSquared() < MaximumFreeStep * MaximumFreeStep)
        {
            GlobalPosition += displacement;
            return;
        }

        MoveAndSlide();
    }

    protected void UpdateAppearance(IEnemyTarget target, float elapsedSeconds)
    {
        RefreshAppearance(target.GlobalPosition.X < GlobalPosition.X, elapsedSeconds);
    }

    private void RefreshAppearance(bool facesLeft, float elapsedSeconds)
    {
        _hopTime += elapsedSeconds * HopSpeed * Status.SpeedMultiplier;
        _flashTimeLeft = Mathf.Max(0f, _flashTimeLeft - elapsedSeconds);
        _facesLeft = facesLeft;
        _body.Modulate = _flashTimeLeft > 0f ? GetHitTint() : _baseTint * GetStatusTint();
        _body.SelfModulate = BodyShade;
        _animator?.UpdateMovement(Velocity, Velocity.Length() > MinimumRunningSpeed, Status.SpeedMultiplier);
    }

    private Color GetStatusTint()
    {
        if (Status.IsFrozen)
        {
            return FrozenTint;
        }

        if (Status.IsStunned)
        {
            return StunnedTint;
        }

        if (Status.IsBleeding)
        {
            return BleedingTint;
        }

        if (Status.IsCursed)
        {
            return CursedTint;
        }

        if (Status.IsPoisoned)
        {
            return PoisonedTint;
        }

        if (Status.IsBurning)
        {
            return PeriodicSource?.Character.GetPalette(Element.Fire).BodyTint ?? FallbackBurningTint;
        }

        return Status.IsChilled ? ChilledTint : Colors.White;
    }

    private void TakePeriodicDamage(float amount, Element element)
    {
        if (PeriodicSource is not { } source)
        {
            return;
        }

        var isFromAlly = LastAttacker is null;
        TakeDamage(new DamageHit(amount, false, Vector2.Zero, source, element, true, IsFromAlly: isFromAlly));
    }

    private void ReportStatus(StatusApplication application)
    {
        if (!IsReplica)
        {
            return;
        }

        StatusReported?.Invoke(this, application);
    }

    private void RememberAttacker(DamageHit hit)
    {
        if (hit.IsFromAlly)
        {
            return;
        }

        LastAttacker = hit.Source;
    }

    private void ReactToHit(DamageHit hit)
    {
        if (hit.IsPeriodic)
        {
            return;
        }

        _flashTimeLeft = FlashDuration;
        _lastHitDirection = hit.Direction;
        _motion.Recoil(hit.Direction);
        _knockback = hit.Direction * KnockbackSpeed * Definition.KnockbackFactor / _scaleMultiplier;
    }

    private void ConfigureBody()
    {
        var visualScale = Definition.Scale * _scaleMultiplier;
        var texture = TextureCache.Load(
            HasEliteTexture
                ? Definition.Animation!.EliteTexturePath!
                : Definition.Animation?.SheetPath ?? Definition.TexturePath);
        var density = Definition.Animation?.Density ?? ArtResolution.SpriteDensity;
        var bodyHeight = Definition.Animation?.BodyHeight ?? Mathf.RoundToInt(texture.GetHeight() / ArtResolution.SpriteDensity);
        _halfSize = bodyHeight / 2f * visualScale;
        _body = GetNode<Sprite2D>("Body");
        _body.Texture = texture;
        _bodyScale = Vector2.One * visualScale / density;
        _body.Scale = _bodyScale;
        _body.PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        _body.Modulate = _baseTint;
        _bodyRestPosition = Vector2.Up * _halfSize * BodyLift;
        _body.Position = _bodyRestPosition;
        ConfigureAnimation(bodyHeight);
        _motion = new BodyMotion(_halfSize, visualScale, _animator is not null);
        ShowEliteTrait();

        HurtRadius = _halfSize * 0.85f;
        var hurtShape = GetNode<CollisionShape2D>("Hurtbox/Shape");
        hurtShape.Shape = new CircleShape2D { Radius = HurtRadius };
        hurtShape.Position = _bodyRestPosition * 0.8f;
    }

    private float CalculateBaseSpeed()
    {
        if (!IsElite)
        {
            return Definition.Speed;
        }

        var traitMultiplier = EliteTrait == EliteTrait.Swift ? EliteTraits.SwiftSpeedMultiplier : 1f;
        var eliteSpeed = Definition.Speed * EliteSpeedMultiplier * traitMultiplier;
        return Math.Max(Definition.Speed, Math.Min(eliteSpeed, EliteMaximumSpeed));
    }

    private void ShowEliteTrait()
    {
        if (EliteTrait == EliteTrait.None)
        {
            return;
        }

        var traitLabel = new Label
        {
            Text = EliteTraits.Describe(EliteTrait),
            HorizontalAlignment = HorizontalAlignment.Center,
            Size = new Vector2(120f, 20f),
            Position = new Vector2(-60f, -_halfSize * 2f - 34f),
            ZIndex = 5
        };
        traitLabel.AddThemeColorOverride("font_color", EliteTraits.FindColor(EliteTrait));
        traitLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
        traitLabel.AddThemeConstantOverride("outline_size", 4);
        traitLabel.AddThemeFontSizeOverride("font_size", 13);
        AddChild(traitLabel);
    }

    private void ConfigureAnimation(int bodyHeight)
    {
        if (Definition.Animation is not { } animation)
        {
            return;
        }

        var frameHeight = _body.Texture.GetHeight() / animation.RowCount;
        _body.Offset = Vector2.Up * (frameHeight - bodyHeight * animation.Density * BodyLift) / 2f;
        _animator = new EnemyAnimator();
        _animator.Initialize(_body, animation);
    }

    private float GetAttackReach()
    {
        return Definition.IsRanged ? Definition.AttackRange : Definition.AttackRange * _scaleMultiplier;
    }

    private Vector2 CalculatePursuit(EnemySteering steering)
    {
        if (FleeSpeed > 0f)
        {
            return -steering.PursuitDirection * FleeSpeed;
        }

        var distance = GlobalPosition.DistanceTo(steering.TargetPosition);
        var preferredReach = Provoker is null ? GetAttackReach() * 0.8f : Math.Min(ProvokedReach, GetAttackReach() * 0.8f);
        var isWithinReach = distance < preferredReach;
        if (isWithinReach && steering.HasClearPath)
        {
            return Vector2.Zero;
        }

        return steering.PursuitDirection * FindPursuitSpeed(distance);
    }

    private float FindPursuitSpeed(float distance)
    {
        if (distance < Definition.ChaseDistance || Definition.ChaseSpeed <= Definition.Speed)
        {
            return MoveSpeed;
        }

        var chaseSpeed = MoveSpeed * Definition.ChaseSpeed / Definition.Speed;
        return Math.Max(MoveSpeed, Math.Min(MaximumChaseSpeed, chaseSpeed));
    }

    private void TryAttack(IEnemyTarget target, EnemySteering steering)
    {
        if (_attackCooldown > 0f || _damage <= 0f || Status.IsImmobilized)
        {
            return;
        }

        var isOutOfReach = GlobalPosition.DistanceTo(steering.TargetPosition) > GetAttackReach();
        if (isOutOfReach || (Definition.IsRanged && !steering.HasClearPath))
        {
            return;
        }

        _attackCooldown = Definition.AttackInterval;
        AttackCount++;
        ShowStrike(Center.DirectionTo(steering.TargetPosition));
        if (Definition.IsRanged)
        {
            ShotFired?.Invoke(this, Center.DirectionTo(steering.TargetPosition));
            return;
        }

        target.TakeDamage(_damage, Definition.AttackElement, Definition.SlowOnHit);
    }
}

using ArpgBase.Combat;
using ArpgBase.Combat.Hazards;
using ArpgBase.Enemies.BossActions;
using ArpgBase.Enemies.BossPatterns;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies;

public partial class Boss : Enemy
{
    public const int FinalPhase = 3;

    private const float VulnerableDamageMultiplier = 1.5f;
    private const float FurySpeedBonus = 0.1f;
    private const int MaximumFury = 4;
    private const float SubmergedOpacity = 0.1f;
    private const float HeatSpeedBonus = 0.5f;
    private const float MinimumCoolableHeat = 0.3f;
    private const float CrackedArmorSeconds = 5f;
    private const float HeatPrecision = 0.1f;
    private const float MeltInterval = 0.4f;
    private const float MeltRadius = 44f;
    private const float MeltWarningSeconds = 0.5f;
    private const float MeltSeconds = 4f;
    private static readonly Color OverheatedShade = new(1.7f, 0.72f, 0.5f);
    private const int RippleCount = 3;
    private const float RippleSeconds = 1.1f;

    private static readonly Dictionary<BossPatternKind, IBossPattern> Patterns = new()
    {
        [BossPatternKind.Ember] = new EmberPattern(),
        [BossPatternKind.Tide] = new TidePattern(),
        [BossPatternKind.Winter] = new WinterPattern(),
        [BossPatternKind.Forge] = new ForgePattern(),
        [BossPatternKind.Seismic] = new SeismicPattern(),
        [BossPatternKind.Void] = new VoidPattern(),
        [BossPatternKind.Plague] = new PlaguePattern(),
        [BossPatternKind.Clockwork] = new ClockworkPattern(),
        [BossPatternKind.Convergence] = new ConvergencePattern(),
        [BossPatternKind.Eclipse] = new EclipsePattern()
    };

    private readonly Queue<IBossAction> _plannedActions = [];

    private IBossAction? _currentAction;
    private Func<Vector2, Enemy> _spawnMinion = null!;
    private int _rotationIndex;
    private int _fury;
    private float _secondsUntilMelt;
    private bool _hasOpenedFight;

    public event Action<string>? Announced;
    public event Action<Enemy>? MinionSummoned;

    public Func<float, IEnumerable<IEnemyTarget>> FindTargetsNear { get; set; } = _ => [];

    public BossDefinition Traits { get; private set; } = null!;
    public HazardField Hazards { get; private set; } = null!;
    public ZoneLayout Layout { get; private set; } = null!;
    public Random Random { get; private set; } = null!;
    public Color SignatureColor { get; private set; }
    public int Phase { get; private set; } = 1;
    public bool IsShielded { get; set; }
    public bool IsVulnerable { get; set; }
    public bool IsSubmerged { get; set; }
    public float Heat { get; private set; }
    public bool IsHeating => Patterns[Traits.Pattern].FindSecondsToOverheat(Phase) is not null;

    public float FurySpeedMultiplier => 1f + _fury * FurySpeedBonus;

    public override bool IgnoresDecoys => true;

    protected override bool ResistsControl => true;
    protected override bool ShowsHealthBar => false;
    protected override float HealthGrowthPerLevel => 0.22f;
    protected override float HealthMultiplier => Difficulty.BossHealthMultiplier;
    protected override ProgressionStep ProgressionStep => DifficultyDefinition.InitialStep;
    protected override float SpeedFactor => 1f + HeatSpeedBonus * Heat;
    protected override Color BodyShade => IsSubmerged
        ? new Color(Colors.White, SubmergedOpacity)
        : Colors.White.Lerp(OverheatedShade, Heat);
    protected override Color HitTint => new(1.35f, 1.3f, 1.3f);

    private float NextPhaseThreshold => Phase >= FinalPhase ? 0f : 1f - Phase / (float)FinalPhase;

    public void Prepare(
        BossDefinition traits,
        HazardField hazards,
        ZoneLayout layout,
        Func<Vector2, Enemy> spawnMinion,
        Random random)
    {
        Traits = traits;
        SignatureColor = Color.FromHtml(traits.ColorHex);
        Hazards = hazards;
        Layout = layout;
        Random = random;
        _spawnMinion = spawnMinion;
    }

    public void Unleash(IHazard hazard)
    {
        Hazards.Add(hazard, Definition.AttackElement);
    }

    public override void Advance(IEnemyTarget target, EnemySteering steering, float elapsedSeconds)
    {
        AdvanceHeat(elapsedSeconds);
        _currentAction ??= SelectNextAction();
        if (_currentAction.Advance(this, target, elapsedSeconds))
        {
            _currentAction = null;
        }

        UpdateAppearance(target, elapsedSeconds);
        QueueRedraw();
    }

    public void Chase(IEnemyTarget target, float elapsedSeconds)
    {
        var pursuitDirection = GlobalPosition.DirectionTo(target.GlobalPosition);
        Pursue(target, new EnemySteering(target.GlobalPosition, pursuitDirection, Vector2.Zero, true), elapsedSeconds);
    }

    public void Lift(float height)
    {
        AirHeight = Mathf.Max(0f, height);
    }

    public void PlanAction(IBossAction action)
    {
        _plannedActions.Enqueue(action);
    }

    public KinematicCollision2D? Move(Vector2 velocity)
    {
        Velocity = velocity * Status.SpeedMultiplier;
        MoveAndSlide();
        return GetSlideCollisionCount() > 0 ? GetLastSlideCollision() : null;
    }

    public List<Enemy> SummonMinions()
    {
        return SummonMinionsAt(Layout.CrystalCells.Take(Traits.MinionCount).Select(ZoneLayout.ToPosition));
    }

    public List<Enemy> SummonMinionsAt(IEnumerable<Vector2> positions)
    {
        var minions = positions.Select(_spawnMinion).ToList();
        minions.ForEach(minion => MinionSummoned?.Invoke(minion));
        return minions;
    }

    public static bool IsStanding(Enemy minion)
    {
        return IsInstanceValid(minion) && minion.IsAlive && !minion.IsQueuedForDeletion();
    }

    public void Absorb(Enemy minion, float healedHealthShare)
    {
        var phaseCeiling = MaximumHealth * (1f - (Phase - 1) / (float)FinalPhase);
        Heal(MaximumHealth * healedHealthShare, phaseCeiling);
        _fury = Math.Min(MaximumFury, _fury + 1);
        Discard(minion);
    }

    public void CalmDown()
    {
        _fury = 0;
    }

    public bool TryCoolDown()
    {
        if (IsReplica)
        {
            return IsVulnerable || Heat >= MinimumCoolableHeat;
        }

        if (Heat < MinimumCoolableHeat)
        {
            return false;
        }

        Heat = 0f;
        _plannedActions.Clear();
        _currentAction = new StunnedAction(CrackedArmorSeconds, true);
        Announce(Localize("A armadura rachou! Ataque agora!"));
        return true;
    }

    private void AdvanceHeat(float elapsedSeconds)
    {
        if (IsVulnerable || Patterns[Traits.Pattern].FindSecondsToOverheat(Phase) is not { } secondsToOverheat)
        {
            return;
        }

        var wasOverheated = Heat >= 1f;
        Heat = Mathf.Min(1f, Heat + elapsedSeconds / secondsToOverheat);
        if (Heat < 1f)
        {
            return;
        }

        if (!wasOverheated)
        {
            Announce(Localize("Superaquecido! O chão derrete por onde ele passa!"));
        }

        MeltGround(elapsedSeconds);
    }

    private void MeltGround(float elapsedSeconds)
    {
        _secondsUntilMelt -= elapsedSeconds;
        if (_secondsUntilMelt > 0f)
        {
            return;
        }

        _secondsUntilMelt = MeltInterval;
        Unleash(new BurningGroundHazard(
            [GlobalPosition], MeltRadius, MeltWarningSeconds, MeltSeconds, Traits.OrbDamage));
    }

    public void Discard(Enemy minion)
    {
        minion.Collapse(new DamageHit(0f, false, Vector2.Zero, Hazards.LocalPlayer, Definition.AttackElement));
    }

    public void ResetFight()
    {
        RestoreHealth();
        Phase = 1;
        _rotationIndex = 0;
        _plannedActions.Clear();
        CalmDown();
        _hasOpenedFight = false;
        _currentAction = null;
        IsShielded = false;
        IsVulnerable = false;
        IsSubmerged = false;
        Heat = 0f;
        IsAwake = false;
        Lift(0f);
        Hazards.Clear();
        GlobalPosition = Layout.Bounds.GetCenter();
    }

    public BossFightState DescribeFight()
    {
        return new BossFightState(Phase, IsShielded, IsVulnerable, IsSubmerged, Mathf.Snapped(Heat, HeatPrecision));
    }

    public void MirrorFight(BossFightState fight)
    {
        Phase = Math.Clamp(fight.Phase, 1, FinalPhase);
        IsShielded = fight.IsShielded;
        IsVulnerable = fight.IsVulnerable;
        IsSubmerged = fight.IsSubmerged;
        Heat = fight.Heat;
        QueueRedraw();
    }

    public void Announce(string message)
    {
        Announced?.Invoke(message);
    }

    public override void _Draw()
    {
        base._Draw();
        if (IsSubmerged)
        {
            DrawRipples();
        }

        if (!IsShielded)
        {
            return;
        }

        var shieldCenter = Center - GlobalPosition;
        DrawCircle(shieldCenter, HurtRadius * 1.25f, new Color(SignatureColor, 0.22f));
        DrawArc(shieldCenter, HurtRadius * 1.25f, 0f, Mathf.Tau, 48, SignatureColor, 5f);
    }

    private void DrawRipples()
    {
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, 0.5f));
        DrawCircle(Vector2.Zero, HurtRadius, new Color(0.02f, 0.12f, 0.2f, 0.55f));
        for (var rippleIndex = 0; rippleIndex < RippleCount; rippleIndex++)
        {
            var progress = Mathf.PosMod(Time.GetTicksMsec() / 1000f / RippleSeconds + rippleIndex / (float)RippleCount, 1f);
            var radius = HurtRadius * Mathf.Lerp(0.6f, 1.9f, progress);
            DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 40, new Color(0.8f, 0.97f, 1f, 0.8f * (1f - progress)), 5f);
        }

        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    protected override float LimitDamage(float amount)
    {
        if (IsShielded)
        {
            return 0f;
        }

        var damage = IsVulnerable ? amount * VulnerableDamageMultiplier : amount;
        var healthAboveThreshold = Health - MaximumHealth * NextPhaseThreshold;
        return Phase >= FinalPhase ? damage : Mathf.Clamp(damage, 0f, Mathf.Max(0f, healthAboveThreshold));
    }

    private IBossAction SelectNextAction()
    {
        if (!_hasOpenedFight)
        {
            _hasOpenedFight = true;
            if (Patterns[Traits.Pattern].CreateFightOpening() is { } fightOpening)
            {
                return fightOpening;
            }
        }

        if (_plannedActions.TryDequeue(out var plannedAction))
        {
            return plannedAction;
        }

        if (Phase < FinalPhase && HealthRatio <= NextPhaseThreshold + 0.001f)
        {
            return StartNextPhase();
        }

        _rotationIndex++;
        if (_rotationIndex % 2 == 1)
        {
            return new PursueAction(Patterns[Traits.Pattern].FindPursuitSeconds(Phase));
        }

        var pattern = Patterns[Traits.Pattern];
        IReadOnlyList<IBossAction> attacks = Traits.IsTormented && pattern.CreateTormentAttack(Phase) is { } tormentAttack
            ? [.. pattern.CreateAttacks(Phase), tormentAttack]
            : pattern.CreateAttacks(Phase);
        return attacks[_rotationIndex / 2 % attacks.Count];
    }

    private IBossAction StartNextPhase()
    {
        Phase++;
        _rotationIndex = 0;
        IsVulnerable = false;
        return Patterns[Traits.Pattern].CreatePhaseOpening(Phase);
    }
}

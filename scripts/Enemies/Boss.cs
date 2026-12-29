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

    public override bool IgnoresDecoys => true;

    protected override bool ResistsControl => true;
    protected override bool ShowsHealthBar => false;
    protected override float HealthGrowthPerLevel => 0.22f;
    protected override float HealthMultiplier => Difficulty.BossHealthMultiplier;
    protected override ProgressionStep ProgressionStep => DifficultyDefinition.InitialStep;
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
        var minions = Layout.CrystalCells
            .Take(Traits.MinionCount)
            .Select(cell => _spawnMinion(ZoneLayout.ToPosition(cell)))
            .ToList();
        minions.ForEach(minion => MinionSummoned?.Invoke(minion));
        return minions;
    }

    public void ResetFight()
    {
        RestoreHealth();
        Phase = 1;
        _rotationIndex = 0;
        _plannedActions.Clear();
        _currentAction = null;
        IsShielded = false;
        IsVulnerable = false;
        IsAwake = false;
        Lift(0f);
        Hazards.Clear();
        GlobalPosition = Layout.Bounds.GetCenter();
    }

    public void MirrorFight(int phase, bool isShielded, bool isVulnerable)
    {
        Phase = Math.Clamp(phase, 1, FinalPhase);
        IsShielded = isShielded;
        IsVulnerable = isVulnerable;
        QueueRedraw();
    }

    public void Announce(string message)
    {
        Announced?.Invoke(message);
    }

    public override void _Draw()
    {
        base._Draw();
        if (!IsShielded)
        {
            return;
        }

        var shieldCenter = Center - GlobalPosition;
        DrawCircle(shieldCenter, HurtRadius * 1.25f, new Color(SignatureColor, 0.22f));
        DrawArc(shieldCenter, HurtRadius * 1.25f, 0f, Mathf.Tau, 48, SignatureColor, 5f);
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
            return new PursueAction(Phase);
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

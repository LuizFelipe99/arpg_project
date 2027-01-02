using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using ArpgBase.Visuals;
using Godot;

namespace ArpgBase.Combat.Spells;

public partial class Minion : Node2D, IDecoy
{
    private const int FrameColumns = 6;
    private const int FrameHeight = 192;
    private const float SpriteScale = 2f / ArtResolution.SpriteDensity;
    private const float MoveSpeed = 230f;
    private const float HuntRange = 420f;
    private const float LeashRange = 520f;
    private const float RecallDistance = 900f;
    private const float SlotTolerance = 14f;
    private const float FadeSeconds = 0.4f;
    private const float BodyHalfSize = 30f;
    private const float BurstRadius = 110f;

    private static readonly AnimationRow Idle = new(0, 4, 6f);
    private static readonly AnimationRow Run = new(1, 6, 11f);
    private static readonly AnimationRow Strike = new(2, 5, 14f);

    private readonly Sprite2D _sprite = new();
    private readonly BodyMotion _motion = new(BodyHalfSize, 1f, true);

    private MinionOrders _orders = null!;
    private SpellToolkit _toolkit = null!;
    private Enemy? _aimedEnemy;
    private Vector2 _slotOffset;
    private float _lifeLeft;
    private float _healthRatio = 1f;
    private bool _isLeaving;
    private float _attackCooldown;
    private float _windupLeft;
    private float _frameClock;
    private bool _facesLeft;
    private Vector2 _previousPosition;
    private AnimationRow _row = Idle;

    private SkillCast Cast => _orders.Cast;
    private bool IsEternal => Cast.Profile.HasEternalMinions;

    public Player Summoner => Cast.Caster;
    public bool CanBeTargeted => !IsExpired;
    public MinionKey Key { get; private set; }
    public bool FollowsAcrossZones => IsEternal && IsStanding && !Summoner.IsEcho;
    public bool IsStanding => _lifeLeft > FadeSeconds;
    public bool IsExpired => _lifeLeft <= 0f || !IsInstanceValid(this);

    public void Initialize(MinionOrders orders, int index, SpellToolkit toolkit)
    {
        _toolkit = toolkit;
        _lifeLeft = orders.Cast.Profile.Duration;
        Key = new MinionKey(orders.Squad.Definition.Id, index);
        Follow(orders);
        GlobalPosition = Summoner.GlobalPosition + _slotOffset;
        _previousPosition = GlobalPosition;
        DressSprite(orders.Squad.Definition);
    }

    public void Follow(MinionOrders orders)
    {
        _orders = orders;
        _slotOffset = CreateSlotOffset(orders.Squad, Key.Index);
    }

    public void Regroup()
    {
        _aimedEnemy = null;
        GlobalPosition = Summoner.GlobalPosition + _slotOffset;
        ResetPhysicsInterpolation();
    }

    private static Vector2 CreateSlotOffset(MinionSquad squad, int index)
    {
        var angle = Mathf.Tau * index / squad.Count + Mathf.DegToRad(squad.Definition.FormationDegrees);
        return Vector2.FromAngle(angle) * squad.Definition.FormationRadius;
    }

    private void DressSprite(MinionDefinition definition)
    {
        _sprite.Texture = GD.Load<Texture2D>(definition.TexturePath);
        _sprite.Hframes = FrameColumns;
        _sprite.Vframes = _sprite.Texture.GetHeight() / FrameHeight;
        _sprite.Scale = Vector2.One * SpriteScale;
        _sprite.Offset = new Vector2(0f, -FrameHeight / 2f);
        _sprite.Modulate = Color.FromHtml(definition.TintHex);
        AddChild(_sprite);
    }

    public override void _EnterTree()
    {
        _toolkit.Horde.RegisterDecoy(this);
        Summoner.Minions.Add(this);
    }

    public override void _ExitTree()
    {
        _toolkit.Horde.UnregisterDecoy(this);
        Summoner.Minions.Remove(this);
    }

    public void TakeDamage(float amount, Element element, float slow = 0f)
    {
        if (!IsStanding)
        {
            return;
        }

        var stats = Summoner.Character.Stats;
        _healthRatio -= stats.CalculateDamageTaken(amount, element) / (stats.MaximumHealth * _orders.Squad.HealthRatio);
        if (_healthRatio > 0f)
        {
            return;
        }

        Dismiss();
        Summoner.Minions.MarkFallen(Key);
        Summoner.Minions.ReportSlain(Key);
    }

    public void Dismiss()
    {
        _isLeaving = true;
        _lifeLeft = Math.Min(_lifeLeft, FadeSeconds);
    }

    public override void _Process(double delta)
    {
        var seconds = (float)delta;
        AgeBy(seconds);
        _attackCooldown -= seconds;
        if (!IsInstanceValid(Summoner))
        {
            QueueFree();
            return;
        }

        if (_lifeLeft <= 0f)
        {
            Expire();
            return;
        }

        Modulate = new Color(1f, 1f, 1f, Math.Clamp(_lifeLeft / FadeSeconds, 0f, 1f));
        Act(seconds);
        Animate(seconds);
    }

    private void AgeBy(float seconds)
    {
        if (IsEternal && !_isLeaving)
        {
            return;
        }

        _lifeLeft -= seconds;
    }

    private void Expire()
    {
        if (!_isLeaving)
        {
            Summoner.Minions.MarkFallen(Key);
        }

        if (Cast.Profile.Has(SkillTransformation.Exploding))
        {
            _toolkit.Explode(
                GlobalPosition,
                BurstRadius,
                Cast,
                SpellToolkit.CreateSecondaryPower(Cast.FocusOn(SkillTransformation.Exploding)));
        }

        QueueFree();
    }

    private void Act(float seconds)
    {
        var caster = Summoner;
        if (GlobalPosition.DistanceTo(caster.GlobalPosition) > RecallDistance)
        {
            GlobalPosition = caster.GlobalPosition + _slotOffset;
        }

        if (_aimedEnemy is not null)
        {
            FinishAttack(seconds);
            return;
        }

        if (FindTarget(caster) is { } target)
        {
            Engage(target, seconds);
            return;
        }

        var slot = caster.GlobalPosition + _slotOffset;
        if (GlobalPosition.DistanceTo(slot) <= SlotTolerance)
        {
            Play(_row == Strike ? _row : Idle);
            return;
        }

        MoveToward(slot, seconds);
    }

    private Enemy? FindTarget(Player caster)
    {
        return _toolkit.FindNearest(GlobalPosition, HuntRange)
            .FirstOrDefault(enemy => enemy.Center.DistanceTo(caster.GlobalPosition) <= LeashRange);
    }

    private void Engage(Enemy target, float seconds)
    {
        if (GlobalPosition.DistanceTo(target.Center) > _orders.Attack.Reach)
        {
            MoveToward(target.Center, seconds);
            return;
        }

        _facesLeft = target.Center.X < GlobalPosition.X;
        if (_attackCooldown > 0f)
        {
            return;
        }

        if (!_orders.Attack.CanReach(GlobalPosition, target))
        {
            MoveToward(target.Center, seconds);
            return;
        }

        _attackCooldown = Cast.Profile.Skill.PulseInterval / _orders.Squad.Pace;
        _windupLeft = _orders.Squad.Definition.WindupSeconds;
        _aimedEnemy = target;
        Play(Strike, true);
        _motion.Strike(GlobalPosition.DirectionTo(target.Center));
        FinishAttack(0f);
    }

    private void FinishAttack(float seconds)
    {
        _windupLeft -= seconds;
        if (_windupLeft > 0f)
        {
            return;
        }

        if (IsInstanceValid(_aimedEnemy) && _aimedEnemy!.IsAlive)
        {
            _orders.Attack.Strike(GlobalPosition, _aimedEnemy);
        }

        _aimedEnemy = null;
    }

    private void MoveToward(Vector2 destination, float seconds)
    {
        var step = GlobalPosition.DirectionTo(destination) * MoveSpeed * seconds;
        GlobalPosition += step.LimitLength(GlobalPosition.DistanceTo(destination));
        _facesLeft = step.X < 0f;
        if (_row != Strike)
        {
            Play(Run);
        }
    }

    private void Play(AnimationRow row, bool restart = false)
    {
        if (_row == row && !restart)
        {
            return;
        }

        _row = row;
        _frameClock = 0f;
    }

    private void Animate(float seconds)
    {
        _frameClock += seconds;
        var frame = (int)(_frameClock * _row.FramesPerSecond);
        if (_row == Strike && frame >= _row.FrameCount)
        {
            Play(Idle);
            frame = 0;
        }

        _sprite.Frame = _row.Row * FrameColumns + frame % _row.FrameCount;
        PlaceSprite(seconds);
    }

    private void PlaceSprite(float seconds)
    {
        var velocity = seconds > 0f ? (GlobalPosition - _previousPosition) / seconds : Vector2.Zero;
        _previousPosition = GlobalPosition;
        if (!VisualQuality.IsEnhanced)
        {
            _sprite.Position = Vector2.Zero;
            _sprite.Rotation = 0f;
            _sprite.Scale = Vector2.One * SpriteScale;
            _sprite.FlipH = _facesLeft;
            return;
        }

        var pose = _motion.Advance(velocity.LimitLength(MoveSpeed), _facesLeft, seconds);
        _sprite.Position = pose.Place(Vector2.Zero);
        _sprite.Rotation = pose.Lean;
        _sprite.Scale = Vector2.One * SpriteScale * pose.Stretch;
        _sprite.FlipH = _motion.FacesLeft;
    }

    private readonly record struct AnimationRow(int Row, int FrameCount, float FramesPerSecond);
}

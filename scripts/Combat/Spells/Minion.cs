using ArpgBase.Enemies;
using ArpgBase.Skills;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Spells;

public partial class Minion : Node2D
{
    private const string TexturePath = "res://assets/pixel_crawler/skeletons/grunt.png";
    private const int FrameColumns = 6;
    private const int FrameRows = 4;
    private const float SpriteScale = 2f;
    private const float MoveSpeed = 230f;
    private const float HuntRange = 420f;
    private const float LeashRange = 520f;
    private const float RecallDistance = 900f;
    private const float SlotTolerance = 14f;
    private const float FadeSeconds = 0.4f;
    private const float BurstRadius = 110f;

    private static readonly Color Tint = new(0.78f, 1f, 0.78f);
    private static readonly AnimationRow Idle = new(0, 4, 6f);
    private static readonly AnimationRow Run = new(1, 6, 11f);
    private static readonly AnimationRow Strike = new(2, 5, 14f);

    private readonly Sprite2D _sprite = new();

    private SkillCast _cast;
    private SpellToolkit _toolkit = null!;
    private ImpactEffects _impactEffects = null!;
    private Vector2 _slotOffset;
    private float _lifeLeft;
    private float _attackCooldown;
    private float _frameClock;
    private AnimationRow _row = Idle;

    public bool IsExpired => _lifeLeft <= 0f || !IsInstanceValid(this);

    public void Initialize(SkillCast cast, SpellToolkit toolkit, ImpactEffects impactEffects, Vector2 slotOffset)
    {
        _cast = cast;
        _toolkit = toolkit;
        _impactEffects = impactEffects;
        _slotOffset = slotOffset;
        _lifeLeft = cast.Profile.Duration;
        GlobalPosition = cast.Caster.GlobalPosition + slotOffset;
        _sprite.Texture = GD.Load<Texture2D>(TexturePath);
        _sprite.Hframes = FrameColumns;
        _sprite.Vframes = FrameRows;
        _sprite.Scale = Vector2.One * SpriteScale;
        _sprite.Offset = new Vector2(0f, -_sprite.Texture.GetHeight() / (float)FrameRows / 2f);
        _sprite.TextureFilter = TextureFilterEnum.Nearest;
        _sprite.Modulate = Tint;
        AddChild(_sprite);
    }

    public void Dismiss()
    {
        _lifeLeft = Math.Min(_lifeLeft, FadeSeconds);
    }

    public override void _Process(double delta)
    {
        var seconds = (float)delta;
        _lifeLeft -= seconds;
        _attackCooldown -= seconds;
        if (!IsInstanceValid(_cast.Caster))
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

    private void Expire()
    {
        if (_cast.Profile.Has(SkillTransformation.Exploding))
        {
            _toolkit.Explode(
                GlobalPosition,
                BurstRadius,
                _cast,
                SpellToolkit.CreateSecondaryPower(_cast.FocusOn(SkillTransformation.Exploding)));
        }

        QueueFree();
    }

    private void Act(float seconds)
    {
        var caster = _cast.Caster;
        if (GlobalPosition.DistanceTo(caster.GlobalPosition) > RecallDistance)
        {
            GlobalPosition = caster.GlobalPosition + _slotOffset;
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
        var reach = _cast.Profile.Radius;
        if (GlobalPosition.DistanceTo(target.Center) > reach)
        {
            MoveToward(target.Center, seconds);
            return;
        }

        _sprite.FlipH = target.Center.X < GlobalPosition.X;
        if (_attackCooldown > 0f)
        {
            return;
        }

        _attackCooldown = _cast.Profile.Skill.PulseInterval / DamageEstimator.CalculateMinionPace(_cast.Profile);
        Play(Strike, true);
        var struckEnemies = _toolkit.StrikeWithin(target.Center, reach, _cast, SpellToolkit.CreatePower(_cast));
        _impactEffects.AffectStruck(struckEnemies, _cast);
    }

    private void MoveToward(Vector2 destination, float seconds)
    {
        var step = GlobalPosition.DirectionTo(destination) * MoveSpeed * seconds;
        GlobalPosition += step.LimitLength(GlobalPosition.DistanceTo(destination));
        _sprite.FlipH = step.X < 0f;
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
    }

    private readonly record struct AnimationRow(int Row, int FrameCount, float FramesPerSecond);
}

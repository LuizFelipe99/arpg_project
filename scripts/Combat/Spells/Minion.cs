using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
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
    private const float BurstRadius = 110f;

    private static readonly AnimationRow Idle = new(0, 4, 6f);
    private static readonly AnimationRow Run = new(1, 6, 11f);
    private static readonly AnimationRow Strike = new(2, 5, 14f);

    private readonly Sprite2D _sprite = new();

    private SkillCast _cast;
    private SpellToolkit _toolkit = null!;
    private MinionSquad _squad = null!;
    private IMinionAttack _attack = null!;
    private Enemy? _aimedEnemy;
    private Vector2 _slotOffset;
    private float _lifeLeft;
    private float _health;
    private float _attackCooldown;
    private float _windupLeft;
    private float _frameClock;
    private AnimationRow _row = Idle;

    public Player Summoner => _cast.Caster;
    public bool CanBeTargeted => !IsExpired;
    public string DefinitionId => _squad.Definition.Id;
    public bool IsStanding => _lifeLeft > FadeSeconds;
    public bool IsExpired => _lifeLeft <= 0f || !IsInstanceValid(this);

    public void Initialize(
        SkillCast cast, MinionSquad squad, IMinionAttack attack, SpellToolkit toolkit, Vector2 slotOffset)
    {
        _cast = cast;
        _toolkit = toolkit;
        _squad = squad;
        _attack = attack;
        _slotOffset = slotOffset;
        _lifeLeft = cast.Profile.Duration;
        _health = cast.Caster.Character.Stats.MaximumHealth * squad.HealthRatio;
        GlobalPosition = cast.Caster.GlobalPosition + slotOffset;
        DressSprite(squad.Definition);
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

    public void TakeDamage(float amount, float slow = 0f)
    {
        _health -= amount * (1f - Summoner.Character.Stats.DamageReduction);
        if (_health > 0f)
        {
            return;
        }

        Dismiss();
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
        if (GlobalPosition.DistanceTo(target.Center) > _attack.Reach)
        {
            MoveToward(target.Center, seconds);
            return;
        }

        _sprite.FlipH = target.Center.X < GlobalPosition.X;
        if (_attackCooldown > 0f)
        {
            return;
        }

        if (!_attack.CanReach(GlobalPosition, target))
        {
            MoveToward(target.Center, seconds);
            return;
        }

        _attackCooldown = _cast.Profile.Skill.PulseInterval / _squad.Pace;
        _windupLeft = _squad.Definition.WindupSeconds;
        _aimedEnemy = target;
        Play(Strike, true);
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
            _attack.Strike(GlobalPosition, _aimedEnemy);
        }

        _aimedEnemy = null;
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

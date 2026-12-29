using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Online;

public partial class RemotePlayer : Node2D, IEnemyTarget
{
    private const float AttackMotionSeconds = 0.28f;
    private const float SlowestAttackSeconds = 0.7f;

    private readonly MotionPlayback _playback = new();

    private PlayerAppearance _appearance = null!;
    private string _memberName = string.Empty;
    private AuraSprite[] _auraLayers = [];
    private int _shownAttackCount;
    private float _secondsSinceAttack;
    private float _healthRatio = 1f;

    public event Action<float, Element, float>? Struck;

    public bool CanBeTargeted => _playback.HasStarted;

    public void Initialize(string memberName, PlayerLook look, GameCatalog catalog)
    {
        _memberName = memberName;
        _appearance = new PlayerAppearance(GetNode<Sprite2D>("Body"), GetNode<Sprite2D>("Staff"), look, catalog);
        _auraLayers = AuraSprite.Attach(this, look.Aura);
        Visible = false;
        Wear(look);
        AddHealthBar();
    }

    public void Wear(PlayerLook look)
    {
        _appearance.Wear(look);
        foreach (var auraLayer in _auraLayers)
        {
            auraLayer.Wear(look.Aura);
        }

        GetNode<Label>("NameLabel").Text = DescribeMember(look);
    }

    public void TakeDamage(float amount, Element element, float slow = 0f)
    {
        Struck?.Invoke(amount, element, slow);
    }

    public void Follow(double sentSeconds, PlayerMotion motion)
    {
        if (!_playback.HasStarted)
        {
            _shownAttackCount = motion.AttackCount;
        }

        _playback.Add(sentSeconds, motion);
    }

    public void ShowSkill(SkillDefinition skill, float seconds, Vector2 direction)
    {
        _appearance.PlaySkill(skill, seconds, direction.Angle());
    }

    public void ShowHealth(float healthRatio)
    {
        _healthRatio = healthRatio;
    }

    public override void _Process(double delta)
    {
        if (!_playback.HasStarted)
        {
            return;
        }

        _playback.Advance(delta);
        _secondsSinceAttack += (float)delta;
        var motion = _playback.Motion;
        GlobalPosition = motion.Position;
        ShowAttack(motion.AttackCount);
        _appearance.Advance(
            _playback.Velocity,
            Vector2.FromAngle(motion.AimAngle),
            motion.IsDashing ? Player.DashTint : Colors.White,
            (float)delta);
        _appearance.Lift(motion.LiftRatio);
        Visible = true;
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, 0.45f));
        DrawCircle(Vector2.Zero, 20f, new Color(0f, 0f, 0f, 0.4f));
    }

    private void AddHealthBar()
    {
        var healthBar = new OverheadBars();
        healthBar.Initialize(() => _healthRatio);
        AddChild(healthBar);
    }

    private void ShowAttack(int attackCount)
    {
        if (attackCount == _shownAttackCount)
        {
            return;
        }

        _shownAttackCount = attackCount;
        _appearance.PlayAttack(Mathf.Clamp(_secondsSinceAttack, AttackMotionSeconds, SlowestAttackSeconds));
        _secondsSinceAttack = 0f;
    }

    private string DescribeMember(PlayerLook look)
    {
        var level = Localize($"Nv. {look.Level} • {look.Class.Name}");
        return look.Title.IsEmpty ? $"{_memberName}\n{level}" : $"{_memberName}\n{look.Title.Name}\n{level}";
    }
}

using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players.Motions;
using ArpgBase.Skills;
using ArpgBase.Visuals;
using Godot;

namespace ArpgBase.Players;

public sealed class PlayerAppearance
{
    private const float WeaponDistance = 24f;
    private const float WeaponArtAngle = Mathf.Pi / 4f;
    private const float WeaponTipDistance = 24f;
    private const float MeleeRestAngle = -29f;
    private const float RaisedWeaponLift = 10f;
    private const float LeapHeight = 46f;
    private const float BobSpeed = 14f;
    private const float WalkSway = 4.5f;
    private const float IdleSway = 2.5f;
    private const float IdleSwaySpeed = 2.2f;
    private const float WalkingSpeedSquared = 400f;
    private const float RunLeanPerSpeed = 0.018f;
    private const float MaximumRunLean = 13f;
    private const float RunLeanSpeed = 90f;
    private const float FullTurn = 360f;
    private const float TurnTolerance = 1f;
    private const float NarrowestTurnScale = 0.55f;
    private const float MinimumMotionSeconds = 0.16f;
    private const float WalkReferenceSpeed = 250f;
    private const float SlowestWalkPace = 0.7f;
    private const float FastestWalkPace = 1.4f;
    private const float BackwardLimit = -0.2f;
    private const float CombatStanceSeconds = 0.35f;
    private const float EngageSpeed = 18f;
    private const float RelaxSpeed = 5f;
    private const float StrideStretch = 0.012f;
    private const float BreathStretch = 0.008f;
    private const float MaximumBounce = 0.09f;
    private const float StartBounce = 0.9f;
    private const float StopBounce = -1.1f;
    private const float LandingBounce = -2.2f;

    private static readonly Color PaleSteel = new(0.86f, 0.89f, 0.94f);

    private static readonly CanvasItemMaterial UnshadedMaterial = new()
    {
        LightMode = CanvasItemMaterial.LightModeEnum.Unshaded
    };

    private readonly Sprite2D _body;
    private readonly Sprite2D _weapon;
    private readonly WeaponTrail _trail = new() { Material = UnshadedMaterial };
    private readonly CastSigil _sigil = new() { ShowBehindParent = true, Material = UnshadedMaterial };
    private readonly GameCatalog _catalog;
    private readonly HeroMotionRules _motionRules;
    private readonly HeroMotionPlayback _playback = new();
    private readonly HeroFacing _facing = new();
    private readonly HeroArms _arms;

    private SkinDefinition _skin = null!;
    private CharacterClass _class = null!;
    private Texture2D _bodyTexture = null!;
    private Texture2D? _spinTexture;
    private float _animationSeconds;
    private float _aimAngle;
    private float _runLean;
    private float _combatSeconds;
    private float _engagement;
    private float _shieldPush;
    private float _swing;
    private bool _isWalking;
    private bool _isShowingSpin;
    private int _frameIndex;
    private bool _isShieldSkill;
    private int _attackIndex;
    private bool _isAirborne;
    private float _bounceStretch = 1f;
    private Spring _leanSpring = new(150f, 15f);
    private Spring _bounceSpring = new(320f, 20f);

    public PlayerAppearance(Sprite2D body, Sprite2D weapon, PlayerLook look, GameCatalog catalog)
    {
        _body = body;
        _weapon = weapon;
        _catalog = catalog;
        _motionRules = catalog.HeroMotions;
        AddEffect(_sigil);
        _arms = new HeroArms(body.GetParent(), catalog.HeroGrips);
        AddEffect(_trail);
        Wear(look);
    }

    public float? WhirlAngle => _playback.WhirlAngle;

    public float SkillSeconds => _playback.SkillSeconds;

    public void Wear(PlayerLook look)
    {
        _class = look.Class;
        if (look.Skin != _skin)
        {
            WearSkin(look.Skin);
        }

        ShowWeapon(look.Weapon);
        _arms.Equip(look.Weapon, look.Shield);
    }

    public void Lift(float heightRatio)
    {
        if (_isAirborne && heightRatio <= 0f)
        {
            _bounceSpring.Push(LandingBounce);
        }

        _isAirborne = heightRatio > 0f;
        var lift = Vector2.Up * LeapHeight * heightRatio * _playback.LeapHeight;
        _body.Position += lift;
        _weapon.Position += lift;
        _arms.Lift(lift);
        _trail.Position = lift;
    }

    public void PlayAttack(float maximumSeconds)
    {
        var motion = _motionRules.GetForAttack(_class, _attackIndex++);
        _playback.PlayAttack(motion, FitSeconds(motion, maximumSeconds));
        _isShieldSkill = false;
    }

    public void PlaySkill(SkillProfile profile, float aimAngle)
    {
        if (_motionRules.FindForSkill(profile.Skill) is not { } motion)
        {
            return;
        }

        ShowElement(profile.Skill.Element);
        _isShieldSkill = motion.UsesShield;
        if (motion.IsWhirl)
        {
            _playback.PlaySkill(motion, profile.Duration, aimAngle);
            return;
        }

        var maximumSeconds = profile.Skill.IsQuick ? profile.Cooldown : motion.Seconds;
        _playback.PlaySkill(motion, FitSeconds(motion, maximumSeconds), aimAngle);
    }

    public void PlaySkill(SkillDefinition skill, float seconds, float aimAngle)
    {
        if (_motionRules.FindForSkill(skill) is not { } motion || seconds <= 0f)
        {
            return;
        }

        ShowElement(skill.Element);
        _isShieldSkill = motion.UsesShield;
        _playback.PlaySkill(motion, seconds, aimAngle);
    }

    public void FitLeap(float leapSeconds)
    {
        _playback.FitLeap(leapSeconds);
    }

    public void StopMotion()
    {
        _playback.Stop();
    }

    public void Advance(Vector2 velocity, Vector2 aimDirection, Color tint, float elapsedSeconds)
    {
        _aimAngle = aimDirection.Angle();
        _playback.Advance(elapsedSeconds, _aimAngle);
        var pose = _playback.Pose;
        var side = aimDirection.X < 0f ? -1f : 1f;
        AdvanceStance(elapsedSeconds);
        TurnTowards(velocity, aimDirection, FindSpinAngle(pose, side));
        AdvanceWalk(velocity, elapsedSeconds);
        var stance = new Stance(
            aimDirection * pose.Forward + Vector2.Up * pose.Lift,
            Mathf.DegToRad(pose.Lean * side + _runLean),
            Mathf.DegToRad(pose.Roll * side),
            pose.Stretch * _bounceStretch);
        PlaceBody(stance);
        ShowBodyFrame(pose, side);
        _body.Modulate = new Color(tint * _skin.Brightness, tint.A);
        _sigil.Advance(_playback.SigilStrength, elapsedSeconds);
        var weaponAngle = FindWeaponAngle(pose, side) + stance.Roll;
        if (_arms.IsWorn)
        {
            PlaceArms(FindArmsAim(pose, side) + stance.Roll, weaponAngle, pose);
            return;
        }

        PlaceWeapon(stance, weaponAngle, pose);
    }

    private void AdvanceStance(float elapsedSeconds)
    {
        _combatSeconds = _playback.IsActing ? CombatStanceSeconds : Mathf.Max(0f, _combatSeconds - elapsedSeconds);
        var isEngaged = _combatSeconds > 0f;
        _engagement = Mathf.MoveToward(
            _engagement, isEngaged ? 1f : 0f, (isEngaged ? EngageSpeed : RelaxSpeed) * elapsedSeconds);
        var isPushing = _isShieldSkill && _playback.IsActing;
        _shieldPush = Mathf.MoveToward(
            _shieldPush, isPushing ? 1f : 0f, (isPushing ? EngageSpeed : RelaxSpeed) * elapsedSeconds);
    }

    private void TurnTowards(Vector2 velocity, Vector2 aimDirection, float? spinAngle)
    {
        if (spinAngle is { } angle)
        {
            _facing.Face(Vector2.FromAngle(angle));
            return;
        }

        var isTravelling = _combatSeconds <= 0f && velocity.LengthSquared() > WalkingSpeedSquared;
        _facing.Face(isTravelling ? velocity : aimDirection);
    }

    private void PlaceArms(float aimAngle, float weaponAngle, HeroPose pose)
    {
        var state = new HeroArmsState(
            _isWalking && !_isShowingSpin,
            _frameIndex,
            aimAngle,
            weaponAngle,
            pose.WeaponReach,
            pose.WeaponRaise,
            _swing,
            _engagement,
            _shieldPush,
            pose.Draw,
            pose.Hold);
        _arms.Advance(_body, _facing, state);
        var tip = _arms.WorldHand + Vector2.FromAngle(_arms.WorldAngle) * _arms.WeaponLength;
        _trail.Glow(tip, _playback.GlowStrength);
        _trail.Record(
            _arms.WorldHand,
            _arms.WorldAngle,
            _arms.WeaponLength,
            _class.IsMelee && _playback.HasTrail && _arms.WeaponLength > 0f);
    }

    private void AddEffect(CanvasItem effect)
    {
        new SpellVisuals(_catalog.SpellBrightness, _catalog.Visuals).Register(effect);
        _body.GetParent().AddChild(effect);
    }

    private void ShowElement(Element element)
    {
        var colors = _skin.ElementColors.GetValueOrDefault(element) ?? _catalog.GetElement(element).Colors;
        var palette = ElementPalette.Create(colors);
        _sigil.Show(palette);
        _trail.TintGlow(palette.Main);
    }

    private static float FitSeconds(HeroMotion motion, float maximumSeconds)
    {
        return Mathf.Min(motion.Seconds, Mathf.Max(MinimumMotionSeconds, maximumSeconds));
    }

    private void AdvanceWalk(Vector2 velocity, float elapsedSeconds)
    {
        var isWalking = velocity.LengthSquared() > WalkingSpeedSquared;
        var step = isWalking ? elapsedSeconds * FindWalkPace(velocity) : elapsedSeconds;
        if (isWalking != _isWalking)
        {
            _bounceSpring.Push(isWalking ? StartBounce : StopBounce);
        }

        _animationSeconds = isWalking == _isWalking ? _animationSeconds + step : 0f;
        _isWalking = isWalking;
        var targetLean = Mathf.Clamp(velocity.X * RunLeanPerSpeed, -MaximumRunLean, MaximumRunLean);
        if (!VisualQuality.IsEnhanced)
        {
            _runLean = Mathf.MoveToward(_runLean, targetLean, RunLeanSpeed * elapsedSeconds);
            _bounceStretch = 1f;
            return;
        }

        AdvanceSprings(targetLean, elapsedSeconds);
    }

    private void AdvanceSprings(float targetLean, float elapsedSeconds)
    {
        _leanSpring.Advance(targetLean, elapsedSeconds);
        _bounceSpring.Advance(0f, elapsedSeconds);
        _runLean = _leanSpring.Value;
        var stride = _isWalking ? Mathf.Cos(_animationSeconds * BobSpeed * 2f) * StrideStretch : 0f;
        var breath = _isWalking ? 0f : Mathf.Sin(_animationSeconds * IdleSwaySpeed) * BreathStretch;
        _bounceStretch = 1f + Mathf.Clamp(_bounceSpring.Value, -MaximumBounce, MaximumBounce) - stride + breath;
    }

    private float FindWalkPace(Vector2 velocity)
    {
        if (!_arms.IsWorn)
        {
            return 1f;
        }

        var pace = Mathf.Clamp(velocity.Length() / WalkReferenceSpeed, SlowestWalkPace, FastestWalkPace);
        return velocity.Normalized().Dot(_facing.Direction) < BackwardLimit ? -pace : pace;
    }

    private void PlaceBody(Stance stance)
    {
        var bob = _isWalking ? Mathf.Abs(Mathf.Sin(_animationSeconds * BobSpeed)) * _skin.BobHeight : 0f;
        _body.Position = stance.Place((_skin.BodyHeight + bob) * stance.Stretch);
        _body.Rotation = stance.Lean + stance.Roll;
        _body.Scale = new Vector2(2f - stance.Stretch, stance.Stretch) * _skin.BodyScale;
    }

    private void PlaceWeapon(Stance stance, float angle, HeroPose pose)
    {
        var direction = Vector2.FromAngle(angle);
        var hand = stance.Place(_skin.HandHeight * stance.Stretch + RaisedWeaponLift * pose.WeaponRaise);
        _weapon.Position = hand + direction * (WeaponDistance + pose.WeaponReach);
        _weapon.Rotation = angle + WeaponArtAngle;
        _weapon.ShowBehindParent = direction.Y < 0f;
        _trail.Glow(hand + direction * (WeaponDistance + pose.WeaponReach + WeaponTipDistance * 0.7f), _playback.GlowStrength);
        _trail.Record(
            hand,
            angle,
            WeaponDistance + pose.WeaponReach + WeaponTipDistance,
            _weapon.Visible && _class.IsMelee && _playback.HasTrail);
    }

    private float FindArmsAim(HeroPose pose, float side)
    {
        return _playback.WhirlAngle ?? _aimAngle + Mathf.DegToRad(pose.Turn * side);
    }

    private float FindWeaponAngle(HeroPose pose, float side)
    {
        if (_playback.WhirlAngle is { } whirlAngle)
        {
            return whirlAngle;
        }

        var restAngle = (_class.IsMelee ? MeleeRestAngle : 0f) + FindSway();
        var angle = _aimAngle + Mathf.DegToRad((restAngle + pose.WeaponAngle + pose.Turn) * side);
        return Mathf.LerpAngle(angle, Vector2.Up.Angle(), pose.WeaponRaise);
    }

    private float FindSway()
    {
        return _isWalking
            ? Mathf.Sin(_animationSeconds * BobSpeed) * WalkSway
            : Mathf.Sin(_animationSeconds * IdleSwaySpeed) * IdleSway;
    }

    private void ShowBodyFrame(HeroPose pose, float side)
    {
        if (FindSpinAngle(pose, side) is { } spinAngle)
        {
            ShowSpin(spinAngle);
            _frameIndex = 0;
            _swing = 0f;
            return;
        }

        ShowSheet(_bodyTexture, _skin.SheetColumnCount, _skin.SheetRowCount, false);
        _body.FlipH = _skin.IsAnimated ? _facing.IsFlipped : side < 0f;
        if (!_skin.IsAnimated)
        {
            return;
        }

        var frameCount = _isWalking ? _skin.WalkFrameCount : _skin.IdleFrameCount;
        var framesPerSecond = _isWalking ? _skin.WalkFramesPerSecond : _skin.IdleFramesPerSecond;
        var framePosition = Mathf.PosMod(_animationSeconds * framesPerSecond, frameCount);
        _frameIndex = (int)framePosition % frameCount;
        _swing = _isWalking ? Mathf.Cos(framePosition / frameCount * Mathf.Tau) : 0f;
        _body.FrameCoords = new Vector2I(_frameIndex, _facing.View.Index + (_isWalking ? HeroView.Count : 0));
    }

    private float? FindSpinAngle(HeroPose pose, float side)
    {
        if (_playback.WhirlAngle is { } whirlAngle)
        {
            return whirlAngle;
        }

        var turn = Mathf.Abs(pose.Turn);
        return turn is > TurnTolerance and < FullTurn - TurnTolerance
            ? _aimAngle + Mathf.DegToRad(pose.Turn * side)
            : null;
    }

    private void ShowSpin(float angle)
    {
        if (_spinTexture is null)
        {
            var facing = Mathf.Cos(angle);
            _body.FlipH = facing < 0f;
            _body.Scale *= new Vector2(Mathf.Lerp(NarrowestTurnScale, 1f, Mathf.Abs(facing)), 1f);
            return;
        }

        ShowSheet(_spinTexture, _skin.SpinFrameCount, 1, true);
        _body.FlipH = false;
        var turnRatio = Mathf.PosMod(angle - Mathf.Pi / 2f, Mathf.Tau) / Mathf.Tau;
        _body.Frame = Mathf.RoundToInt(turnRatio * _skin.SpinFrameCount) % _skin.SpinFrameCount;
    }

    private void ShowSheet(Texture2D texture, int columnCount, int rowCount, bool isSpin)
    {
        if (_isShowingSpin == isSpin && _body.Texture == texture)
        {
            return;
        }

        _isShowingSpin = isSpin;
        _body.Frame = 0;
        _body.Texture = texture;
        _body.Hframes = columnCount;
        _body.Vframes = rowCount;
    }

    private void WearSkin(SkinDefinition skin)
    {
        _skin = skin;
        _bodyTexture = GD.Load<Texture2D>(skin.BodyTexturePath);
        _spinTexture = skin.SpinTexturePath is { } spinPath ? GD.Load<Texture2D>(spinPath) : null;
        _arms.Wear(skin, _catalog.FindHeroRig(skin.Id));
        ShowSheet(_bodyTexture, skin.SheetColumnCount, skin.SheetRowCount, false);
        _body.Scale = Vector2.One * skin.BodyScale;
        _body.Position = Vector2.Up * skin.BodyHeight;
        _weapon.Modulate = new Color(Colors.White * skin.Brightness, 1f);
        _weapon.Scale = Vector2.One * skin.WeaponScale;
        _trail.Tint(skin.ElementColors.GetValueOrDefault(Element.Physical) is { } colors
            ? ElementPalette.Create(colors).Core
            : PaleSteel);
    }

    private void ShowWeapon(ItemDefinition? weapon)
    {
        _weapon.Visible = weapon is not null && !_arms.IsWorn;
        if (weapon is null || _arms.IsWorn)
        {
            return;
        }

        _weapon.Texture = GD.Load<Texture2D>($"{_skin.WeaponFolder}/{weapon.IconPath.GetFile()}");
    }

    private readonly record struct Stance(Vector2 Shift, float Lean, float Roll, float Stretch)
    {
        public Vector2 Place(float height) => Shift + (Vector2.Up * height).Rotated(Lean);
    }
}

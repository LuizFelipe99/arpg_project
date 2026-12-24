using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players.Motions;
using ArpgBase.Skills;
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
    private const float VerticalDominance = 1.15f;
    private const float RunLeanPerSpeed = 0.018f;
    private const float MaximumRunLean = 13f;
    private const float RunLeanSpeed = 90f;
    private const float FullTurn = 360f;
    private const float TurnTolerance = 1f;
    private const float NarrowestTurnScale = 0.55f;
    private const float MinimumMotionSeconds = 0.16f;
    private const int IdleRow = 0;
    private const int WalkRow = 1;
    private const int BackRowOffset = 2;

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

    private SkinDefinition _skin = null!;
    private CharacterClass _class = null!;
    private Texture2D _bodyTexture = null!;
    private Texture2D? _spinTexture;
    private float _animationSeconds;
    private float _aimAngle;
    private float _runLean;
    private bool _isWalking;
    private bool _isShowingSpin;
    private int _attackIndex;

    public PlayerAppearance(Sprite2D body, Sprite2D weapon, PlayerLook look, GameCatalog catalog)
    {
        _body = body;
        _weapon = weapon;
        _catalog = catalog;
        _motionRules = catalog.HeroMotions;
        AddEffect(_sigil);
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
    }

    public void Lift(float heightRatio)
    {
        var lift = Vector2.Up * LeapHeight * heightRatio * _playback.LeapHeight;
        _body.Position += lift;
        _weapon.Position += lift;
        _trail.Position = lift;
    }

    public void PlayAttack(float maximumSeconds)
    {
        var motion = _motionRules.GetForAttack(_class, _attackIndex++);
        _playback.PlayAttack(motion, FitSeconds(motion, maximumSeconds));
    }

    public void PlaySkill(SkillProfile profile, float aimAngle)
    {
        if (_motionRules.FindForSkill(profile.Skill) is not { } motion)
        {
            return;
        }

        ShowElement(profile.Skill.Element);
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
        AdvanceWalk(velocity, elapsedSeconds);
        var stance = new Stance(
            aimDirection * pose.Forward + Vector2.Up * pose.Lift,
            Mathf.DegToRad(pose.Lean * side + _runLean),
            Mathf.DegToRad(pose.Roll * side),
            pose.Stretch);
        PlaceBody(stance);
        ShowBodyFrame(velocity, aimDirection, pose, side);
        _body.Modulate = new Color(tint * _skin.Brightness, tint.A);
        _sigil.Advance(_playback.SigilStrength, elapsedSeconds);
        PlaceWeapon(stance, FindWeaponAngle(pose, side) + stance.Roll, pose);
    }

    private void AddEffect(CanvasItem effect)
    {
        new SpellVisuals(_catalog.SpellBrightness).Register(effect);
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
        _animationSeconds = isWalking == _isWalking ? _animationSeconds + elapsedSeconds : 0f;
        _isWalking = isWalking;
        var targetLean = Mathf.Clamp(velocity.X * RunLeanPerSpeed, -MaximumRunLean, MaximumRunLean);
        _runLean = Mathf.MoveToward(_runLean, targetLean, RunLeanSpeed * elapsedSeconds);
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

    private void ShowBodyFrame(Vector2 velocity, Vector2 aimDirection, HeroPose pose, float side)
    {
        if (FindSpinAngle(pose, side) is { } spinAngle)
        {
            ShowSpin(spinAngle);
            return;
        }

        ShowSheet(_bodyTexture, Math.Max(_skin.IdleFrameCount, _skin.WalkFrameCount), _skin.SheetRowCount, false);
        _body.FlipH = side < 0f;
        if (!_skin.IsAnimated)
        {
            return;
        }

        var frameCount = _isWalking ? _skin.WalkFrameCount : _skin.IdleFrameCount;
        var framesPerSecond = _isWalking ? _skin.WalkFramesPerSecond : _skin.IdleFramesPerSecond;
        var frameIndex = (int)(_animationSeconds * framesPerSecond) % frameCount;
        var isFacingAway = IsFacingAway(_isWalking ? velocity : aimDirection);
        var row = (_isWalking ? WalkRow : IdleRow) + (isFacingAway ? BackRowOffset : 0);
        _body.FrameCoords = new Vector2I(frameIndex, row);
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

    private bool IsFacingAway(Vector2 direction)
    {
        if (!_skin.HasBackView || direction.Y >= 0f)
        {
            return false;
        }

        return Mathf.Abs(direction.Y) >= Mathf.Abs(direction.X) * VerticalDominance;
    }

    private void WearSkin(SkinDefinition skin)
    {
        _skin = skin;
        _bodyTexture = GD.Load<Texture2D>(skin.BodyTexturePath);
        _spinTexture = skin.SpinTexturePath is { } spinPath ? GD.Load<Texture2D>(spinPath) : null;
        ShowSheet(_bodyTexture, Math.Max(skin.IdleFrameCount, skin.WalkFrameCount), skin.SheetRowCount, false);
        _body.Scale = Vector2.One * skin.BodyScale;
        _body.Position = Vector2.Up * skin.BodyHeight;
        _weapon.Modulate = new Color(Colors.White * skin.Brightness, 1f);
        _weapon.Scale = Vector2.One * skin.WeaponScale;
        _body.TextureFilter = _weapon.TextureFilter = skin.IsSmooth
            ? CanvasItem.TextureFilterEnum.LinearWithMipmaps
            : CanvasItem.TextureFilterEnum.Nearest;
        _trail.Tint(skin.ElementColors.GetValueOrDefault(Element.Physical) is { } colors
            ? ElementPalette.Create(colors).Core
            : PaleSteel);
    }

    private void ShowWeapon(ItemDefinition? weapon)
    {
        _weapon.Visible = weapon is not null;
        if (weapon is null)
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

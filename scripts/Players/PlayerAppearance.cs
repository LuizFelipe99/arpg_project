using ArpgBase.Items;
using Godot;

namespace ArpgBase.Players;

public sealed class PlayerAppearance
{
    private const float WeaponDistance = 24f;
    private const float WeaponArtAngle = Mathf.Pi / 4f;
    private const float RecoilDistance = 8f;
    private const float RecoilRecovery = 8f;
    private const float SwingRecovery = 5f;
    private const float SwingRadians = 2.4f;
    private const float LeapHeight = 46f;
    private const float BobSpeed = 14f;
    private const float WalkingSpeedSquared = 400f;
    private const float VerticalDominance = 1.15f;
    private const int IdleRow = 0;
    private const int WalkRow = 1;
    private const int BackRowOffset = 2;

    private readonly Sprite2D _body;
    private readonly Sprite2D _weapon;

    private SkinDefinition _skin = null!;
    private bool _isSwinging;
    private float _animationSeconds;
    private float _recoil;
    private bool _isWalking;

    public PlayerAppearance(Sprite2D body, Sprite2D weapon, PlayerLook look)
    {
        _body = body;
        _weapon = weapon;
        Wear(look);
    }

    public void Wear(PlayerLook look)
    {
        _isSwinging = look.Class.IsMelee;
        if (look.Skin != _skin)
        {
            WearSkin(look.Skin);
        }

        ShowWeapon(look.Weapon);
    }

    public void Lift(float heightRatio)
    {
        _body.Position += Vector2.Up * LeapHeight * heightRatio;
        _weapon.Position += Vector2.Up * LeapHeight * heightRatio;
    }

    public void Recoil()
    {
        _recoil = 1f;
    }

    public void Advance(Vector2 velocity, Vector2 aimDirection, Color tint, float elapsedSeconds)
    {
        _recoil = Mathf.MoveToward(_recoil, 0f, elapsedSeconds * (_isSwinging ? SwingRecovery : RecoilRecovery));
        var isWalking = velocity.LengthSquared() > WalkingSpeedSquared;
        AdvanceBody(isWalking, IsFacingAway(isWalking ? velocity : aimDirection), elapsedSeconds);
        _body.FlipH = aimDirection.X < 0f;
        _body.Modulate = new Color(tint * _skin.Brightness, tint.A);
        if (_isSwinging)
        {
            aimDirection = aimDirection.Rotated(CalculateSwingAngle(aimDirection));
        }

        _weapon.Position = Vector2.Up * _skin.HandHeight
            + aimDirection * (WeaponDistance - (_isSwinging ? 0f : _recoil * RecoilDistance));
        _weapon.Rotation = aimDirection.Angle() + WeaponArtAngle;
        _weapon.ShowBehindParent = aimDirection.Y < 0f;
    }

    private float CalculateSwingAngle(Vector2 aimDirection)
    {
        var side = aimDirection.X < 0f ? -1f : 1f;
        return _recoil <= 0f ? -0.5f * side : (0.5f - _recoil) * SwingRadians * side;
    }

    private bool IsFacingAway(Vector2 direction)
    {
        if (!_skin.HasBackView || direction.Y >= 0f)
        {
            return false;
        }

        return Mathf.Abs(direction.Y) >= Mathf.Abs(direction.X) * VerticalDominance;
    }

    private void AdvanceBody(bool isWalking, bool isFacingAway, float elapsedSeconds)
    {
        _animationSeconds = isWalking == _isWalking ? _animationSeconds + elapsedSeconds : 0f;
        _isWalking = isWalking;
        var bob = isWalking ? Mathf.Abs(Mathf.Sin(_animationSeconds * BobSpeed)) * _skin.BobHeight : 0f;
        _body.Position = Vector2.Up * (_skin.BodyHeight + bob);
        if (!_skin.IsAnimated)
        {
            return;
        }

        var frameCount = isWalking ? _skin.WalkFrameCount : _skin.IdleFrameCount;
        var framesPerSecond = isWalking ? _skin.WalkFramesPerSecond : _skin.IdleFramesPerSecond;
        var frameIndex = (int)(_animationSeconds * framesPerSecond) % frameCount;
        var row = (isWalking ? WalkRow : IdleRow) + (isFacingAway ? BackRowOffset : 0);
        _body.FrameCoords = new Vector2I(frameIndex, row);
    }

    private void WearSkin(SkinDefinition skin)
    {
        _skin = skin;
        _body.Frame = 0;
        _body.Texture = GD.Load<Texture2D>(skin.BodyTexturePath);
        _body.Hframes = Math.Max(skin.IdleFrameCount, skin.WalkFrameCount);
        _body.Vframes = skin.SheetRowCount;
        _body.Scale = Vector2.One * skin.BodyScale;
        _body.Position = Vector2.Up * skin.BodyHeight;
        _weapon.Modulate = new Color(Colors.White * skin.Brightness, 1f);
        _weapon.Scale = Vector2.One * skin.WeaponScale;
        _body.TextureFilter = _weapon.TextureFilter = skin.IsSmooth
            ? CanvasItem.TextureFilterEnum.LinearWithMipmaps
            : CanvasItem.TextureFilterEnum.Nearest;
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
}

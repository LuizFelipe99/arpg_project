using ArpgBase.Players;
using Godot;

namespace ArpgBase.Items;

public partial class Pickup : Area2D
{
    private const float BobAmplitude = 4f;
    private const float BobSpeed = 4f;

    private Sprite2D _icon = null!;
    private Vector2 _iconRestPosition;
    private float _elapsedSeconds;
    private Player? _touchingPlayer;

    public event Action<Player>? PlayerTouched;

    protected virtual bool IsCollectedOnTouch => true;

    public virtual bool IsFetchedByCompanion => false;

    public Texture2D? IconTexture => _icon?.Texture;

    public bool TryDeliverTo(Player player)
    {
        PlayerTouched?.Invoke(player);
        return IsQueuedForDeletion();
    }

    protected void ShowIcon(string iconPath)
    {
        _icon = GetNode<Sprite2D>("Icon");
        _icon.Texture = GD.Load<Texture2D>(iconPath);
        _iconRestPosition = _icon.Position;
    }

    protected void ShowDetailedIcon(string iconPath, float displaySize)
    {
        ShowIcon(iconPath);
        _icon.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        _icon.Scale = Vector2.One * displaySize / _icon.Texture.GetHeight();
    }

    public override void _EnterTree()
    {
        BodyEntered += Touch;
        BodyExited += Release;
    }

    public override void _ExitTree()
    {
        BodyEntered -= Touch;
        BodyExited -= Release;
        _touchingPlayer = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        _elapsedSeconds += (float)delta;
        _icon.Position = _iconRestPosition + Vector2.Up * Mathf.Sin(_elapsedSeconds * BobSpeed) * BobAmplitude;
        if (!IsCollectedOnTouch || _touchingPlayer is not { IsAlive: true } touchingPlayer || IsQueuedForDeletion())
        {
            return;
        }

        PlayerTouched?.Invoke(touchingPlayer);
    }

    private void Touch(Node2D body)
    {
        _touchingPlayer = body as Player ?? _touchingPlayer;
    }

    private void Release(Node2D body)
    {
        if (body == _touchingPlayer)
        {
            _touchingPlayer = null;
        }
    }
}

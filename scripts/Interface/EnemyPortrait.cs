using ArpgBase.Core;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Interface;

public partial class EnemyPortrait : Control
{
    private const float MaximumBodyHeight = 72f;
    private const float MaximumBodyWidth = 88f;
    private const float FloorMargin = 8f;

    private static readonly Vector2 StageSize = new(96f, 96f);
    private static readonly Color SilhouetteColor = new(0.02f, 0.02f, 0.04f);

    private EnemyDefinition _enemy = null!;
    private bool _isDiscovered;

    public EnemyPortrait()
    {
        CustomMinimumSize = StageSize;
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Display(EnemyDefinition enemy, bool isDiscovered)
    {
        _enemy = enemy;
        _isDiscovered = isDiscovered;
        ResourceLoader.LoadThreadedRequest(enemy.TexturePath);
    }

    public override void _Process(double delta)
    {
        if (ResourceLoader.LoadThreadedGetStatus(_enemy.TexturePath) == ResourceLoader.ThreadLoadStatus.InProgress)
        {
            return;
        }

        SetProcess(false);
        Paint(GD.Load<Texture2D>(_enemy.TexturePath), _enemy, _isDiscovered);
    }

    private void Paint(Texture2D texture, EnemyDefinition enemy, bool isDiscovered)
    {
        var animation = enemy.Animation is { SheetPath: null } sheet ? sheet : null;
        var frameHeight = texture.GetHeight() / (float)(animation?.RowCount ?? 1);
        var frameWidth = texture.GetWidth() / (float)(animation?.ColumnCount ?? 1);
        var bodyHeight = animation?.BodyHeight * ArtResolution.SpriteDensity ?? frameHeight;
        var bodyWidth = animation is null ? frameWidth : bodyHeight;
        var scale = Mathf.Min(MaximumBodyHeight / bodyHeight, MaximumBodyWidth / bodyWidth);
        AddChild(new Sprite2D
        {
            Texture = texture,
            Hframes = animation?.ColumnCount ?? 1,
            Vframes = animation?.RowCount ?? 1,
            FrameCoords = new Vector2I(0, animation?.Idle.Row ?? 0),
            Scale = Vector2.One * scale,
            Position = new Vector2(StageSize.X / 2f, StageSize.Y - FloorMargin - frameHeight * scale / 2f),
            Modulate = isDiscovered ? enemy.BodyTint : SilhouetteColor
        });
    }
}

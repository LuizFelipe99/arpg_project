using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class GemButton : Button
{
    private const float IconMargin = 5f;
    private const float CountMargin = 4f;
    private const int CountFontSize = 12;
    private const int CountOutlineSize = 4;

    private static readonly Color MissingTint = new(1f, 1f, 1f, 0.22f);

    private Texture2D _gemIcon = null!;
    private int _count;
    private bool _isChosen;

    public GemDefinition Gem { get; private set; } = null!;

    public void Initialize(GemDefinition gem, Vector2 size, Action<GemDefinition> choose)
    {
        Gem = gem;
        _gemIcon = GD.Load<Texture2D>(gem.IconPath);
        CustomMinimumSize = size;
        FocusMode = FocusModeEnum.None;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        TooltipText = $"{gem.Name}\n{StatFormatter.GetLabel(gem.Type.Stat)}";
        WorkbenchStyle.ApplyButtonStyle(this, false);
        Pressed += () => choose(gem);
    }

    public void Display(int count, bool isChosen)
    {
        if (isChosen != _isChosen)
        {
            _isChosen = isChosen;
            WorkbenchStyle.ApplyButtonStyle(this, isChosen);
        }

        if (count == _count)
        {
            return;
        }

        _count = count;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var iconSize = Vector2.One * (Mathf.Min(Size.X, Size.Y) - IconMargin * 2f);
        DrawTextureRect(_gemIcon, new Rect2((Size - iconSize) * 0.5f, iconSize), false, _count > 0 ? Colors.White : MissingTint);
        if (_count == 0)
        {
            return;
        }

        var font = GetThemeDefaultFont();
        var countText = $"{_count}";
        var countWidth = font.GetStringSize(countText, HorizontalAlignment.Left, -1f, CountFontSize).X;
        var baseline = new Vector2(Size.X - countWidth - CountMargin, Size.Y - CountMargin);
        DrawStringOutline(font, baseline, countText, HorizontalAlignment.Left, -1f, CountFontSize, CountOutlineSize, Colors.Black);
        DrawString(font, baseline, countText, HorizontalAlignment.Left, -1f, CountFontSize, Colors.White);
    }
}

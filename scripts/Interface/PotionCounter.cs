using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class PotionCounter : VBoxContainer
{
    private static readonly Vector2 IconSize = new(40f, 40f);
    private static readonly Color EmptyTint = new(1f, 1f, 1f, 0.35f);

    private readonly TextureRect _iconRect = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = IconSize,
        MouseFilter = MouseFilterEnum.Ignore,
        TextureFilter = TextureFilterEnum.Nearest
    };

    private readonly Label _countLabel = new() { HorizontalAlignment = HorizontalAlignment.Center };

    private PotionDefinition _potion = null!;

    public void Initialize(PotionDefinition potion)
    {
        _potion = potion;
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeConstantOverride("separation", 0);
        _iconRect.Texture = GD.Load<Texture2D>(potion.IconPath);
        _countLabel.AddThemeFontSizeOverride("font_size", 12);
        _countLabel.AddThemeColorOverride("font_color", Color.FromHtml(potion.ColorHex));
        _countLabel.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_iconRect);
        AddChild(_countLabel);
    }

    public void Display(Character character)
    {
        var count = character.CountPotions(_potion.Type);
        var capacity = character.GetPotionCapacity(_potion);
        _countLabel.Text = $"{count}/{capacity}";
        _iconRect.Modulate = count == 0 ? EmptyTint : Colors.White;
        TooltipText = $"{_potion.Name}: {count} de {capacity}";
    }
}

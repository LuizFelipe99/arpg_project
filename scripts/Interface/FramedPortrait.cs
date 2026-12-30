using ArpgBase.Interface.Theming;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class FramedPortrait : Control
{
    private const float FrameOverhangRatio = 8f / 96f;
    private const float FrameTopRatio = 10f / 96f;
    private const float FrameWidthRatio = 112f / 96f;
    private const float FrameHeightRatio = 116f / 96f;

    private static readonly Color HollowColor = InterfacePalette.Night;

    private readonly CharacterPortrait _portrait = new();
    private Rect2 _hollow;
    private SkinDefinition? _shownSkin;

    public void Initialize(PlayerFrameLayout layout)
    {
        var inset = layout.PortraitInset;
        var innerSize = layout.PortraitSize - inset * 2;
        _hollow = layout.ToScreen(inset, inset, innerSize, innerSize);
        Size = Vector2.One * layout.PortraitSize * layout.PixelScale;
        MouseFilter = MouseFilterEnum.Ignore;
        AddChild(_portrait);
        AddChild(CreateFrame());
    }

    public void Display(SkinDefinition skin)
    {
        if (skin == _shownSkin)
        {
            return;
        }

        _shownSkin = skin;
        _portrait.Display(skin, _hollow.Size.X);
        _portrait.Position = _hollow.Position;
        _portrait.Size = _hollow.Size;
    }

    public override void _Draw() => DrawRect(_hollow, HollowColor);

    private TextureRect CreateFrame()
    {
        return new TextureRect
        {
            Texture = CryptStyles.Load("portrait"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore,
            Position = -Size * new Vector2(FrameOverhangRatio, FrameTopRatio),
            Size = Size * new Vector2(FrameWidthRatio, FrameHeightRatio)
        };
    }
}

using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterPortrait : TextureRect
{
    public void Display(SkinDefinition skin, float size)
    {
        var sheet = GD.Load<Texture2D>(skin.BodyTexturePath);
        var frameSize = skin.IsAnimated
            ? new Vector2(sheet.GetWidth() / (float)skin.IdleFrameCount, sheet.GetHeight() / (float)skin.SheetRowCount)
            : sheet.GetSize();
        Texture = new AtlasTexture { Atlas = sheet, Region = new Rect2(Vector2.Zero, frameSize) };
        TextureFilter = skin.IsSmooth ? TextureFilterEnum.LinearWithMipmaps : TextureFilterEnum.Nearest;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCentered;
        CustomMinimumSize = Vector2.One * size;
        MouseFilter = MouseFilterEnum.Ignore;
    }
}

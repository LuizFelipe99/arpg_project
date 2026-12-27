using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterPortrait : TextureRect
{
    public void Display(SkinDefinition skin, float size)
    {
        Texture = GD.Load<Texture2D>(skin.PortraitPath);
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.KeepAspectCentered;
        CustomMinimumSize = Vector2.One * size;
        MouseFilter = MouseFilterEnum.Ignore;
    }
}

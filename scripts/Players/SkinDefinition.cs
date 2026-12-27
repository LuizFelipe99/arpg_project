using ArpgBase.Combat;
using Godot;

namespace ArpgBase.Players;

public sealed record SkinDefinition(
    string Id,
    string Name,
    string BodyTexturePath,
    float BodyScale,
    float BodyHeight,
    int IdleFrameCount,
    float IdleFramesPerSecond,
    int WalkFrameCount,
    float WalkFramesPerSecond,
    float BobHeight,
    float HandHeight,
    string WeaponFolder,
    float WeaponScale,
    float Brightness,
    string? SkillFolder,
    IReadOnlyDictionary<Element, ElementColors> ElementColors,
    string ClassId,
    bool HasBackView = false,
    string? SpinTexturePath = null,
    int SpinFrameCount = 0,
    CosmeticUnlock Unlock = CosmeticUnlock.Always,
    int Amount = 0,
    string? TargetId = null) : ICosmetic
{
    public bool IsAnimated => WalkFrameCount > 1;

    public int SheetRowCount => HasBackView ? 4 : IsAnimated ? 2 : 1;

    public string FindSkillIcon(string iconPath, Element element)
    {
        if (SkillFolder is null || !ElementColors.ContainsKey(element))
        {
            return iconPath;
        }

        var skinIconPath = $"{SkillFolder}/{Path.GetFileName(iconPath)}";
        return ResourceLoader.Exists(skinIconPath) ? skinIconPath : iconPath;
    }
}

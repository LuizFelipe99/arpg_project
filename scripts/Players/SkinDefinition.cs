using ArpgBase.Combat;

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
    bool IsSmooth,
    string? SkillFolder,
    IReadOnlyDictionary<Element, ElementColors> ElementColors,
    string ClassId)
{
    public bool IsAnimated => WalkFrameCount > 1;

    public string FindSkillIcon(string iconPath, Element element)
    {
        return SkillFolder is not null && ElementColors.ContainsKey(element)
            ? $"{SkillFolder}/{Path.GetFileName(iconPath)}"
            : iconPath;
    }
}

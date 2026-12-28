using ArpgBase.Mobile;

namespace ArpgBase.Players;

public static class SkillInput
{
    public static readonly IReadOnlyList<string> Actions =
        ["cast_skill", "use_skill_1", "use_skill_2", "use_skill_3", "use_skill_4"];

    public static IReadOnlyList<string> KeyNames =>
        MobilePlatform.IsActive ? ["1", "2", "3", "4", "5"] : [Localize("Dir."), "1", "2", "3", "4"];
}

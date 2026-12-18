using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class BlessingIconBar : HBoxContainer
{
    private const int IconSpacing = 6;
    private const string TitleColorHex = "f2e6c8";
    private const string MutedColorHex = "a8a3b8";
    private const string BoonTitle = "Bônus";
    private const string BaneTitle = "Risco";

    private readonly List<BlessingIcon> _icons = [];
    private PotionBelt _belt = null!;
    private SkillTooltip _tooltip = null!;

    public void Initialize(PotionBelt belt, SkillTooltip tooltip)
    {
        _belt = belt;
        _tooltip = tooltip;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", IconSpacing);
    }

    public override void _Process(double delta)
    {
        var blessings = _belt.ActiveBlessings.ToList();
        if (!_icons.Select(icon => icon.Effect).SequenceEqual(blessings))
        {
            Rebuild(blessings);
        }

        Visible = _icons.Count > 0;
        foreach (var icon in _icons)
        {
            icon.ShowRemainingTime(FormatTime(_belt.GetRemainingSeconds(icon.Effect)));
        }
    }

    private void Rebuild(IReadOnlyList<EffectPotionDefinition> blessings)
    {
        foreach (var icon in _icons)
        {
            _tooltip.Release(icon);
            icon.QueueFree();
        }

        _icons.Clear();
        foreach (var blessing in blessings)
        {
            _icons.Add(CreateIcon(blessing));
        }
    }

    private BlessingIcon CreateIcon(EffectPotionDefinition blessing)
    {
        var icon = new BlessingIcon();
        icon.Initialize(blessing);
        icon.MouseEntered += () => _tooltip.Track(icon, () => Describe(blessing));
        icon.MouseExited += () => _tooltip.Release(icon);
        AddChild(icon);
        return icon;
    }

    private string Describe(EffectPotionDefinition blessing)
    {
        var sourceEffects = _belt.ActiveBlessings.Where(effect => effect.Name == blessing.Name).ToList();
        var lines = new List<string> { $"[color=#{TitleColorHex}]{blessing.Name}[/color]" };
        lines.AddRange(DescribeGroup(BoonTitle, sourceEffects.Where(effect => effect.Bonus >= 0f)));
        lines.AddRange(DescribeGroup(BaneTitle, sourceEffects.Where(effect => effect.Bonus < 0f)));
        lines.Add($"[color=#{MutedColorHex}]Termina em {FormatTime(_belt.GetRemainingSeconds(blessing))}[/color]");
        return string.Join("\n", lines);
    }

    private static IEnumerable<string> DescribeGroup(string title, IEnumerable<EffectPotionDefinition> effects)
    {
        var descriptions = effects.Select(DescribeEffect).ToList();
        if (descriptions.Count == 0)
        {
            return [];
        }

        return [$"[color=#{MutedColorHex}]{title}[/color]", .. descriptions];
    }

    private static string DescribeEffect(EffectPotionDefinition effect)
    {
        var description = StatFormatter.Describe(new StatRoll(effect.Stat, effect.Bonus));
        return $"• [color=#{effect.ColorHex}]{description}[/color]";
    }

    private static string FormatTime(float remainingSeconds)
    {
        var wholeSeconds = (int)MathF.Ceiling(remainingSeconds);
        return $"{wholeSeconds / 60}:{wholeSeconds % 60:00}";
    }
}

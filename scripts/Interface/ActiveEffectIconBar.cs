using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class ActiveEffectIconBar : HBoxContainer
{
    private const int IconSpacing = 6;
    private const string TitleColorHex = InterfacePalette.TitleHex;
    private const string MutedColorHex = InterfacePalette.MutedHex;
    private static string BoonTitle => Localize("Bônus");
    private static string BaneTitle => Localize("Risco");

    private readonly List<ActiveEffectIcon> _icons = [];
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
        var effects = _belt.ActiveEffects.ToList();
        if (!_icons.Select(icon => icon.Effect).SequenceEqual(effects))
        {
            Rebuild(effects);
        }

        Visible = _icons.Count > 0;
        foreach (var icon in _icons)
        {
            icon.ShowRemainingTime(FormatTime(_belt.GetRemainingSeconds(icon.Effect)));
        }
    }

    private void Rebuild(IReadOnlyList<EffectPotionDefinition> effects)
    {
        foreach (var icon in _icons)
        {
            _tooltip.Release(icon);
            RemoveChild(icon);
            icon.QueueFree();
        }

        _icons.Clear();
        foreach (var effect in effects)
        {
            _icons.Add(CreateIcon(effect));
        }
    }

    private ActiveEffectIcon CreateIcon(EffectPotionDefinition effect)
    {
        var icon = new ActiveEffectIcon();
        icon.Initialize(effect);
        icon.MouseEntered += () => _tooltip.Track(icon, () => Describe(effect));
        icon.MouseExited += () => _tooltip.Release(icon);
        AddChild(icon);
        return icon;
    }

    private string Describe(EffectPotionDefinition effect)
    {
        var sourceEffects = _belt.ActiveEffects.Where(activeEffect => activeEffect.Name == effect.Name).ToList();
        var lines = new List<string> { $"[color=#{TitleColorHex}]{effect.Name}[/color]" };
        lines.AddRange(DescribeGroup(BoonTitle, sourceEffects.Where(sourceEffect => sourceEffect.Bonus >= 0f)));
        lines.AddRange(DescribeGroup(BaneTitle, sourceEffects.Where(sourceEffect => sourceEffect.Bonus < 0f)));
        lines.Add(Localize($"[color=#{MutedColorHex}]Termina em {FormatTime(_belt.GetRemainingSeconds(effect))}[/color]"));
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

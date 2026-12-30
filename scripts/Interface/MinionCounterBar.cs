using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class MinionCounterBar : HBoxContainer
{
    private const int CounterSpacing = 4;
    private const string TitleColorHex = InterfacePalette.TitleHex;
    private const string MutedColorHex = InterfacePalette.MutedHex;

    private readonly List<MinionCounter> _counters = [];
    private Player _player = null!;
    private SkillTooltip _tooltip = null!;

    public void Initialize(Player player, SkillTooltip tooltip)
    {
        _player = player;
        _tooltip = tooltip;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", CounterSpacing);
    }

    public override void _Process(double delta)
    {
        var squads = _player.Character.Skills.FindSquads().ToList();
        if (!_counters.Select(counter => counter.Definition).SequenceEqual(squads.Select(squad => squad.Definition)))
        {
            Rebuild(squads);
        }

        for (var index = 0; index < squads.Count; index++)
        {
            _counters[index].ShowCount(CountStanding(squads[index].Definition), squads[index].Count);
        }
    }

    private int CountStanding(MinionDefinition definition) => _player.Minions.CountStanding(definition.Id);

    private void Rebuild(IReadOnlyList<MinionSquad> squads)
    {
        foreach (var counter in _counters)
        {
            _tooltip.Release(counter);
            RemoveChild(counter);
            counter.QueueFree();
        }

        _counters.Clear();
        _counters.AddRange(squads.Select(squad => CreateCounter(squad.Definition)));
    }

    private MinionCounter CreateCounter(MinionDefinition definition)
    {
        var counter = new MinionCounter();
        counter.Initialize(definition);
        counter.MouseEntered += () => _tooltip.Track(counter, () => Describe(definition));
        counter.MouseExited += () => _tooltip.Release(counter);
        AddChild(counter);
        return counter;
    }

    private string Describe(MinionDefinition definition)
    {
        if (_player.Character.Skills.FindSquads().FirstOrDefault(squad => squad.Definition == definition) is not { } squad)
        {
            return definition.Name;
        }

        var stats = _player.Character.Stats;
        var lines = new List<string>
        {
            $"[color=#{TitleColorHex}]{definition.Name}[/color]",
            definition.Description,
            Localize($"De pé: {CountStanding(definition)} de {squad.Count}"),
            Localize($"Vida: {stats.MaximumHealth * squad.HealthRatio:0} (-{stats.DamageReduction:P0} de dano recebido)")
        };
        lines.AddRange(DescribeBonuses(definition));
        lines.Add($"[color=#{MutedColorHex}]{Localize("O dano cresce com: Dano, Veneno, Dano de habilidade, crítico e Dano das invocações.")}[/color]");
        return string.Join("\n", lines);
    }

    private IEnumerable<string> DescribeBonuses(MinionDefinition definition)
    {
        StatType[] stats = [definition.CountStat, StatType.MinionDamage, StatType.MinionAttackSpeed, StatType.MinionHealth];
        return stats
            .Select(stat => new StatRoll(stat, _player.Character.Stats.GetBonus(stat)))
            .Where(roll => roll.Value > 0f)
            .Select(roll => $"[color=#{MutedColorHex}]{StatFormatter.Describe(roll)}[/color]");
    }
}

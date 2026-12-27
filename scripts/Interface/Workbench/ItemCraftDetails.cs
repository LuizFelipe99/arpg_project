using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class ItemCraftDetails : PanelContainer
{
    private static string NoAffixText => Localize("Este item não tem bônus.");
    private static string NoSocketText => Localize("Este item não tem encaixes.");

    private readonly CraftRowList _affixList = new();
    private readonly CraftRowList _socketList = new();
    private readonly Label _affixTitle = WorkbenchStyle.CreateTitle(Localize("Bônus do item"));
    private readonly Label _socketTitle = WorkbenchStyle.CreateTitle(Localize("Encaixes"));
    private readonly Label _noAffixLabel = WorkbenchStyle.CreateLabel(12, WorkbenchStyle.MutedColor, NoAffixText);
    private readonly Label _noSocketLabel = WorkbenchStyle.CreateLabel(12, WorkbenchStyle.MutedColor, NoSocketText);
    private readonly Label _extraTitle = WorkbenchStyle.CreateTitle(string.Empty);
    private readonly Label _extraLabel = WorkbenchStyle.CreateWrappedLabel(12, WorkbenchStyle.MutedColor);

    private CraftForecast _forecast = null!;
    private string _introduction = string.Empty;
    private bool _showsSockets;
    private ItemInstance? _displayedItem;
    private ScrollContainer _scroll = null!;

    public event Action<StatType>? StatChosen;

    public void Initialize(CraftForecast forecast, string introduction, bool showsSockets)
    {
        _forecast = forecast;
        _introduction = introduction;
        _showsSockets = showsSockets;
        _affixList.StatChosen += stat => StatChosen?.Invoke(stat);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeStyleboxOverride("panel", WorkbenchStyle.CreateCardStyle());
        _scroll = WorkbenchStyle.CreateScroll(WorkbenchStyle.Arrange<VBoxContainer>(
            6, _socketTitle, _socketList, _noSocketLabel, _affixTitle, _affixList, _noAffixLabel, _extraTitle, _extraLabel));
        AddChild(_scroll);
    }

    public void Display(
        ItemInstance? item, ItemInstance? previousItem, EssenceDefinition? essence, GemDefinition? gem, StatType? chosenStat)
    {
        if (item != _displayedItem)
        {
            _displayedItem = item;
            _scroll.ScrollVertical = 0;
        }

        if (item is null)
        {
            DisplayRows(false, [], []);
            DisplayExtra(Localize("Como funciona"), _introduction);
            return;
        }

        var affixRows = previousItem is null
            ? _forecast.ListAffixes(item, essence, chosenStat)
            : _forecast.ListAffixResults(previousItem, item, essence, chosenStat);
        DisplayRows(true, _showsSockets ? _forecast.ListSockets(item, essence, gem) : [], affixRows);
        if (previousItem is not null)
        {
            DisplayExtra(Localize("Saíram"), string.Join("\n", _forecast.ListLostAffixes(previousItem, item)));
            return;
        }

        var outcomes = essence is null ? null : _forecast.FindOutcomes(item, essence);
        DisplayExtra(outcomes?.Title ?? string.Empty, outcomes is null ? string.Empty : string.Join("\n", outcomes.Lines));
    }

    private void DisplayRows(bool hasItem, IReadOnlyList<CraftRowContent> socketRows, IReadOnlyList<CraftRowContent> affixRows)
    {
        _socketList.Display(socketRows);
        _affixList.Display(affixRows);
        _socketTitle.Visible = hasItem && _showsSockets;
        _noSocketLabel.Visible = hasItem && _showsSockets && socketRows.Count == 0;
        _affixTitle.Visible = hasItem;
        _noAffixLabel.Visible = hasItem && affixRows.Count == 0;
    }

    private void DisplayExtra(string title, string text)
    {
        _extraTitle.Text = title;
        _extraLabel.Text = text;
        _extraTitle.Visible = text.Length > 0;
        _extraLabel.Visible = text.Length > 0;
    }
}

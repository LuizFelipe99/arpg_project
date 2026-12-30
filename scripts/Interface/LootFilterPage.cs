using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class LootFilterPage : VBoxContainer
{
    private const int QualityStepPercent = 5;

    private static readonly Vector2 ButtonSize = new(320f, 40f);
    private static readonly Vector2 StatListSize = new(320f, 170f);

    private readonly List<(string RarityId, CheckBox Toggle)> _rarityToggles = [];
    private readonly List<(StatType Stat, CheckBox Toggle)> _statToggles = [];
    private readonly Label _qualityLabel = new();
    private readonly HSlider _qualitySlider = new();
    private readonly LineEdit _statSearchField = new() { PlaceholderText = Localize("Buscar atributo (ex.: crítico, vida)") };

    public void Initialize(GameCatalog catalog, Action close)
    {
        var header = new PanelHeader();
        header.Initialize(Localize("Filtro de loot"), close);
        AddThemeConstantOverride("separation", 10);
        AddChild(header);
        AddChild(CreateHint(Localize("Raridades que aparecem no chão")));
        AddChild(CreateRarityGrid(catalog));
        AddChild(CreateHint(Localize("E que tenham um destes atributos (opcional)")));
        AddChild(_qualityLabel);
        AddChild(CreateQualitySlider());
        AddChild(CreateStatSearchField());
        AddChild(CreateStatList(catalog));
        AddChild(CreateHint(Localize("Segure Alt para ver os itens escondidos.\nProfanos sempre aparecem.")));
        AddChild(CreateButton(Localize("Voltar ao padrão"), ResetToDefault));
        AddChild(CreateButton(Localize("Voltar"), close));
        ShowRules(GameSettings.LootFilter);
    }

    private static Label CreateHint(string text)
    {
        var hint = new Label { Text = text };
        hint.AddThemeColorOverride("font_color", InterfacePalette.Muted);
        return hint;
    }

    private static Button CreateButton(string text, Action press)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
        button.Pressed += press;
        return button;
    }

    private static IEnumerable<StatType> FindFilterableStats(GameCatalog catalog)
    {
        return catalog.Affixes
            .Select(affix => affix.Range.Stat)
            .Concat(catalog.Items.SelectMany(item => item.ImplicitStats).Select(range => range.Stat))
            .Distinct()
            .OrderBy(StatFormatter.GetLabel);
    }

    private GridContainer CreateRarityGrid(GameCatalog catalog)
    {
        var grid = new GridContainer { Columns = 2 };
        foreach (var rarity in catalog.Rarities.Where(rarity => !rarity.IsAlwaysShownOnGround))
        {
            var toggle = new CheckBox { Text = rarity.Name, FocusMode = FocusModeEnum.None };
            toggle.AddThemeColorOverride("font_color", Color.FromHtml(rarity.ColorHex));
            toggle.Toggled += isShown => ChangeRules(GameSettings.LootFilter.WithRarity(rarity.Id, isShown));
            _rarityToggles.Add((rarity.Id, toggle));
            grid.AddChild(toggle);
        }

        return grid;
    }

    private HSlider CreateQualitySlider()
    {
        _qualitySlider.MaxValue = LootFilterRules.MaximumQualityPercent;
        _qualitySlider.Step = QualityStepPercent;
        _qualitySlider.Scrollable = false;
        _qualitySlider.FocusMode = FocusModeEnum.None;
        _qualitySlider.CustomMinimumSize = new Vector2(0f, 24f);
        _qualitySlider.ValueChanged += quality =>
        {
            GameSettings.ChangeLootFilter(GameSettings.LootFilter.WithMinimumStatQuality((int)quality));
            ShowQuality();
        };
        _qualitySlider.DragEnded += _ => GameSettings.Save();
        return _qualitySlider;
    }

    private LineEdit CreateStatSearchField()
    {
        _statSearchField.ClearButtonEnabled = true;
        _statSearchField.TextChanged += ShowMatchingStats;
        return _statSearchField;
    }

    private ScrollContainer CreateStatList(GameCatalog catalog)
    {
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        foreach (var stat in FindFilterableStats(catalog))
        {
            var toggle = new CheckBox { Text = StatFormatter.GetLabel(stat), FocusMode = FocusModeEnum.None };
            toggle.Toggled += isWanted => ChangeRules(GameSettings.LootFilter.WithStat(stat, isWanted));
            _statToggles.Add((stat, toggle));
            list.AddChild(toggle);
        }

        var scroll = new ScrollContainer
        {
            CustomMinimumSize = StatListSize,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        scroll.AddChild(list);
        return scroll;
    }

    private static void ChangeRules(LootFilterRules rules)
    {
        GameSettings.ChangeLootFilter(rules);
        GameSettings.Save();
    }

    private void ResetToDefault()
    {
        _statSearchField.Text = string.Empty;
        ShowMatchingStats(string.Empty);
        ChangeRules(LootFilterRules.ShowEverything);
        ShowRules(LootFilterRules.ShowEverything);
    }

    private void ShowRules(LootFilterRules rules)
    {
        foreach (var (rarityId, toggle) in _rarityToggles)
        {
            toggle.SetPressedNoSignal(rules.IsShowingRarity(rarityId));
        }

        foreach (var (stat, toggle) in _statToggles)
        {
            toggle.SetPressedNoSignal(rules.IsWanting(stat));
        }

        _qualitySlider.SetValueNoSignal(rules.MinimumStatQualityPercent);
        ShowQuality();
    }

    private void ShowMatchingStats(string query)
    {
        foreach (var (stat, toggle) in _statToggles)
        {
            toggle.Visible = SearchText.Matches(StatFormatter.GetLabel(stat), query);
        }
    }

    private void ShowQuality()
    {
        _qualityLabel.Text = Localize($"Qualidade mínima do atributo  {GameSettings.LootFilter.MinimumStatQualityPercent}%");
    }
}

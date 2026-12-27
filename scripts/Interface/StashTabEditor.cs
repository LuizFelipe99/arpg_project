using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Interface;

public partial class StashTabEditor : VBoxContainer
{
    private static string AnyOptionText => Localize("Qualquer");

    private static readonly Vector2 SwatchSize = new(22f, 22f);

    private readonly LineEdit _nameEdit = new()
    {
        CustomMinimumSize = new Vector2(150f, 0f),
        MaxLength = 24,
        PlaceholderText = Localize("Nome da aba")
    };

    private readonly OptionButton _slotOption = new() { FocusMode = FocusModeEnum.None };
    private readonly OptionButton _classOption = new() { FocusMode = FocusModeEnum.None };
    private readonly OptionButton _rarityOption = new() { FocusMode = FocusModeEnum.None };
    private readonly List<EquipmentSlot?> _slotChoices = [null];
    private readonly List<string?> _classChoices = [null];
    private readonly List<string?> _rarityChoices = [null];

    private AccountStash _stash = null!;
    private int _tabIndex = -1;

    public void Initialize(AccountStash stash, GameCatalog catalog)
    {
        _stash = stash;
        AddThemeConstantOverride("separation", 4);
        AddChild(CreateNameRow(stash));
        AddChild(CreateAffinityRow(catalog));
        Visible = false;
    }

    public void Open(int tabIndex)
    {
        _tabIndex = tabIndex;
        var tab = _stash.Tabs[tabIndex];
        _nameEdit.Text = tab.Name;
        _slotOption.Select(Math.Max(0, _slotChoices.IndexOf(tab.Affinity?.Slot)));
        _classOption.Select(Math.Max(0, _classChoices.IndexOf(tab.Affinity?.ClassId)));
        _rarityOption.Select(Math.Max(0, _rarityChoices.IndexOf(tab.Affinity?.MinimumRarityId)));
        Visible = true;
        _nameEdit.GrabFocus();
        _nameEdit.SelectAll();
    }

    public void Close()
    {
        _tabIndex = -1;
        _nameEdit.ReleaseFocus();
        Visible = false;
    }

    private HBoxContainer CreateNameRow(AccountStash stash)
    {
        var nameRow = new HBoxContainer();
        nameRow.AddThemeConstantOverride("separation", 4);
        _nameEdit.TextSubmitted += _ => Confirm();
        nameRow.AddChild(_nameEdit);
        foreach (var colorHex in stash.Rules.TabColors)
        {
            nameRow.AddChild(CreateSwatch(colorHex));
        }

        var confirmButton = new Button { Text = "OK", FocusMode = FocusModeEnum.None };
        confirmButton.Pressed += Confirm;
        nameRow.AddChild(confirmButton);
        return nameRow;
    }

    private HBoxContainer CreateAffinityRow(GameCatalog catalog)
    {
        var affinityRow = new HBoxContainer();
        affinityRow.AddThemeConstantOverride("separation", 4);
        var titleLabel = new Label { Text = Localize("Recebe:"), TooltipText = Localize("Ctrl + clique e Guardar tudo mandam para cá os itens que combinam") };
        titleLabel.MouseFilter = MouseFilterEnum.Pass;
        titleLabel.AddThemeFontSizeOverride("font_size", 13);
        affinityRow.AddChild(titleLabel);
        var slotsWithNames = catalog.Items
            .GroupBy(item => item.Slot)
            .Select(group => (Slot: group.Key, Name: DescribeSlot(group.Key, group)))
            .OrderBy(entry => entry.Slot);
        AddChoices(_slotOption, _slotChoices, slotsWithNames.Select(entry => ((EquipmentSlot?)entry.Slot, entry.Name)));
        AddChoices(_classOption, _classChoices, catalog.Classes.Select(characterClass => ((string?)characterClass.Id, characterClass.Name)));
        AddChoices(_rarityOption, _rarityChoices, catalog.Rarities.Select(rarity => ((string?)rarity.Id, $"{rarity.Name}+")));
        foreach (var option in new[] { _slotOption, _classOption, _rarityOption })
        {
            option.AddThemeFontSizeOverride("font_size", 13);
            option.ItemSelected += _ => ApplyAffinity();
            affinityRow.AddChild(option);
        }

        return affinityRow;
    }

    private static string DescribeSlot(EquipmentSlot slot, IEnumerable<ItemDefinition> definitions)
    {
        return slot == EquipmentSlot.Weapon ? Localize("Armas") : ItemTypeNames.Describe(definitions.First());
    }

    private static void AddChoices<TChoice>(
        OptionButton option,
        List<TChoice> choices,
        IEnumerable<(TChoice Value, string Name)> entries)
    {
        option.AddItem(AnyOptionText);
        foreach (var (value, name) in entries)
        {
            choices.Add(value);
            option.AddItem(name);
        }
    }

    private Button CreateSwatch(string colorHex)
    {
        var swatch = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = SwatchSize };
        var style = new StyleBoxFlat { BgColor = Color.FromHtml(colorHex) };
        style.SetCornerRadiusAll(3);
        foreach (var styleName in new[] { "normal", "hover", "pressed" })
        {
            swatch.AddThemeStyleboxOverride(styleName, style);
        }

        swatch.Pressed += () => Recolor(colorHex);
        return swatch;
    }

    private void Recolor(string colorHex)
    {
        if (_tabIndex < 0)
        {
            return;
        }

        _stash.Recolor(_tabIndex, colorHex);
    }

    private void ApplyAffinity()
    {
        if (_tabIndex < 0)
        {
            return;
        }

        _stash.ChangeAffinity(_tabIndex, new StashTabAffinity
        {
            Slot = _slotChoices[_slotOption.Selected],
            ClassId = _classChoices[_classOption.Selected],
            MinimumRarityId = _rarityChoices[_rarityOption.Selected]
        });
    }

    private void Confirm()
    {
        if (_tabIndex >= 0)
        {
            _stash.Rename(_tabIndex, _nameEdit.Text);
        }

        Close();
    }
}

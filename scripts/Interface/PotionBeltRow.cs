using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class PotionBeltRow : VBoxContainer
{
    private const string EmptyChoiceText = "Vazio";
    private const int PickerColumns = 4;
    private const float PickerWidth = 150f;

    private readonly List<OptionButton> _slotPickers = [];

    private PotionBelt _belt = null!;
    private GameCatalog _catalog = null!;
    private string _shownLayout = string.Empty;

    public void Initialize(PotionBelt belt, GameCatalog catalog)
    {
        _belt = belt;
        _catalog = catalog;
        AddThemeConstantOverride("separation", 4);
        AddChild(CreateLabel("Poções (cada uma em um só espaço)", 0.7f));
        var pickerGrid = new GridContainer { Columns = PickerColumns };
        pickerGrid.AddThemeConstantOverride("h_separation", 6);
        pickerGrid.AddThemeConstantOverride("v_separation", 4);
        AddChild(pickerGrid);
        for (var slotIndex = 0; slotIndex < PotionBelt.SlotCount; slotIndex++)
        {
            pickerGrid.AddChild(CreateLabel(PotionInput.KeyNames[slotIndex], 1f));
            pickerGrid.AddChild(CreatePicker(slotIndex));
        }
    }

    public void Display()
    {
        var layout = string.Join(",", _belt.SlotIds) + "|" + string.Join(",", _belt.Choices);
        if (layout == _shownLayout)
        {
            return;
        }

        _shownLayout = layout;
        for (var slotIndex = 0; slotIndex < _slotPickers.Count; slotIndex++)
        {
            FillPicker(_slotPickers[slotIndex], _belt.GetSlotId(slotIndex));
        }
    }

    private OptionButton CreatePicker(int slotIndex)
    {
        var picker = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(PickerWidth, 0f),
            ClipText = true,
            TooltipText = "Cada poção só pode ficar em um espaço. Escolher uma que já está em outro troca as duas de lugar."
        };
        picker.AddThemeFontSizeOverride("font_size", 12);
        picker.ItemSelected += choiceIndex => _belt.Assign(slotIndex, ReadChoiceId(picker, (int)choiceIndex));
        _slotPickers.Add(picker);
        return picker;
    }

    private void FillPicker(OptionButton picker, string? selectedId)
    {
        picker.Clear();
        picker.AddItem(EmptyChoiceText);
        picker.SetItemMetadata(0, string.Empty);
        foreach (var choiceId in _belt.Choices)
        {
            picker.AddIconItem(GD.Load<Texture2D>(FindIconPath(choiceId)), FindName(choiceId));
            picker.SetItemMetadata(picker.ItemCount - 1, choiceId);
        }

        var selectedIndex = Enumerable.Range(0, picker.ItemCount)
            .FirstOrDefault(choiceIndex => ReadChoiceId(picker, choiceIndex) == selectedId);
        picker.Select(selectedIndex);
    }

    private static string? ReadChoiceId(OptionButton picker, int choiceIndex)
    {
        var choiceId = picker.GetItemMetadata(choiceIndex).AsString();
        return choiceId.Length == 0 ? null : choiceId;
    }

    private string FindName(string choiceId) => FindBasicPotion(choiceId)?.Name ?? _belt.Rules.Find(choiceId)!.Name;

    private string FindIconPath(string choiceId) => FindBasicPotion(choiceId)?.IconPath ?? _belt.Rules.Find(choiceId)!.IconPath;

    private PotionDefinition? FindBasicPotion(string choiceId) => choiceId switch
    {
        PotionBelt.HealthId => _catalog.GetPotion(PotionType.Health),
        PotionBelt.ManaId => _catalog.GetPotion(PotionType.Mana),
        _ => null
    };

    private static Label CreateLabel(string text, float opacity)
    {
        var label = new Label { Text = text, Modulate = new Color(1f, 1f, 1f, opacity) };
        label.AddThemeFontSizeOverride("font_size", 13);
        return label;
    }
}

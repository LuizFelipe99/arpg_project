using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class WeaponSetTabs : HBoxContainer
{
    private static string EmptySetText => Localize("vazio");

    private static readonly Vector2 TabSize = new(44f, 22f);
    private static readonly Color ActiveColor = new(1.4f, 1.4f, 1.4f);
    private static readonly Color InactiveColor = new(1f, 1f, 1f, 0.55f);

    private readonly List<Button> _tabButtons = [];

    private Character _character = null!;
    private GameCatalog _catalog = null!;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
        AddThemeConstantOverride("separation", 4);
        MouseFilter = MouseFilterEnum.Pass;
        for (var setIndex = 0; setIndex < WeaponSet.Count; setIndex++)
        {
            AddChild(CreateTab(setIndex));
        }
    }

    public void Refresh()
    {
        for (var setIndex = 0; setIndex < _tabButtons.Count; setIndex++)
        {
            var tabButton = _tabButtons[setIndex];
            var isActive = setIndex == _character.ActiveWeaponSet;
            tabButton.Modulate = isActive ? ActiveColor : InactiveColor;
            tabButton.TooltipText = DescribeSet(setIndex, isActive);
        }
    }

    private Button CreateTab(int setIndex)
    {
        var tabButton = new Button
        {
            Text = $"{setIndex + 1}",
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = TabSize
        };
        tabButton.AddThemeFontSizeOverride("font_size", 12);
        tabButton.Pressed += () => SelectSet(setIndex);
        _tabButtons.Add(tabButton);
        return tabButton;
    }

    private void SelectSet(int setIndex)
    {
        if (setIndex == _character.ActiveWeaponSet)
        {
            return;
        }

        _character.SwapWeaponSets();
    }

    private string DescribeSet(int setIndex, bool isActive)
    {
        var items = isActive ? _character.Equipment : _character.ReserveWeapons;
        var itemNames = WeaponSet.Slots
            .Select(slot => items.GetValueOrDefault(slot))
            .OfType<ItemInstance>()
            .Select(item => _catalog.GetItem(item.DefinitionId).Name)
            .ToList();
        var contents = itemNames.Count == 0 ? EmptySetText : string.Join(" + ", itemNames);
        var state = isActive ? Localize("em uso") : Localize("clique ou X para trocar");
        return Localize($"Conjunto {setIndex + 1} ({state}): {contents}");
    }
}

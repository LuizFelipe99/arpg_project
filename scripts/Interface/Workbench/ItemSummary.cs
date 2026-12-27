using ArpgBase.Core;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class ItemSummary : PanelContainer
{
    private static string EmptyTitle => Localize("Escolha um item da mochila");
    private static string EmptyDetails => Localize("Clique nele para trazer para a bancada.\nItens equipados precisam ser tirados antes.");

    private static readonly Vector2 SlotSize = new(72f, 72f);

    private readonly ItemSlotButton _slotButton = new();
    private readonly Label _nameLabel = WorkbenchStyle.CreateTrimmedLabel(18, WorkbenchStyle.TextColor);
    private readonly Label _detailLabel = WorkbenchStyle.CreateLabel(13, WorkbenchStyle.MutedColor);
    private GameCatalog _catalog = null!;
    private ItemStatMeasurer _measurer = null!;

    public void Initialize(GameCatalog catalog, ItemTooltip tooltip, Action<ItemInstance> remove)
    {
        _catalog = catalog;
        _measurer = new ItemStatMeasurer(catalog);
        AddThemeStyleboxOverride("panel", WorkbenchStyle.CreateCardStyle());
        _slotButton.Initialize(SlotSize);
        _slotButton.PrimaryClicked += remove;
        _slotButton.Hovered += tooltip.Track;
        var texts = WorkbenchStyle.ArrangeTexts(2, _nameLabel, _detailLabel);
        AddChild(WorkbenchStyle.Arrange<HBoxContainer>(14, _slotButton, texts));
    }

    public void Display(ItemInstance? item)
    {
        _slotButton.Display(item, _catalog);
        if (item is null)
        {
            DisplayTexts(EmptyTitle, EmptyDetails, WorkbenchStyle.TextColor);
            return;
        }

        var definition = _catalog.GetItem(item.DefinitionId);
        var rarity = _catalog.GetRarity(item.RarityId);
        var measuredStats = _measurer.Measure(item);
        var quality = ItemStatMeasurer.CalculateItemQuality(measuredStats) is { } itemQuality
            ? Localize($"  •  qualidade {itemQuality * 100f:0}%")
            : string.Empty;
        DisplayTexts(
            definition.Name,
            Localize($"{ItemTypeNames.Describe(definition)}  •  {rarity.Name}  •  nível {item.ItemLevel}{quality}\n"
                + $"Base: {StatFormatter.Describe(measuredStats[0].Roll)}"),
            Color.FromHtml(rarity.ColorHex));
    }

    private void DisplayTexts(string title, string details, Color titleColor)
    {
        _nameLabel.Text = title;
        _nameLabel.AddThemeColorOverride("font_color", titleColor);
        _detailLabel.Text = details;
    }
}

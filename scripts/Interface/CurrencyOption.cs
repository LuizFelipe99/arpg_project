using ArpgBase.Core;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class CurrencyOption : OptionButton
{
    private const int FontSize = 13;
    private const int IconSize = 20;

    private readonly List<string?> _currencyIds = [];

    public event Action? CurrencyChosen;

    public string? CurrencyId => _currencyIds[Math.Max(0, Selected)];

    public void Initialize(GameCatalog catalog, bool offersAny)
    {
        FocusMode = FocusModeEnum.None;
        ClipText = true;
        FitToLongestItem = false;
        ExpandIcon = true;
        AddThemeFontSizeOverride("font_size", FontSize);
        if (offersAny)
        {
            Offer(null, Localize("Qualquer moeda"));
        }

        Offer(MarketRules.GoldId, Localize("Ouro"));
        foreach (var currency in CurrencyDisplay.List(catalog))
        {
            Offer(currency.Id, currency.Name, GD.Load<Texture2D>(currency.IconPath));
        }

        ItemSelected += _ => CurrencyChosen?.Invoke();
    }

    private void Offer(string? currencyId, string name, Texture2D? icon = null)
    {
        _currencyIds.Add(currencyId);
        if (icon is null)
        {
            AddItem(name);
            return;
        }

        AddIconItem(icon, name);
        GetPopup().SetItemIconMaxWidth(_currencyIds.Count - 1, IconSize);
    }
}

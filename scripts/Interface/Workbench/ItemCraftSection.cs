using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public sealed record ItemCraftOptions(
    string InventoryHint, string ToolHint, string Introduction, IReadOnlyList<EssenceEffect> Effects, bool AcceptsGems);

public partial class ItemCraftSection : WorkbenchSection
{
    private const float ToolColumnWidth = 262f;
    private const float EssenceCardHeight = 54f;
    private const float EssenceIconSize = 34f;
    private static string IrreversibleText => Localize("Não dá para desfazer.");
    private static string ChooseItemText => Localize("Clique em um item da mochila para começar.");
    private static string ChooseAffixText => Localize("Clique no bônus do item em que quer usar.");
    private static string SocketGemText => Localize("Coloca a gema no encaixe vazio. A mercadora tira depois, por ouro.");

    private readonly Dictionary<EssenceDefinition, WorkbenchCard> _essenceCards = [];
    private readonly ItemSummary _itemSummary = new();
    private readonly GemPicker _gemPicker = new();
    private readonly ItemCraftDetails _details = new();
    private readonly CraftActionBar _actionBar = new();

    private ItemCraftOptions _options = null!;
    private WorkbenchSelection _selection = null!;
    private CraftForecast _forecast = null!;
    private EssenceDefinition? _essence;
    private GemDefinition? _gem;
    private StatType? _chosenStat;
    private CraftMessage? _resultMessage;

    public override string InventoryHint => _options.InventoryHint;

    private string? CurrencyId => _essence?.Id ?? _gem?.Id;

    public void Initialize(WorkbenchServices services, WorkbenchSelection selection, ItemCraftOptions options)
    {
        Prepare(services);
        _options = options;
        _selection = selection;
        _forecast = new CraftForecast(services.Catalog, services.EssenceCrafter, new GemSocketer(services.Catalog));
        _itemSummary.Initialize(services.Catalog, services.Tooltip, Receive);
        _details.Initialize(_forecast, options.Introduction, options.AcceptsGems);
        _details.StatChosen += ChooseStat;
        _actionBar.Initialize(Apply);
        AddChild(_itemSummary);
        AddChild(CreateBody());
        AddChild(_actionBar);
    }

    public override bool Reserves(ItemInstance item) => item == _selection.Item;

    public override void Receive(ItemInstance item)
    {
        _resultMessage = null;
        _selection.Toggle(item);
    }

    public override bool TryReceiveCurrency(string currencyId)
    {
        if (_essenceCards.Keys.FirstOrDefault(essence => essence.Id == currencyId) is { } essence)
        {
            ChooseTool(essence, null);
            return true;
        }

        if (!_options.AcceptsGems || Services.Catalog.FindGem(currencyId) is not { } gem)
        {
            return false;
        }

        ChooseTool(null, gem);
        return true;
    }

    public override void Reset()
    {
        _essence = null;
        _gem = null;
        _chosenStat = null;
        _resultMessage = null;
    }

    public override void Refresh()
    {
        if (_gem is not null && Services.Character.Gems.Count(_gem.Id) == 0)
        {
            _gem = null;
        }

        ForgetUnavailableStat();
        _itemSummary.Display(_selection.Item);
        RefreshTools();
        _details.Display(_selection.Item, _selection.PreviousItem, _essence, _gem, _chosenStat);
        RefreshAction();
    }

    private HBoxContainer CreateBody()
    {
        var toolColumn = WorkbenchStyle.Arrange<VBoxContainer>(6);
        toolColumn.CustomMinimumSize = new Vector2(ToolColumnWidth, 0f);
        foreach (var essence in Services.Catalog.Essences.Where(essence => _options.Effects.Contains(essence.Effect)))
        {
            toolColumn.AddChild(CreateEssenceCard(essence));
        }

        if (_options.AcceptsGems)
        {
            _gemPicker.Initialize(Services.Catalog.Gems, gem => ChooseTool(null, gem));
            toolColumn.AddChild(_gemPicker);
        }

        var body = WorkbenchStyle.Arrange<HBoxContainer>(10, toolColumn, _details);
        body.SizeFlagsVertical = SizeFlags.ExpandFill;
        return body;
    }

    private WorkbenchCard CreateEssenceCard(EssenceDefinition essence)
    {
        var essenceCard = new WorkbenchCard { TooltipText = $"{essence.Name}\n{essence.Description}" };
        essenceCard.Initialize(EssenceCardHeight, EssenceIconSize);
        essenceCard.DisplayIcons(GD.Load<Texture2D>(essence.IconPath));
        essenceCard.Pressed += () => ChooseTool(essence, null);
        _essenceCards[essence] = essenceCard;
        return essenceCard;
    }

    private void ChooseTool(EssenceDefinition? essence, GemDefinition? gem)
    {
        _essence = essence;
        _gem = gem;
        ForgetResult();
    }

    private void ChooseStat(StatType stat)
    {
        _chosenStat = stat;
        ForgetResult();
    }

    private void ForgetResult()
    {
        _resultMessage = null;
        _selection.ForgetResult();
        RequestRefresh();
    }

    private void ForgetUnavailableStat()
    {
        if (_selection.Item is { } item
            && _essence is { RequiresAffixChoice: true } essence
            && Services.EssenceCrafter.ListChoosableAffixes(item, essence).Any(affix => affix.Stat == _chosenStat))
        {
            return;
        }

        _chosenStat = null;
    }

    private void RefreshTools()
    {
        foreach (var (essence, essenceCard) in _essenceCards)
        {
            var count = Services.Character.Essences.Count(essence.Id);
            essenceCard.Display(essence.ShortName, essence.Summary, Color.FromHtml(essence.ColorHex), $"×{count}");
            essenceCard.DisplayState(essence == _essence, IsUsable(essence, count));
        }

        if (_options.AcceptsGems)
        {
            _gemPicker.Display(Services.Character.Gems.Count, _gem);
        }
    }

    private bool IsUsable(EssenceDefinition essence, int count)
    {
        return count > 0
            && (_selection.Item is not { } item || Services.CurrencyApplier.FindRejection(item, essence.Id) is null);
    }

    private void RefreshAction()
    {
        var blocker = FindBlocker();
        var goldCost = _selection.Item is { } item && CurrencyId is { } currencyId
            ? Services.CurrencyApplier.CalculateCost(item, currencyId)
            : (long?)null;
        _actionBar.DisplayMessage(_resultMessage ?? blocker ?? DescribeUse());
        _actionBar.DisplayAction(DescribeAction(), blocker is null, IsWorking);
        _actionBar.DisplayCost(goldCost, Services.Wallet.Gold);
    }

    private CraftMessage? FindBlocker()
    {
        if (_selection.Item is not { } item)
        {
            return CraftMessage.Hint(ChooseItemText);
        }

        if (CurrencyId is not { } currencyId)
        {
            return CraftMessage.Hint(_options.ToolHint);
        }

        if (Services.CurrencyApplier.FindRejection(item, currencyId) is { } rejection)
        {
            return CraftMessage.Failure(rejection);
        }

        return _essence is { RequiresAffixChoice: true } && _chosenStat is null
            ? CraftMessage.Explain(ChooseAffixText)
            : null;
    }

    private CraftMessage DescribeUse()
    {
        return CraftMessage.Explain(_essence is { } essence
            ? $"{_forecast.Explain(_selection.Item!, essence)} {IrreversibleText}"
            : SocketGemText);
    }

    private string DescribeAction()
    {
        if (_gem is not null)
        {
            return Localize("Engastar");
        }

        return _essence is { } essence ? Localize($"Usar {essence.ShortName}") : Localize("Usar");
    }

    private async void Apply()
    {
        if (_selection.Item is not { } originalItem || CurrencyId is not { } currencyId)
        {
            return;
        }

        var successText = _essence is { } essence ? Localize($"{essence.Name} usada. Veja o resultado no quadro.") : Localize($"{_gem!.Name} no encaixe.");
        var outcome = await RunAsync(new UseCurrency(originalItem.Id, currencyId, _chosenStat));
        if (!IsInstanceValid(this))
        {
            return;
        }

        if (outcome.Item is not { } modifiedItem)
        {
            _resultMessage = CraftMessage.Failure(outcome.FailureReason);
            RequestRefresh();
            return;
        }

        AnnounceCraftedItem(modifiedItem);
        if (_selection.Item?.Id != originalItem.Id)
        {
            return;
        }

        _resultMessage = CraftMessage.Success(successText);
        _selection.ShowResult(originalItem, modifiedItem);
    }
}

using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class ForgeSection : WorkbenchSection
{
    private const float GroupCardHeight = 50f;
    private const float GroupIconSize = 32f;
    private const string ArrowTexturePath = "res://assets/ui/forge_arrow.png";
    private static string DifferentRarityText => Localize("Os 3 itens precisam ter a mesma raridade.");
    private static string DifferentTypeText => Localize("Os 3 itens precisam ser do mesmo tipo: anel com anel, varinha com varinha.");
    private static string FullText => Localize("A bancada já tem 3 itens. Clique em um para tirar.");
    private static string NoGroupsText => Localize("Nenhuma combinação pronta. Junte na mochila 3 itens do mesmo tipo e da mesma raridade."
        + " Itens com cadeado não entram.");

    private static readonly Vector2 IngredientSlotSize = new(62f, 62f);
    private static readonly Vector2 ResultSlotSize = new(80f, 80f);

    private readonly List<ItemInstance> _ingredients = [];
    private readonly List<ItemSlotButton> _ingredientButtons = [];
    private readonly List<WorkbenchCard> _groupCards = [];
    private readonly ItemSlotButton _resultButton = new();
    private readonly Label _resultTitle = WorkbenchStyle.CreateWrappedLabel(16, WorkbenchStyle.TextColor);
    private readonly Label _resultLabel = WorkbenchStyle.CreateWrappedLabel(12, WorkbenchStyle.MutedColor);
    private readonly Label _noGroupsLabel = WorkbenchStyle.CreateWrappedLabel(13, WorkbenchStyle.MutedColor, NoGroupsText);
    private readonly VBoxContainer _groupList = WorkbenchStyle.Arrange<VBoxContainer>(5);
    private readonly CraftActionBar _actionBar = new();

    private IReadOnlyList<IReadOnlyList<ItemInstance>> _groups = [];
    private ItemInstance? _result;
    private CraftMessage? _message;

    public override string InventoryHint => Localize("Clique: colocar ou tirar da bancada");
    public override bool RefusesLockedItems => true;

    public void Initialize(WorkbenchServices services)
    {
        Prepare(services);
        _actionBar.Initialize(Forge);
        var groupCard = WorkbenchStyle.CreateCard(WorkbenchStyle.Arrange<VBoxContainer>(
            8, WorkbenchStyle.CreateTitle(Localize("Prontas para forjar")), _noGroupsLabel, WorkbenchStyle.CreateScroll(_groupList)));
        groupCard.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(CreateRecipe());
        AddChild(groupCard);
        AddChild(_actionBar);
    }

    public override bool Reserves(ItemInstance item) => _ingredients.Contains(item);

    public override bool TryReceiveCurrency(string currencyId) => false;

    public override void Receive(ItemInstance item)
    {
        if (_ingredients.Remove(item))
        {
            AcceptIngredients();
            return;
        }

        if (FindRejection(item) is { } rejection)
        {
            _message = CraftMessage.Failure(rejection);
            RequestRefresh();
            return;
        }

        _ingredients.Add(item);
        AcceptIngredients();
    }

    public override void Reset()
    {
        _ingredients.Clear();
        _result = null;
        _message = null;
    }

    public override void Refresh()
    {
        if (_ingredients.RemoveAll(ingredient => !Services.Character.Inventory.Contains(ingredient)) > 0)
        {
            AnnounceReservations();
        }

        for (var slotIndex = 0; slotIndex < _ingredientButtons.Count; slotIndex++)
        {
            _ingredientButtons[slotIndex].Display(_ingredients.ElementAtOrDefault(slotIndex), Services.Catalog);
        }

        RefreshResult();
        RefreshGroups();
        var isReady = _ingredients.Count == ItemForge.IngredientCount;
        _actionBar.DisplayMessage(_message ?? DescribeProgress());
        _actionBar.DisplayAction(Localize("Forjar"), isReady, IsWorking);
        _actionBar.DisplayCost(isReady ? 0L : null, Services.Wallet.Gold);
    }

    private PanelContainer CreateRecipe()
    {
        var recipe = WorkbenchStyle.Arrange<HBoxContainer>(8);
        for (var slotIndex = 0; slotIndex < ItemForge.IngredientCount; slotIndex++)
        {
            var ingredientButton = new ItemSlotButton { SizeFlagsVertical = SizeFlags.ShrinkCenter };
            ingredientButton.Initialize(IngredientSlotSize);
            ingredientButton.PrimaryClicked += Receive;
            ingredientButton.Hovered += Services.Tooltip.Track;
            _ingredientButtons.Add(ingredientButton);
            recipe.AddChild(ingredientButton);
        }

        recipe.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>(ArrowTexturePath),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore
        });
        _resultButton.Initialize(ResultSlotSize);
        _resultButton.Hovered += Services.Tooltip.Track;
        recipe.AddChild(_resultButton);
        recipe.AddChild(WorkbenchStyle.ArrangeTexts(2, _resultTitle, _resultLabel));
        return WorkbenchStyle.CreateCard(recipe, 12);
    }

    private void AcceptIngredients()
    {
        _result = null;
        _message = null;
        AnnounceReservations();
        RequestRefresh();
    }

    private void ChooseGroup(int groupIndex)
    {
        if (_groups.ElementAtOrDefault(groupIndex) is not { } group)
        {
            return;
        }

        _ingredients.Clear();
        _ingredients.AddRange(group);
        AcceptIngredients();
    }

    private string? FindRejection(ItemInstance item)
    {
        if (Services.ItemForge.FindNextRarity(item.RarityId) is null)
        {
            return Localize($"Item {Services.Catalog.GetRarity(item.RarityId).Name} não pode ser forjado.");
        }

        if (_ingredients.Count == ItemForge.IngredientCount)
        {
            return FullText;
        }

        if (_ingredients.Count == 0)
        {
            return null;
        }

        if (!Services.ItemForge.HasSameType(_ingredients[0], item))
        {
            return DifferentTypeText;
        }

        return _ingredients[0].RarityId == item.RarityId ? null : DifferentRarityText;
    }

    private void RefreshResult()
    {
        _resultButton.Display(_result, Services.Catalog);
        if (_result is { } forgedItem)
        {
            var rarity = Services.Catalog.GetRarity(forgedItem.RarityId);
            DisplayResultTexts(
                Services.Catalog.GetItem(forgedItem.DefinitionId).Name,
                Localize($"{rarity.Name}, nível {forgedItem.ItemLevel}\nPasse o mouse para ver os bônus."),
                Color.FromHtml(rarity.ColorHex));
            return;
        }

        if (_ingredients.Count == 0)
        {
            _resultButton.DisplayExpectedRarity(null);
            DisplayResultTexts(Localize("3 viram 1 melhor"), Localize("Mesmo tipo e mesma raridade. O novo sai na raridade seguinte."), WorkbenchStyle.TextColor);
            return;
        }

        var nextRarity = Services.ItemForge.FindNextRarity(_ingredients[0].RarityId)!;
        var typeName = ItemTypeNames.Describe(Services.Catalog.GetItem(_ingredients[0].DefinitionId));
        _resultButton.DisplayExpectedRarity(nextRarity);
        DisplayResultTexts($"{typeName}  •  {nextRarity.Name}", DescribeExpectedItem(nextRarity), Color.FromHtml(nextRarity.ColorHex));
    }

    private string DescribeExpectedItem(RarityDefinition nextRarity)
    {
        var possibleNames = _ingredients
            .Select(ingredient => Services.Catalog.GetItem(ingredient.DefinitionId).Name)
            .Distinct();
        return Localize($"Nível {Services.ItemForge.CalculateItemLevel(_ingredients)}, com {nextRarity.AffixCount} bônus\n{string.Join(Localize(" ou "), possibleNames)}");
    }

    private void DisplayResultTexts(string title, string details, Color titleColor)
    {
        _resultTitle.Text = title;
        _resultTitle.AddThemeColorOverride("font_color", titleColor);
        _resultLabel.Text = details;
    }

    private void RefreshGroups()
    {
        _groups = FindReadyGroups();
        while (_groupCards.Count < _groups.Count)
        {
            AddGroupCard();
        }

        for (var groupIndex = 0; groupIndex < _groupCards.Count; groupIndex++)
        {
            var hasGroup = groupIndex < _groups.Count;
            _groupCards[groupIndex].Visible = hasGroup;
            if (hasGroup)
            {
                DisplayGroup(_groupCards[groupIndex], _groups[groupIndex]);
            }
        }

        _noGroupsLabel.Visible = _groups.Count == 0;
    }

    private List<IReadOnlyList<ItemInstance>> FindReadyGroups()
    {
        var availableItems = Services.Character.Inventory.Where(item => !Services.Character.IsLocked(item)).ToList();
        return Services.Catalog.Rarities
            .Where(rarity => Services.ItemForge.FindNextRarity(rarity.Id) is not null)
            .SelectMany(rarity => Services.ItemForge.FindForgeableGroups(availableItems, rarity.Id))
            .ToList();
    }

    private void AddGroupCard()
    {
        var groupIndex = _groupCards.Count;
        var groupCard = new WorkbenchCard();
        groupCard.Initialize(GroupCardHeight, GroupIconSize, ItemForge.IngredientCount);
        groupCard.Pressed += () => ChooseGroup(groupIndex);
        _groupCards.Add(groupCard);
        _groupList.AddChild(groupCard);
    }

    private void DisplayGroup(WorkbenchCard groupCard, IReadOnlyList<ItemInstance> group)
    {
        var definitions = group.Select(item => Services.Catalog.GetItem(item.DefinitionId)).ToList();
        var rarity = Services.Catalog.GetRarity(group[0].RarityId);
        var nextRarity = Services.ItemForge.FindNextRarity(rarity.Id)!;
        groupCard.DisplayIcons(definitions.Select(definition => GD.Load<Texture2D>(definition.IconPath)).ToArray());
        groupCard.Display(
            $"{ItemTypeNames.Describe(definitions[0])}  •  {rarity.Name}",
            Localize($"níveis {string.Join(", ", group.Select(item => item.ItemLevel))}"),
            Color.FromHtml(rarity.ColorHex),
            Localize($"vira {nextRarity.Name}"));
        groupCard.DisplayState(group.SequenceEqual(_ingredients), true);
    }

    private CraftMessage DescribeProgress()
    {
        return _ingredients.Count switch
        {
            0 => CraftMessage.Hint(Localize("Escolha uma combinação pronta ou clique em 3 itens da mochila.")),
            ItemForge.IngredientCount => CraftMessage.Explain(Localize("Os 3 itens somem e nasce 1 novo. As gemas deles voltam para você.")),
            _ => CraftMessage.Explain(Localize($"{_ingredients.Count} de {ItemForge.IngredientCount} itens na bancada."))
        };
    }

    private async void Forge()
    {
        var outcome = await RunAsync(new ForgeItems(_ingredients.Select(ingredient => ingredient.Id).ToList()));
        if (!IsInstanceValid(this))
        {
            return;
        }

        if (outcome.Item is not { } forgedItem)
        {
            _message = CraftMessage.Failure(outcome.FailureReason);
            RequestRefresh();
            return;
        }

        _ingredients.Clear();
        AcceptIngredients();
        _result = forgedItem;
        _message = CraftMessage.Success(DescribeForgedItem(forgedItem, outcome.ReturnedGemCount));
        AnnounceCraftedItem(forgedItem);
    }

    private string DescribeForgedItem(ItemInstance forgedItem, int returnedGemCount)
    {
        var returnedGems = returnedGemCount > 0 ? Localize($" {returnedGemCount} gema(s) voltaram para você.") : string.Empty;
        return Localize($"{Services.Catalog.GetItem(forgedItem.DefinitionId).Name} está na mochila.{returnedGems}");
    }
}

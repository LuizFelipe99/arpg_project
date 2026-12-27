using ArpgBase.Actions;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class GemFusionSection : WorkbenchSection
{
    private const int RequiredCount = ActionExecutor.GemUpgradeRequiredCount;
    private const float RecipeWidth = 168f;
    private const float RecipeIconSize = 64f;
    private static string ChooseGemText => Localize("Escolha uma gema na tabela.");
    private static string OnlyGemsText => Localize("Aqui entram só gemas. Para colocar uma no item, use Encaixes.");
    private static string IntroductionText => Localize("3 gemas iguais viram 1 da qualidade seguinte.\n\nA Perfeita não cai de monstros: só sai daqui.");

    private static readonly Vector2 GemSize = new(50f, 38f);

    private readonly List<GemButton> _gemButtons = [];
    private readonly CraftActionBar _actionBar = new();
    private readonly Label _introductionLabel = CreateCenteredLabel(13, WorkbenchStyle.MutedColor, IntroductionText);
    private readonly TextureRect _sourceIcon = WorkbenchStyle.CreateIcon(RecipeIconSize);
    private readonly Label _sourceLabel = CreateCenteredLabel(14, WorkbenchStyle.TextColor);
    private readonly Label _ownedLabel = CreateCenteredLabel(12, WorkbenchStyle.MutedColor);
    private readonly TextureRect _resultIcon = WorkbenchStyle.CreateIcon(RecipeIconSize);
    private readonly Label _resultLabel = CreateCenteredLabel(14, WorkbenchStyle.TextColor);
    private readonly Label _powerLabel = CreateCenteredLabel(12, WorkbenchStyle.MutedColor);
    private readonly VBoxContainer _sourceGroup;
    private readonly VBoxContainer _resultGroup;

    private GemSocketer _socketer = null!;
    private GemDefinition? _gem;
    private CraftMessage? _resultMessage;

    public GemFusionSection()
    {
        _sourceGroup = WorkbenchStyle.Arrange<VBoxContainer>(2, _sourceIcon, _sourceLabel, _ownedLabel);
        _resultGroup = WorkbenchStyle.Arrange<VBoxContainer>(
            2, CreateCenteredLabel(13, WorkbenchStyle.GoldColor, Localize("viram")), _resultIcon, _resultLabel, _powerLabel);
    }

    public override string InventoryHint => Localize("Clique em uma gema para melhorar");

    public void Initialize(WorkbenchServices services)
    {
        Prepare(services);
        _socketer = new GemSocketer(services.Catalog);
        _actionBar.Initialize(Fuse);
        var recipe = WorkbenchStyle.ArrangeTexts(16, _introductionLabel, _sourceGroup, _resultGroup);
        recipe.CustomMinimumSize = new Vector2(RecipeWidth, 0f);
        var tableCard = WorkbenchStyle.CreateCard(WorkbenchStyle.CreateScroll(CreateTable()));
        tableCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var body = WorkbenchStyle.Arrange<HBoxContainer>(10, tableCard, WorkbenchStyle.CreateCard(recipe));
        body.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(body);
        AddChild(_actionBar);
    }

    public override bool Reserves(ItemInstance item) => false;

    public override void Receive(ItemInstance item)
    {
        _resultMessage = CraftMessage.Failure(OnlyGemsText);
        RequestRefresh();
    }

    public override bool TryReceiveCurrency(string currencyId)
    {
        if (Services.Catalog.FindGem(currencyId) is not { } gem)
        {
            return false;
        }

        ChooseGem(gem);
        return true;
    }

    public override void Reset()
    {
        _gem = null;
        _resultMessage = null;
    }

    public override void Refresh()
    {
        foreach (var gemButton in _gemButtons)
        {
            gemButton.Display(Services.Character.Gems.Count(gemButton.Gem.Id), gemButton.Gem == _gem);
        }

        RefreshRecipe();
        var blocker = FindBlocker();
        _actionBar.DisplayMessage(_resultMessage ?? blocker ?? CraftMessage.Explain(Localize($"Gasta {RequiredCount} {_gem!.Name}.")));
        _actionBar.DisplayAction(Localize("Melhorar"), blocker is null, IsWorking);
        _actionBar.DisplayCost(_gem is null ? null : Services.Catalog.GemRules.UpgradeGoldCost, Services.Wallet.Gold);
    }

    private GridContainer CreateTable()
    {
        var qualities = Services.Catalog.GemRules.Qualities;
        var table = new GridContainer { Columns = qualities.Count + 1, MouseFilter = MouseFilterEnum.Ignore };
        table.AddThemeConstantOverride("h_separation", 6);
        table.AddThemeConstantOverride("v_separation", 5);
        table.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        foreach (var quality in qualities)
        {
            var qualityLabel = WorkbenchStyle.CreateLabel(12, WorkbenchStyle.GoldColor, quality.Name);
            qualityLabel.HorizontalAlignment = HorizontalAlignment.Center;
            table.AddChild(qualityLabel);
        }

        foreach (var gemsOfType in Services.Catalog.Gems.GroupBy(gem => gem.Type))
        {
            table.AddChild(CreateTypeName(gemsOfType.Key));
            foreach (var gem in gemsOfType.OrderBy(gem => gem.QualityIndex))
            {
                table.AddChild(CreateGemButton(gem));
            }
        }

        return table;
    }

    private static VBoxContainer CreateTypeName(GemType gemType)
    {
        var nameLabel = WorkbenchStyle.CreateTrimmedLabel(13, Color.FromHtml(gemType.ColorHex).Lightened(0.25f));
        var statLabel = WorkbenchStyle.CreateTrimmedLabel(11, WorkbenchStyle.MutedColor);
        nameLabel.Text = gemType.Name;
        statLabel.Text = StatFormatter.GetLabel(gemType.Stat);
        return WorkbenchStyle.ArrangeTexts(-4, nameLabel, statLabel);
    }

    private GemButton CreateGemButton(GemDefinition gem)
    {
        var gemButton = new GemButton();
        gemButton.Initialize(gem, GemSize, ChooseGem);
        _gemButtons.Add(gemButton);
        return gemButton;
    }

    private static Label CreateCenteredLabel(int fontSize, Color color, string text = "")
    {
        var label = WorkbenchStyle.CreateWrappedLabel(fontSize, color, text);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        return label;
    }

    private void ChooseGem(GemDefinition gem)
    {
        _gem = gem;
        _resultMessage = null;
        RequestRefresh();
    }

    private void RefreshRecipe()
    {
        var upgradedGem = _gem is null ? null : _socketer.FindUpgrade(_gem);
        _introductionLabel.Visible = _gem is null;
        _sourceGroup.Visible = _gem is not null;
        _resultGroup.Visible = upgradedGem is not null;
        if (_gem is not { } gem)
        {
            return;
        }

        _sourceIcon.Texture = GD.Load<Texture2D>(gem.IconPath);
        _sourceLabel.Text = upgradedGem is null ? gem.Name : $"{RequiredCount}× {gem.Name}";
        _ownedLabel.Text = Localize($"você tem {Services.Character.Gems.Count(gem.Id)}");
        if (upgradedGem is null)
        {
            return;
        }

        _resultIcon.Texture = GD.Load<Texture2D>(upgradedGem.IconPath);
        _resultLabel.Text = $"1× {upgradedGem.Name}";
        _powerLabel.Text = Localize($"força de {gem.Quality.Power * 100f:0}% para {upgradedGem.Quality.Power * 100f:0}%");
    }

    private CraftMessage? FindBlocker()
    {
        if (_gem is not { } gem)
        {
            return CraftMessage.Hint(ChooseGemText);
        }

        if (_socketer.FindUpgrade(gem) is null)
        {
            return CraftMessage.Hint(Localize("Esta já é a qualidade máxima."));
        }

        var ownedCount = Services.Character.Gems.Count(gem.Id);
        if (ownedCount < RequiredCount)
        {
            return CraftMessage.Failure(Localize($"Precisa de {RequiredCount} {gem.Name}. Você tem {ownedCount}."));
        }

        var goldCost = Services.Catalog.GemRules.UpgradeGoldCost;
        return Services.Wallet.Gold < goldCost ? CraftMessage.Failure(Localize($"Falta ouro: custa {goldCost:N0}.")) : null;
    }

    private async void Fuse()
    {
        if (_gem is not { } gem || _socketer.FindUpgrade(gem) is not { } upgradedGem)
        {
            return;
        }

        var outcome = await RunAsync(new UpgradeGem(gem.Id));
        if (!IsInstanceValid(this))
        {
            return;
        }

        _resultMessage = outcome.IsCompleted
            ? CraftMessage.Success(Localize($"Você ganhou 1 {upgradedGem.Name}."))
            : CraftMessage.Failure(outcome.FailureReason);
        RequestRefresh();
    }
}

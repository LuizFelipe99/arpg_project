using ArpgBase.Core;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CosmeticPanel : PanelContainer
{
    private const int ColumnCount = 6;
    private const int DetailFontSize = 12;
    private const int TitleFontSize = 11;
    private const float LockedOpacity = 0.35f;
    private const float CompanionScale = 1.7f;

    private static readonly Vector2 CardSize = new(152f, 220f);
    private static readonly Vector2 StageSize = new(136f, 118f);
    private static readonly Vector2 FeetPosition = new(68f, 100f);
    private static readonly Color WornColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color HintColor = new(0.75f, 0.73f, 0.8f);

    private readonly PanelTabs _tabs = new();
    private readonly List<GridContainer> _pages = [];
    private readonly List<Action> _cardRefreshes = [];
    private readonly List<CompanionSprite> _companions = [];

    private Character _character = null!;
    private GridContainer _companionPage = null!;
    private bool _isShrinking;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        var header = new PanelHeader();
        header.Initialize(Localize("Cosméticos"), Hide);
        content.AddChild(header);
        _tabs.Initialize([Localize("Aparências"), Localize("Auras"), catalog.Companion.Name, Localize("Títulos")], 0);
        _tabs.TabSelected += ShowPage;
        content.AddChild(_tabs);
        content.AddChild(CreateText(Localize("Só enfeite: nada aqui muda dano, defesa ou drop."), HintColor));
        content.AddChild(CreatePage(character.Skins, AddSkinModel));
        content.AddChild(CreatePage(character.Auras, AddHeroModel));
        _companionPage = CreatePage(character.CompanionOutfits, AddCompanionModel);
        content.AddChild(_companionPage);
        content.AddChild(CreatePage(character.Titles, AddTitledHero));
        AddChild(content);
        ShowPage(0);
        character.Changed += new FrameRefresh(this, RefreshWhenVisible).Request;
        VisibilityChanged += RefreshWhenVisible;
    }

    public override void _Process(double delta)
    {
        if (!_companionPage.IsVisibleInTree())
        {
            return;
        }

        foreach (var companion in _companions)
        {
            companion.Advance(Vector2.Zero, (float)delta);
        }
    }

    private GridContainer CreatePage<TCosmetic>(Wardrobe<TCosmetic> wardrobe, Action<Control, TCosmetic> addModel)
        where TCosmetic : class, ICosmetic
    {
        var page = new GridContainer { Columns = ColumnCount };
        page.AddThemeConstantOverride("h_separation", 8);
        page.AddThemeConstantOverride("v_separation", 8);
        foreach (var cosmetic in wardrobe.Options)
        {
            page.AddChild(CreateCard(wardrobe, cosmetic, addModel));
        }

        _pages.Add(page);
        return page;
    }

    private Button CreateCard<TCosmetic>(
        Wardrobe<TCosmetic> wardrobe, TCosmetic cosmetic, Action<Control, TCosmetic> addModel)
        where TCosmetic : class, ICosmetic
    {
        var button = new Button
        {
            CustomMinimumSize = CardSize,
            FocusMode = FocusModeEnum.None,
            ClipContents = true
        };
        button.Pressed += () => wardrobe.Wear(cosmetic);
        var body = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        body.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 8);
        var stage = new Control { CustomMinimumSize = StageSize, MouseFilter = MouseFilterEnum.Ignore };
        addModel(stage, cosmetic);
        body.AddChild(stage);
        var nameLabel = CreateText(cosmetic.Name, Colors.White);
        var stateLabel = CreateText(string.Empty, HintColor);
        stateLabel.AddThemeFontSizeOverride("font_size", DetailFontSize);
        body.AddChild(nameLabel);
        body.AddChild(stateLabel);
        button.AddChild(body);
        _cardRefreshes.Add(() =>
        {
            var isUnlocked = wardrobe.IsUnlocked(cosmetic);
            var isWorn = wardrobe.Worn == cosmetic;
            button.Disabled = !isUnlocked;
            stage.Modulate = new Color(Colors.White, isUnlocked ? 1f : LockedOpacity);
            nameLabel.Modulate = isWorn ? WornColor : Colors.White;
            stateLabel.Text = isWorn ? Localize("Em uso") : isUnlocked ? Localize("Clique para usar") : wardrobe.DescribeUnlock(cosmetic);
        });
        return button;
    }

    private static void AddSkinModel(Control stage, SkinDefinition skin)
    {
        var hero = new Sprite2D();
        var model = new Node2D { Position = FeetPosition };
        model.AddChild(hero);
        stage.AddChild(model);
        ShowHero(hero, skin);
    }

    private void AddHeroModel(Control stage, AuraDefinition aura)
    {
        AuraSprite.Attach(AddHero(stage), aura);
    }

    private void AddTitledHero(Control stage, TitleDefinition title)
    {
        AddHero(stage);
        if (title.IsEmpty)
        {
            return;
        }

        var label = CreateText(title.Name, Color.FromHtml(title.Color));
        label.AddThemeFontSizeOverride("font_size", TitleFontSize);
        label.AddThemeConstantOverride("outline_size", 4);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        stage.AddChild(label);
    }

    private Node2D AddHero(Control stage)
    {
        var model = new Node2D { Position = FeetPosition };
        var hero = new Sprite2D();
        stage.AddChild(model);
        model.AddChild(hero);
        _cardRefreshes.Add(() => ShowHero(hero, _character.Skin));
        return model;
    }

    private void AddCompanionModel(Control stage, CompanionOutfit outfit)
    {
        var companion = new CompanionSprite { Position = FeetPosition, Scale = Vector2.One * CompanionScale };
        companion.Wear(outfit);
        stage.AddChild(companion);
        _companions.Add(companion);
    }

    private void ShowPage(int pageIndex)
    {
        for (var index = 0; index < _pages.Count; index++)
        {
            _pages[index].Visible = index == pageIndex;
        }

        _tabs.Select(pageIndex);
        RefreshWhenVisible();
    }

    private void RefreshWhenVisible()
    {
        if (!IsInsideTree() || !IsVisibleInTree())
        {
            return;
        }

        foreach (var refreshCard in _cardRefreshes)
        {
            refreshCard();
        }

        ShrinkOnNextFrame();
    }

    private void ShrinkOnNextFrame()
    {
        if (_isShrinking)
        {
            return;
        }

        _isShrinking = true;
        GetTree().Connect(
            SceneTree.SignalName.ProcessFrame, Callable.From(ShrinkToContent), (uint)ConnectFlags.OneShot);
    }

    private void ShrinkToContent()
    {
        _isShrinking = false;
        ResetSize();
    }

    private static void ShowHero(Sprite2D hero, SkinDefinition skin)
    {
        hero.Texture = GD.Load<Texture2D>(skin.BodyTexturePath);
        hero.Hframes = Math.Max(skin.IdleFrameCount, skin.WalkFrameCount);
        hero.Vframes = skin.SheetRowCount;
        hero.Scale = Vector2.One * skin.BodyScale;
        hero.Position = Vector2.Up * skin.BodyHeight;
    }

    private static Label CreateText(string text, Color color)
    {
        return new Label
        {
            Text = text,
            Modulate = color,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        };
    }
}

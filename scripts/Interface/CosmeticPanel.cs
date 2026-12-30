using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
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
    private static readonly Color WornColor = InterfacePalette.Portal;
    private static readonly Color HintColor = InterfacePalette.Muted;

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
        _tabs.Initialize(ListTabs(catalog), 0);
        _tabs.TabSelected += ShowPage;
        content.AddChild(_tabs);
        content.AddChild(CreateText(Localize("Só enfeite: nada aqui muda dano, defesa ou drop."), HintColor));
        content.AddChild(CreatePage(character.Skins, AddSkinModel));
        content.AddChild(CreatePage(character.Auras, AddHeroModel));
        _companionPage = CreatePage(character.CompanionOutfits, AddCompanionModel);
        content.AddChild(_companionPage);
        content.AddChild(CreatePage(character.Titles, AddTitledHero));
        if (!MobilePlatform.IsActive)
        {
            content.AddChild(CreateCursorPage());
        }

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

    private static string[] ListTabs(GameCatalog catalog)
    {
        string[] tabs = [Localize("Aparências"), Localize("Auras"), catalog.Companion.Name, Localize("Títulos")];
        return MobilePlatform.IsActive ? tabs : [.. tabs, Localize("Mouse")];
    }

    private GridContainer CreatePage<TCosmetic>(Wardrobe<TCosmetic> wardrobe, Action<Control, TCosmetic> addModel)
        where TCosmetic : class, ICosmetic
    {
        return CreatePage(wardrobe.Options.Select(cosmetic => CreateCard(
            cosmetic.Name,
            () => wardrobe.Wear(cosmetic),
            stage => addModel(stage, cosmetic),
            () => new CosmeticCardState(
                wardrobe.IsUnlocked(cosmetic), wardrobe.Worn == cosmetic, wardrobe.DescribeUnlock(cosmetic)))));
    }

    private GridContainer CreateCursorPage()
    {
        return CreatePage(MouseCursor.Options.Select(cursor => CreateCard(
            cursor.Name,
            () => WearCursor(cursor),
            stage => AddCursorModel(stage, cursor),
            () => new CosmeticCardState(true, MouseCursor.Worn == cursor, string.Empty))));
    }

    private GridContainer CreatePage(IEnumerable<Button> cards)
    {
        var page = new GridContainer { Columns = ColumnCount };
        page.AddThemeConstantOverride("h_separation", 8);
        page.AddThemeConstantOverride("v_separation", 8);
        foreach (var card in cards)
        {
            page.AddChild(card);
        }

        _pages.Add(page);
        return page;
    }

    private Button CreateCard(
        string name, Action wear, Action<Control> addModel, Func<CosmeticCardState> readState)
    {
        var button = new Button
        {
            CustomMinimumSize = CardSize,
            FocusMode = FocusModeEnum.None,
            ClipContents = true
        };
        button.Pressed += wear;
        var body = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        body.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 8);
        var stage = new Control { CustomMinimumSize = StageSize, MouseFilter = MouseFilterEnum.Ignore };
        addModel(stage);
        body.AddChild(stage);
        var nameLabel = CreateText(name, Colors.White);
        var stateLabel = CreateText(string.Empty, HintColor);
        stateLabel.AddThemeFontSizeOverride("font_size", DetailFontSize);
        body.AddChild(nameLabel);
        body.AddChild(stateLabel);
        button.AddChild(body);
        _cardRefreshes.Add(() =>
        {
            var state = readState();
            button.Disabled = !state.IsUnlocked;
            stage.Modulate = new Color(Colors.White, state.IsUnlocked ? 1f : LockedOpacity);
            nameLabel.Modulate = state.IsWorn ? WornColor : Colors.White;
            stateLabel.Text = DescribeState(state);
        });
        return button;
    }

    private static string DescribeState(CosmeticCardState state)
    {
        if (state.IsWorn)
        {
            return Localize("Em uso");
        }

        return state.IsUnlocked ? Localize("Clique para usar") : state.UnlockText;
    }

    private void WearCursor(CursorDefinition cursor)
    {
        GameSettings.ChangeCursor(cursor.Id);
        RefreshWhenVisible();
    }

    private static void AddCursorModel(Control stage, CursorDefinition cursor)
    {
        if (cursor.TexturePath is null)
        {
            return;
        }

        var picture = new TextureRect
        {
            Texture = GD.Load<Texture2D>(cursor.TexturePath),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = TextureFilterEnum.LinearWithMipmaps,
            MouseFilter = MouseFilterEnum.Ignore
        };
        stage.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 6);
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
        hero.Texture = GD.Load<Texture2D>(skin.PortraitPath);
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

    private readonly record struct CosmeticCardState(bool IsUnlocked, bool IsWorn, string UnlockText);
}

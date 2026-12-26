using ArpgBase.Core;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class AuraPanel : PanelContainer
{
    private const int ColumnCount = 6;
    private const int DetailFontSize = 12;
    private const float LockedOpacity = 0.35f;

    private static readonly Vector2 CardSize = new(152f, 220f);
    private static readonly Vector2 StageSize = new(136f, 118f);
    private static readonly Vector2 FeetPosition = new(68f, 100f);
    private static readonly Color WornColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color HintColor = new(0.75f, 0.73f, 0.8f);

    private readonly List<AuraCard> _cards = [];

    private Character _character = null!;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 10);
        var header = new PanelHeader();
        header.Initialize("Auras", Hide);
        content.AddChild(header);
        content.AddChild(CreateText("Só enfeite: nenhuma aura muda dano, defesa ou drop.", HintColor));
        var grid = new GridContainer { Columns = ColumnCount };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (var aura in catalog.Auras)
        {
            grid.AddChild(CreateCard(aura));
        }

        content.AddChild(grid);
        AddChild(content);
        character.Changed += RefreshWhenVisible;
        VisibilityChanged += RefreshWhenVisible;
    }

    private Button CreateCard(AuraDefinition aura)
    {
        var button = new Button
        {
            CustomMinimumSize = CardSize,
            FocusMode = FocusModeEnum.None,
            ClipContents = true
        };
        button.Pressed += () => _character.Auras.Wear(aura);
        var body = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        body.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, 8);
        var stage = new Control { CustomMinimumSize = StageSize, MouseFilter = MouseFilterEnum.Ignore };
        var model = new Sprite2D { Position = FeetPosition };
        var hero = new Sprite2D();
        stage.AddChild(model);
        model.AddChild(hero);
        AuraSprite.Attach(model, aura);
        body.AddChild(stage);
        var nameLabel = CreateText(aura.Name, Colors.White);
        var stateLabel = CreateText(string.Empty, HintColor);
        stateLabel.AddThemeFontSizeOverride("font_size", DetailFontSize);
        body.AddChild(nameLabel);
        body.AddChild(stateLabel);
        button.AddChild(body);
        _cards.Add(new AuraCard(aura, button, stage, hero, nameLabel, stateLabel));
        return button;
    }

    private void RefreshWhenVisible()
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        foreach (var card in _cards)
        {
            Refresh(card);
        }

        GetTree().Connect(
            SceneTree.SignalName.ProcessFrame, Callable.From(ShrinkToContent), (uint)ConnectFlags.OneShot);
    }

    private void ShrinkToContent()
    {
        ResetSize();
    }

    private void Refresh(AuraCard card)
    {
        var auras = _character.Auras;
        var isUnlocked = auras.IsUnlocked(card.Aura);
        var isWorn = auras.Worn == card.Aura;
        card.Button.Disabled = !isUnlocked;
        card.Stage.Modulate = new Color(Colors.White, isUnlocked ? 1f : LockedOpacity);
        card.NameLabel.Modulate = isWorn ? WornColor : Colors.White;
        card.StateLabel.Text = isWorn ? "Em uso" : isUnlocked ? "Clique para usar" : auras.DescribeUnlock(card.Aura);
        ShowHero(card.Hero, _character.Skin);
    }

    private static void ShowHero(Sprite2D hero, SkinDefinition skin)
    {
        hero.Texture = GD.Load<Texture2D>(skin.BodyTexturePath);
        hero.Hframes = Math.Max(skin.IdleFrameCount, skin.WalkFrameCount);
        hero.Vframes = skin.SheetRowCount;
        hero.Scale = Vector2.One * skin.BodyScale;
        hero.Position = Vector2.Up * skin.BodyHeight;
        hero.TextureFilter = skin.IsSmooth ? TextureFilterEnum.LinearWithMipmaps : TextureFilterEnum.Nearest;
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

    private sealed record AuraCard(
        AuraDefinition Aura, Button Button, Control Stage, Sprite2D Hero, Label NameLabel, Label StateLabel);
}

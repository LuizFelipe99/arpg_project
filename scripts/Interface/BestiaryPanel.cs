using ArpgBase.Bestiary;
using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Interface.Theming;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class BestiaryPanel : PanelContainer
{
    private const float ContentWidth = 560f;
    private const float ListHeight = 480f;
    private const float ScrollBarGap = 16f;
    private const int NameFontSize = 16;
    private const int TextFontSize = 14;
    private const int DetailFontSize = 12;

    private static readonly Color MasteredColor = new(0.93f, 0.72f, 0.28f);
    private static readonly Color UnknownColor = InterfacePalette.Muted;
    private static readonly Color LoreColor = InterfacePalette.Frost;
    private static readonly Color DetailColor = InterfacePalette.Muted;
    private static readonly Color ResistedColor = new(0.62f, 0.7f, 0.85f);
    private static readonly Color AttackColor = new(0.95f, 0.66f, 0.5f);
    private static readonly Color WeakColor = new(0.55f, 0.85f, 0.5f);

    private readonly PanelTabs _tabs = new();
    private readonly Label _summaryLabel = CreateText(string.Empty, TextFontSize, DetailColor);
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    private BestiaryLog _log = null!;
    private GameCatalog _catalog = null!;
    private List<string> _pages = [];
    private int _pageIndex;
    private bool _isShrinking;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _log = character.Bestiary;
        _catalog = catalog;
        _pages = catalog.Bestiary.Entries.Select(entry => entry.Page).Distinct().ToList();
        BuildContent();
        _log.Changed += new FrameRefresh(this, RefreshWhenVisible).Request;
        VisibilityChanged += RefreshWhenVisible;
    }

    private void BuildContent()
    {
        var content = new VBoxContainer { CustomMinimumSize = new Vector2(ContentWidth, 0f) };
        content.AddThemeConstantOverride("separation", 8);
        var header = new PanelHeader();
        header.Initialize(Localize("Bestiário"), Hide);
        content.AddChild(header);
        _tabs.Initialize(_pages, 0);
        _tabs.TabSelected += ShowPage;
        content.AddChild(_tabs);
        content.AddChild(_summaryLabel);
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(ContentWidth, ListHeight),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_right", (int)ScrollBarGap);
        _list.AddThemeConstantOverride("separation", 10);
        margin.AddChild(_list);
        scroll.AddChild(margin);
        content.AddChild(scroll);
        AddChild(content);
    }

    private void ShowPage(int pageIndex)
    {
        _pageIndex = pageIndex;
        _tabs.Select(pageIndex);
        RefreshWhenVisible();
    }

    private void RefreshWhenVisible()
    {
        if (!IsInsideTree() || !IsVisibleInTree())
        {
            return;
        }

        var total = _catalog.Bestiary.Entries.Count;
        _summaryLabel.Text = Localize($"Descobertos {_log.DiscoveredCount}/{total}  •  Dominados {_log.MasteredCount}/{total}");
        foreach (var child in _list.GetChildren())
        {
            child.QueueFree();
        }

        foreach (var entry in _catalog.Bestiary.Entries.Where(entry => entry.Page == _pages[_pageIndex]))
        {
            _list.AddChild(CreateRow(entry));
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

    private HBoxContainer CreateRow(BestiaryEntry entry)
    {
        var enemy = _catalog.GetEnemy(entry.EnemyId);
        var isDiscovered = _log.IsDiscovered(entry);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        var portrait = new EnemyPortrait();
        portrait.Display(enemy, isDiscovered);
        row.AddChild(portrait);
        var texts = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        texts.AddThemeConstantOverride("separation", 2);
        texts.AddChild(CreateText(
            isDiscovered ? enemy.Name : "???", NameFontSize, ChooseNameColor(entry, isDiscovered)));
        if (isDiscovered)
        {
            AddKnowledge(texts, entry, enemy);
        }
        else
        {
            texts.AddChild(CreateText(Localize("Derrote um para abrir esta página."), TextFontSize, UnknownColor));
        }

        row.AddChild(texts);
        return row;
    }

    private Color ChooseNameColor(BestiaryEntry entry, bool isDiscovered)
    {
        if (_log.IsMastered(entry))
        {
            return MasteredColor;
        }

        return isDiscovered ? Colors.White : UnknownColor;
    }

    private void AddKnowledge(VBoxContainer texts, BestiaryEntry entry, EnemyDefinition enemy)
    {
        texts.AddChild(CreateText(entry.Lore, TextFontSize, LoreColor));
        texts.AddChild(CreateText(DescribeKills(entry), DetailFontSize, DetailColor));
        texts.AddChild(CreateText(
            Localize($"Ataca com: {ElementNames.Describe(enemy.AttackElement)}"), DetailFontSize, AttackColor));
        if (!_log.KnowsResistances(entry))
        {
            return;
        }

        AddResistances(texts, Localize("Resiste"), enemy, 1f, ResistedColor);
        AddResistances(texts, Localize("Fraco"), enemy, -1f, WeakColor);
    }

    private string DescribeKills(BestiaryEntry entry)
    {
        var goals = _catalog.Bestiary.GetGoals(entry);
        var kills = _log.CountKills(entry);
        if (_log.IsMastered(entry))
        {
            return Localize($"Derrotados: {kills:N0}  •  Dominado");
        }

        return _log.KnowsResistances(entry)
            ? Localize($"Derrotados: {kills:N0}/{goals.Mastery} para dominar")
            : Localize($"Derrotados: {kills:N0}/{goals.Resistances} para conhecer as fraquezas");
    }

    private static void AddResistances(
        VBoxContainer texts, string title, EnemyDefinition enemy, float sign, Color color)
    {
        var values = (enemy.Resistances ?? new Dictionary<Element, float>())
            .Where(entry => entry.Value * sign > 0f)
            .Select(entry => $"{ElementNames.Describe(entry.Key)} {MathF.Abs(entry.Value) * 100f:0}%")
            .ToList();
        if (values.Count > 0)
        {
            texts.AddChild(CreateText($"{title}: {string.Join(", ", values)}", DetailFontSize, color));
        }
    }

    private static Label CreateText(string text, int fontSize, Color color)
    {
        var label = new Label
        {
            Text = text,
            Modulate = color,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }
}

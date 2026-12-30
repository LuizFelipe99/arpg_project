using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Mobile;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class QuestTrackerView : PanelContainer
{
    private const int TitleFontSize = 15;
    private const int AdviceFontSize = 13;
    private const int DetailFontSize = 12;
    private const int MaximumOtherQuests = 3;
    private const float ProgressBarHeight = 4f;
    private const float TextWidth = 222f;

    private static readonly Color BackgroundColor = InterfacePalette.Night with { A = 0.62f };
    private static readonly Color AccentColor = InterfacePalette.Portal;
    private static readonly Color CaptionColor = InterfacePalette.Muted;
    private static readonly Color AdviceColor = InterfacePalette.Frost;
    private static readonly Color DoneColor = new(0.55f, 0.88f, 0.5f);
    private static readonly Color TrackColor = InterfacePalette.Groove with { A = 0.9f };

    private readonly HBoxContainer _titleRow = new() { MouseFilter = MouseFilterEnum.Ignore };
    private readonly Label _countLabel = CreateLabel(DetailFontSize, CaptionColor);
    private readonly Label _titleLabel = CreateLabel(TitleFontSize, AccentColor);
    private readonly Label _goalLabel = CreateLabel(DetailFontSize, CaptionColor);
    private readonly ProgressBar _progressBar = CreateProgressBar();
    private readonly Label _adviceLabel = CreateLabel(AdviceFontSize, AdviceColor);
    private readonly Label _summaryLabel = CreateLabel(DetailFontSize, CaptionColor);
    private readonly Label _othersLabel = CreateLabel(DetailFontSize, CaptionColor);
    private readonly Label _rewardLabel = CreateLabel(DetailFontSize, DoneColor);

    private QuestLog _quests = null!;
    private GameCatalog _catalog = null!;
    private ZoneDefinition? _zone;
    private bool _isDetailed;

    public QuestAdvice? Advice { get; private set; }
    public QuestDefinition? CurrentQuest => _quests.CurrentQuest;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _quests = character.Quests;
        _catalog = catalog;
        GameSettings.QuestDisplayChanged += Refresh;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", CreateBackground());
        var content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 3);
        _titleLabel.CustomMinimumSize = Vector2.Zero;
        _titleLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _countLabel.CustomMinimumSize = Vector2.Zero;
        _countLabel.AutowrapMode = TextServer.AutowrapMode.Off;
        _titleRow.AddChild(_titleLabel);
        _titleRow.AddChild(_countLabel);
        foreach (var child in new Control[]
            { _titleRow, _progressBar, _adviceLabel, _goalLabel, _othersLabel, _rewardLabel, _summaryLabel })
        {
            content.AddChild(child);
        }

        AddChild(content);
        MinimumSizeChanged += FitToContent;
        var frameRefresh = new FrameRefresh(this, Refresh);
        character.World.Changed += frameRefresh.Request;
        _quests.Changed += frameRefresh.Request;
        Refresh();
    }

    public override void _ExitTree() => GameSettings.QuestDisplayChanged -= Refresh;

    public void ShowZone(ZoneDefinition zone)
    {
        _zone = _catalog.FindZone(zone.Id);
        Refresh();
    }

    public void ShowDetails(bool isDetailed)
    {
        _isDetailed = isDetailed;
        Refresh();
    }

    private void FitToContent() => CallDeferred(Control.MethodName.ResetSize);

    private void Refresh()
    {
        var quest = GameSettings.ShowsQuests ? _quests.CurrentQuest : null;
        Advice = quest is null ? null : _quests.Guide.Advise(quest, _zone);
        SelfModulate = quest is null ? Colors.Transparent : Colors.White;
        _titleRow.Visible = quest is not null;
        _adviceLabel.Visible = quest is not null;
        _goalLabel.Visible = quest is not null && _isDetailed;
        _progressBar.Visible = quest is { Amount: > 1 };
        if (quest is not null)
        {
            DisplayQuest(quest);
        }

        DisplayOthers(quest);
        FitToContent();
    }

    private void DisplayQuest(QuestDefinition quest)
    {
        var isComplete = _quests.IsComplete(quest);
        _titleLabel.Text = quest.Title;
        _countLabel.Visible = quest.Amount > 1;
        _countLabel.Text = $"{_quests.GetProgress(quest):N0}/{quest.Amount:N0}";
        _goalLabel.Text = _quests.Guide.DescribeGoal(quest);
        _progressBar.MaxValue = quest.Amount;
        _progressBar.Value = _quests.GetProgress(quest);
        _adviceLabel.Text = MobilePlatform.HideKeys($"{(isComplete ? "✓" : "»")} {Advice!.Text}");
        _adviceLabel.Modulate = isComplete ? DoneColor : AdviceColor;
    }

    private void DisplayOthers(QuestDefinition? currentQuest)
    {
        var others = GameSettings.ShowsQuests
            ? _quests.ListActive().Where(quest => quest != currentQuest).ToList()
            : [];
        var pendingQuests = others.Where(quest => !_quests.IsComplete(quest)).ToList();
        _othersLabel.Visible = _isDetailed && pendingQuests.Count > 0;
        _othersLabel.Text = Localize("Outras ativas:\n")
            + string.Join('\n', pendingQuests.Take(MaximumOtherQuests).Select(DescribeOther));
        _summaryLabel.Visible = !_isDetailed && pendingQuests.Count > 0;
        _summaryLabel.Text = MobilePlatform.HideKeys(pendingQuests.Count == 1
            ? Localize("+1 missão ativa  •  detalhes [Tab]")
            : Localize($"+{pendingQuests.Count} missões ativas  •  detalhes [Tab]"));
        var claimableCount = others.Count(_quests.CanClaim);
        _rewardLabel.Visible = claimableCount > 0;
        _rewardLabel.Text = MobilePlatform.HideKeys(claimableCount == 1
            ? Localize("✓ 1 recompensa para receber [J]")
            : Localize($"✓ {claimableCount} recompensas para receber [J]"));
    }

    private string DescribeOther(QuestDefinition quest)
    {
        return quest.Amount > 1
            ? $"•  {quest.Title}  {_quests.GetProgress(quest):N0}/{quest.Amount:N0}"
            : $"•  {quest.Title}";
    }

    private static StyleBoxFlat CreateBackground()
    {
        return new StyleBoxFlat
        {
            BgColor = BackgroundColor,
            BorderColor = AccentColor,
            BorderWidthLeft = 2,
            CornerRadiusTopLeft = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginLeft = 9f,
            ContentMarginTop = 5f,
            ContentMarginRight = 8f,
            ContentMarginBottom = 6f
        };
    }

    private static ProgressBar CreateProgressBar()
    {
        var progressBar = new ProgressBar
        {
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0f, ProgressBarHeight),
            MouseFilter = MouseFilterEnum.Ignore
        };
        progressBar.AddThemeStyleboxOverride("background", CreateBarStyle(TrackColor));
        progressBar.AddThemeStyleboxOverride("fill", CreateBarStyle(AccentColor));
        progressBar.AddThemeFontSizeOverride("font_size", 1);
        return progressBar;
    }

    private static StyleBoxFlat CreateBarStyle(Color color)
    {
        return new StyleBoxFlat
        {
            BgColor = color,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        };
    }

    private static Label CreateLabel(int fontSize, Color color)
    {
        var label = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(TextWidth, 0f),
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = color
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 4);
        return label;
    }
}

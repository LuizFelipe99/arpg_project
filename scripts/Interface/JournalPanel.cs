using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Players;
using ArpgBase.Quests;
using Godot;

namespace ArpgBase.Interface;

public partial class JournalPanel : PanelContainer
{
    private const float ContentWidth = 540f;
    private const float QuestListHeight = 372f;
    private const int TextFontSize = 14;
    private const int DetailFontSize = 12;
    private static string OptionalNotice => Localize("As missões são opcionais: nenhum mapa, chefe ou Fenda depende delas.");

    private static readonly Color ChapterColor = InterfacePalette.Portal;
    private static readonly Color StoryColor = InterfacePalette.Frost;
    private static readonly Color GiverColor = InterfacePalette.Muted;
    private static readonly Color DoneColor = new(0.55f, 0.85f, 0.5f);
    private static readonly Color WarningColor = new(1f, 0.48f, 0.42f);

    private readonly PanelTabs _tabs = new();
    private readonly Label _titleLabel = CreateText(18, ChapterColor);
    private readonly Label _storyLabel = CreateText(TextFontSize, StoryColor);
    private readonly VBoxContainer _questList = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _statusLabel = CreateText(TextFontSize, Colors.White);
    private readonly Button _claimAllButton = new() { FocusMode = FocusModeEnum.None };

    private Character _character = null!;
    private bool _isShrinking;
    private GameCatalog _catalog = null!;
    private IActionRunner _actions = null!;
    private QuestChapter _chapter = null!;

    public void Initialize(Character character, GameCatalog catalog, IActionRunner actions)
    {
        _character = character;
        _catalog = catalog;
        _actions = actions;
        _chapter = character.Quests.CurrentChapter;
        BuildContent();
        var frameRefresh = new FrameRefresh(this, RefreshWhenVisible);
        character.Quests.Changed += frameRefresh.Request;
        character.Memories.Changed += frameRefresh.Request;
        VisibilityChanged += OpenCurrentChapter;
    }

    public void Open(QuestChapter chapter)
    {
        Visible = true;
        ShowChapter(chapter);
    }

    private void BuildContent()
    {
        var content = new VBoxContainer { CustomMinimumSize = new Vector2(ContentWidth, 0f) };
        content.AddThemeConstantOverride("separation", 8);
        var header = new PanelHeader();
        header.Initialize(Localize("Diário"), Hide);
        content.AddChild(header);
        var chapters = _character.Quests.Chapters;
        _tabs.Initialize(chapters.Select(chapter => chapter.Name).ToList(), 0);
        _tabs.TabSelected += chapterIndex => ShowChapter(chapters[chapterIndex]);
        content.AddChild(_tabs);
        content.AddChild(CreateTitleRow());
        content.AddChild(_storyLabel);
        content.AddChild(CreateLine(OptionalNotice, DetailFontSize, GiverColor));
        content.AddChild(new HSeparator());
        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(ContentWidth, QuestListHeight),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        _questList.AddThemeConstantOverride("separation", 10);
        scroll.AddChild(_questList);
        content.AddChild(scroll);
        content.AddChild(_statusLabel);
        AddChild(content);
    }

    private HBoxContainer CreateTitleRow()
    {
        _claimAllButton.Pressed += ClaimAll;
        var row = new HBoxContainer();
        row.AddChild(_titleLabel);
        row.AddChild(_claimAllButton);
        return row;
    }

    private void OpenCurrentChapter()
    {
        if (Visible)
        {
            ShowChapter(_character.Quests.CurrentChapter);
        }
    }

    private void ShowChapter(QuestChapter chapter)
    {
        _chapter = chapter;
        _statusLabel.Text = string.Empty;
        RefreshWhenVisible();
    }

    private void RefreshWhenVisible()
    {
        if (!Visible)
        {
            return;
        }

        var quests = _character.Quests;
        var isOpen = quests.IsOpen(_chapter);
        _tabs.Select(quests.Chapters.TakeWhile(chapter => chapter != _chapter).Count());
        ShrinkOnNextFrame();
        _claimAllButton.Visible = quests.ClaimableCount > 1;
        _claimAllButton.Text = Localize($"Receber tudo ({quests.ClaimableCount})");
        _titleLabel.Text = isOpen ? _chapter.Title : Localize("Página em branco");
        _storyLabel.Text = isOpen ? _chapter.Story : DescribeLock();
        foreach (var child in _questList.GetChildren())
        {
            _questList.RemoveChild(child);
            child.QueueFree();
        }

        if (!isOpen)
        {
            return;
        }

        foreach (var quest in _chapter.Quests)
        {
            _questList.AddChild(CreateQuestEntry(quest));
        }

        AddMemories();
    }

    private void AddMemories()
    {
        var log = _character.Memories;
        var memories = log.Memories
            .Select(memory => (Memory: memory, Zone: _catalog.Zones.First(zone => zone.Id == memory.ZoneId)))
            .Where(entry => entry.Zone.Act == _chapter.Act && _chapter.RequiredDifficultyId is null)
            .ToList();
        if (memories.Count == 0)
        {
            return;
        }

        var foundCount = memories.Count(entry => log.IsFound(entry.Memory));
        _questList.AddChild(new HSeparator());
        _questList.AddChild(CreateLine(Localize($"Pedras da memória: {foundCount}/{memories.Count}"), 16, ChapterColor));
        foreach (var (memory, zone) in memories)
        {
            _questList.AddChild(log.IsFound(memory)
                ? CreateLine($"{memory.Title} ({zone.Name})\n“{memory.Text}”", TextFontSize, StoryColor)
                : CreateLine($"??? ({zone.Name})", TextFontSize, GiverColor));
        }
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

    private string DescribeLock()
    {
        return _chapter.RequiredDifficultyId is { } difficultyId
            ? Localize($"Vença a dificuldade {_catalog.GetDifficultyOrDefault(difficultyId).Name} para continuar a história.")
            : Localize($"Derrote o chefe do Ato {_chapter.Act - 1} para continuar a história.");
    }

    private VBoxContainer CreateQuestEntry(QuestDefinition quest)
    {
        var quests = _character.Quests;
        var isClaimed = quests.IsClaimed(quest);
        var entry = new VBoxContainer();
        entry.AddThemeConstantOverride("separation", 2);
        var titleRow = new HBoxContainer();
        var title = CreateText(16, isClaimed ? DoneColor : Colors.White);
        title.Text = isClaimed ? $"✓ {quest.Title}" : quest.Title;
        titleRow.AddChild(title);
        if (!isClaimed)
        {
            titleRow.AddChild(quests.CanClaim(quest) ? CreateClaimButton(quest) : CreateFollowButton(quest));
        }

        entry.AddChild(titleRow);
        entry.AddChild(CreateLine($"{quest.Giver}  •  {DescribeState(quest)}", DetailFontSize, GiverColor));
        entry.AddChild(CreateLine(
            isClaimed ? $"“{quest.Completion}”" : quest.Description, TextFontSize, isClaimed ? StoryColor : Colors.White));
        if (!isClaimed)
        {
            AddSteps(entry, quest);
            entry.AddChild(CreateLine(
                Localize($"Recompensa: {QuestTexts.DescribeReward(quest.Reward, _catalog)}"), DetailFontSize, ChapterColor));
        }

        return entry;
    }

    private void AddSteps(VBoxContainer entry, QuestDefinition quest)
    {
        var steps = _character.Quests.Guide.ListSteps(quest);
        var currentStep = steps.FirstOrDefault(step => !step.IsDone);
        foreach (var step in steps)
        {
            var mark = step.IsDone ? "✓" : step == currentStep ? "»" : "•";
            var color = step.IsDone ? DoneColor : step == currentStep ? ChapterColor : GiverColor;
            entry.AddChild(CreateLine($"   {mark}  {step.Text}", DetailFontSize + 1, color));
        }
    }

    private string DescribeState(QuestDefinition quest)
    {
        var quests = _character.Quests;
        if (quests.IsClaimed(quest))
        {
            return Localize("Concluída");
        }

        if (quests.CanClaim(quest))
        {
            return Localize("Pronta para receber");
        }

        return quests.CurrentQuest == quest ? Localize("Seguindo na tela") : Localize("Ativa");
    }

    private Button CreateFollowButton(QuestDefinition quest)
    {
        var isFollowed = _character.Quests.CurrentQuest == quest;
        var button = new Button
        {
            Text = isFollowed ? Localize("Seguindo") : Localize("Seguir"),
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(110f, 30f),
            Disabled = isFollowed,
            TooltipText = Localize("Mostra esta missão embaixo do minimapa")
        };
        button.Pressed += () => _character.Quests.Follow(quest);
        return button;
    }

    private Button CreateClaimButton(QuestDefinition quest)
    {
        var button = new Button
        {
            Text = Localize("Receber"),
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(110f, 30f),
            Disabled = !_character.Quests.CanClaim(quest)
        };
        button.Pressed += () => Claim(quest);
        return button;
    }

    private async void Claim(QuestDefinition quest)
    {
        if (_actions.IsBusy)
        {
            ShowStatus(Localize("Espere o servidor responder"), WarningColor);
            return;
        }

        await RunClaimAsync(quest);
    }

    private async void ClaimAll()
    {
        if (_actions.IsBusy)
        {
            ShowStatus(Localize("Espere o servidor responder"), WarningColor);
            return;
        }

        var claimedCount = 0;
        foreach (var quest in _character.Quests.ListClaimable())
        {
            if (!await RunClaimAsync(quest))
            {
                return;
            }

            claimedCount++;
        }

        ShowStatus(Localize($"{claimedCount} recompensas recebidas. Os equipamentos estão na mochila."), DoneColor);
    }

    private async Task<bool> RunClaimAsync(QuestDefinition quest)
    {
        var outcome = await _actions.RunAsync(new ClaimQuest(quest.Id));
        if (!IsInsideTree())
        {
            return false;
        }

        ShowStatus(
            outcome.IsCompleted ? Localize($"Recebido: {DescribeDelivery(quest, outcome)}") : outcome.FailureReason,
            outcome.IsCompleted ? DoneColor : WarningColor);
        RefreshWhenVisible();
        return outcome.IsCompleted;
    }

    private string DescribeDelivery(QuestDefinition quest, ActionOutcome outcome)
    {
        return outcome.Item is { } item
            ? Localize($"{_catalog.GetItem(item.DefinitionId).Name} e {quest.Reward.Gold:N0} de ouro")
            : QuestTexts.DescribeReward(quest.Reward, _catalog);
    }

    private void ShowStatus(string text, Color color)
    {
        _statusLabel.Text = text;
        _statusLabel.Modulate = color;
    }

    private static Label CreateLine(string text, int fontSize, Color color)
    {
        var label = CreateText(fontSize, color);
        label.Text = text;
        return label;
    }

    private static Label CreateText(int fontSize, Color color)
    {
        var label = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            Modulate = color
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        return label;
    }
}

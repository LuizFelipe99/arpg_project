using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.World;

namespace ArpgBase.Quests;

public sealed class QuestLog
{
    private readonly GameCatalog _catalog;
    private readonly WorldProgress _world;
    private readonly Dictionary<string, int> _progress;
    private readonly HashSet<string> _claimedIds;
    private readonly HashSet<string> _announcedIds;

    public QuestLog(
        GameCatalog catalog,
        WorldProgress world,
        IReadOnlyDictionary<string, int>? progress,
        IEnumerable<string>? claimedIds,
        string? followedId = null)
    {
        _catalog = catalog;
        _world = world;
        _progress = new Dictionary<string, int>(progress ?? new Dictionary<string, int>());
        _claimedIds = [.. claimedIds ?? []];
        FollowedId = catalog.Quests.FindQuest(followedId ?? string.Empty)?.Id;
        Guide = new QuestGuide(catalog, world, this);
        _announcedIds = ListCompleted().Select(quest => quest.Id).ToHashSet();
        world.Changed += Refresh;
    }

    public event Action? Changed;
    public event Action<QuestDefinition>? QuestCompleted;

    public QuestGuide Guide { get; }
    public string? FollowedId { get; private set; }
    public QuestDefinition? CurrentQuest => FindFollowed() ?? FindNext();
    public IReadOnlyList<QuestChapter> Chapters => _catalog.Quests.Chapters;
    public IReadOnlyDictionary<string, int> Progress => _progress;
    public IReadOnlyCollection<string> ClaimedIds => _claimedIds;
    public bool IsUntouched => _progress.Count == 0 && _claimedIds.Count == 0;
    public QuestChapter CurrentChapter => Chapters.FirstOrDefault(chapter => IsOpen(chapter) && !IsFinished(chapter))
        ?? Chapters.Last(IsOpen);
    public int ClaimableCount => ListClaimable().Count;

    public bool IsOpen(QuestChapter chapter)
    {
        if (chapter.RequiredDifficultyId is { } difficultyId)
        {
            return _world.ClearedDifficultyIds.Contains(difficultyId);
        }

        return chapter.Act <= 1 || _world.HasCompletedAct(chapter.Act - 1);
    }

    public bool IsActive(QuestDefinition quest) => !IsClaimed(quest) && IsOpen(FindChapter(quest));

    public void Follow(QuestDefinition quest)
    {
        if (!IsActive(quest) || FollowedId == quest.Id)
        {
            return;
        }

        FollowedId = quest.Id;
        Changed?.Invoke();
    }

    public IReadOnlyList<QuestDefinition> ListActive()
    {
        return Chapters.Where(IsOpen).SelectMany(chapter => chapter.Quests).Where(IsActive).ToList();
    }

    public QuestChapter FindChapter(QuestDefinition quest) => Chapters.First(chapter => chapter.Quests.Contains(quest));

    public IReadOnlyList<QuestDefinition> ListClaimable()
    {
        return ListCompleted().Where(quest => !IsClaimed(quest)).ToList();
    }

    public bool IsClaimed(QuestDefinition quest) => _claimedIds.Contains(quest.Id);

    public bool IsComplete(QuestDefinition quest) => GetProgress(quest) >= quest.Amount;

    public bool CanClaim(QuestDefinition quest)
    {
        return !IsClaimed(quest) && IsComplete(quest) && IsOpen(FindChapter(quest));
    }

    public int GetProgress(QuestDefinition quest)
    {
        return quest.Kind switch
        {
            QuestKind.ReachZone => CountWhen(_world.HasReachedOnAnyDifficulty(quest.TargetId!)),
            QuestKind.CompleteAct => CountWhen(_world.HasCompletedAct(FindChapter(quest).Act)),
            QuestKind.ClearDifficulty => CountWhen(_world.ClearedDifficultyIds.Contains(quest.TargetId!)),
            QuestKind.ReachRiftLevel => Math.Min(_world.HighestRiftLevel, quest.Amount),
            _ => Math.Clamp(_progress.GetValueOrDefault(quest.Id), 0, quest.Amount)
        };
    }

    public void RecordKill(ZoneDefinition zone, bool isElite)
    {
        var hasAdvanced = false;
        foreach (var chapter in Chapters.Where(chapter => chapter.Act == zone.Act && IsOpen(chapter)))
        {
            foreach (var quest in chapter.Quests.Where(quest => CountsKill(quest, zone, isElite) && !IsComplete(quest)))
            {
                _progress[quest.Id] = GetProgress(quest) + 1;
                hasAdvanced = true;
            }
        }

        if (hasAdvanced)
        {
            Refresh();
        }
    }

    public void MarkClaimed(IReadOnlyCollection<string> questIds)
    {
        if (questIds.Count == 0)
        {
            return;
        }

        _claimedIds.UnionWith(questIds);
        Changed?.Invoke();
    }

    private static int CountWhen(bool isDone) => isDone ? 1 : 0;

    private static bool CountsKill(QuestDefinition quest, ZoneDefinition zone, bool isElite)
    {
        return quest.Kind switch
        {
            QuestKind.KillInZone => quest.TargetId == zone.Id,
            QuestKind.KillElites => isElite,
            _ => false
        };
    }

    private bool IsFinished(QuestChapter chapter) => chapter.Quests.All(IsClaimed);

    private QuestDefinition? FindFollowed()
    {
        return FollowedId is { } followedId && _catalog.Quests.FindQuest(followedId) is { } quest && IsActive(quest)
            ? quest
            : null;
    }

    private QuestDefinition? FindNext()
    {
        var pendingQuests = CurrentChapter.Quests.Where(IsActive).ToList();
        return pendingQuests.FirstOrDefault(quest => !IsComplete(quest)) ?? pendingQuests.FirstOrDefault();
    }

    private List<QuestDefinition> ListCompleted()
    {
        return Chapters.Where(IsOpen).SelectMany(chapter => chapter.Quests).Where(IsComplete).ToList();
    }

    private void Refresh()
    {
        foreach (var quest in ListCompleted().Where(quest => _announcedIds.Add(quest.Id)))
        {
            QuestCompleted?.Invoke(quest);
        }

        Changed?.Invoke();
    }
}

using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.World;

namespace ArpgBase.Quests;

public sealed class QuestGuide(GameCatalog catalog, WorldProgress world, QuestLog quests)
{
    private const int FirstMapIndex = 1;
    private const int FirstWaypointIndex = 2;

    public QuestAdvice Advise(QuestDefinition quest, ZoneDefinition? currentZone)
    {
        if (quests.CanClaim(quest))
        {
            return AdviseClaim(quest, currentZone);
        }

        return quest.Kind switch
        {
            QuestKind.KillInZone => AdviseHunt(catalog.GetZone(quest.TargetId!), currentZone),
            QuestKind.KillElites => AdviseEliteHunt(quests.FindChapter(quest).Act, currentZone),
            QuestKind.ReachZone => AdvisePath(catalog.GetZone(quest.TargetId!), currentZone),
            QuestKind.CompleteAct => AdviseBoss(FindLair(quests.FindChapter(quest).Act), currentZone),
            QuestKind.ClearDifficulty => AdviseDifficulty(catalog.GetDifficultyOrDefault(quest.TargetId), currentZone),
            QuestKind.ReachRiftLevel => AdviseRift(currentZone),
            _ => new QuestAdvice(string.Empty)
        };
    }

    public string DescribeGoal(QuestDefinition quest)
    {
        var progress = Localize($"{quests.GetProgress(quest):N0} de {quest.Amount:N0}");
        var act = quests.FindChapter(quest).Act;
        return quest.Kind switch
        {
            QuestKind.KillInZone => Localize($"{catalog.GetZone(quest.TargetId!).Name}: {progress} monstros"),
            QuestKind.KillElites => Localize($"Mapas do Ato {act}: {progress} elites"),
            QuestKind.ReachZone => Localize($"Chegar a {catalog.GetZone(quest.TargetId!).Name}"),
            QuestKind.CompleteAct => Localize($"Derrotar {FindBossName(FindLair(act))}, o chefe do Ato {act}"),
            QuestKind.ClearDifficulty => Localize($"Vencer os cinco atos: {catalog.GetDifficultyOrDefault(quest.TargetId).Name}"),
            QuestKind.ReachRiftLevel => Localize($"Maior Fenda vencida: {progress}"),
            _ => string.Empty
        };
    }

    public IReadOnlyList<QuestStep> ListSteps(QuestDefinition quest)
    {
        var steps = ListGoalSteps(quest);
        steps.Add(new QuestStep(Localize($"Receber a recompensa ({quest.Giver})"), quests.IsClaimed(quest)));
        return steps;
    }

    private List<QuestStep> ListGoalSteps(QuestDefinition quest)
    {
        var chapter = quests.FindChapter(quest);
        var isComplete = quests.IsComplete(quest);
        var progress = $"{quests.GetProgress(quest):N0}/{quest.Amount:N0}";
        return quest.Kind switch
        {
            QuestKind.KillInZone =>
            [
                new QuestStep(
                    Localize($"Ir para {DescribeZone(catalog.GetZone(quest.TargetId!))}"),
                    isComplete || quests.GetProgress(quest) > 0),
                new QuestStep(Localize($"Derrotar {quest.Amount} monstros lá: {progress}"), isComplete)
            ],
            QuestKind.KillElites =>
            [
                new QuestStep(Localize($"Derrotar {quest.Amount} elites em qualquer mapa do Ato {chapter.Act}: {progress}"), isComplete)
            ],
            QuestKind.ReachZone => ListPathSteps(catalog.GetZone(quest.TargetId!), isComplete),
            QuestKind.CompleteAct => ListBossSteps(FindLair(chapter.Act), isComplete),
            QuestKind.ClearDifficulty => ListActSteps(catalog.GetDifficultyOrDefault(quest.TargetId), isComplete),
            QuestKind.ReachRiftLevel => [new QuestStep(Localize($"Vencer a Fenda de nível {quest.Amount}: {progress}"), isComplete)],
            _ => []
        };
    }

    private List<QuestStep> ListPathSteps(ZoneDefinition target, bool isComplete)
    {
        var route = ListRoute(target.Act);
        var reachedIndex = FindReachedIndex(route);
        return route
            .Take(route.IndexOf(target) + 1)
            .Skip(FirstWaypointIndex)
            .Select((zone, order) => new QuestStep(
                Localize($"Ativar o waypoint: {DescribeZone(zone)}"), isComplete || order + FirstWaypointIndex <= reachedIndex))
            .ToList();
    }

    private List<QuestStep> ListBossSteps(ZoneDefinition lair, bool isComplete)
    {
        var lastMap = catalog.Zones.Single(zone => zone.NextZoneId == lair.Id);
        var steps = ListPathSteps(lastMap, isComplete);
        steps.Add(new QuestStep(Localize($"Derrotar {FindBossName(lair)}: {DescribeZone(lair)}"), isComplete));
        return steps;
    }

    private List<QuestStep> ListActSteps(DifficultyDefinition difficulty, bool isComplete)
    {
        return catalog.Zones
            .Where(zone => zone.Kind == ZoneKind.Boss)
            .Select(lair => new QuestStep(
                Localize($"Ato {lair.Act}: derrotar {FindBossName(lair)}"), isComplete || HasWonOn(difficulty, lair)))
            .ToList();
    }

    private QuestAdvice AdviseClaim(QuestDefinition quest, ZoneDefinition? currentZone)
    {
        var act = quests.FindChapter(quest).Act;
        return currentZone is { IsTown: true } && currentZone.Act == act
            ? new QuestAdvice(Localize($"Pronta! Fale com {FindShortName(quest.Giver)} ou aperte J para receber."), QuestLandmark.Giver)
            : new QuestAdvice(Localize("Pronta! Aperte J e clique em Receber."));
    }

    private QuestAdvice AdviseHunt(ZoneDefinition target, ZoneDefinition? currentZone)
    {
        if (currentZone == target)
        {
            return new QuestAdvice(Localize("É aqui! Derrote os monstros deste mapa."));
        }

        return world.HasUnlocked(target) ? AdviseTravel(target, currentZone) : AdvisePath(target, currentZone);
    }

    private QuestAdvice AdviseEliteHunt(int act, ZoneDefinition? currentZone)
    {
        if (currentZone is { Kind: ZoneKind.Hunt } && currentZone.Act == act)
        {
            return new QuestAdvice(Localize("É aqui! Elites são os monstros maiores, com pontos grandes no minimapa."));
        }

        var route = ListRoute(act);
        var reachedIndex = Math.Min(FindReachedIndex(route), route.Count - FirstMapIndex - 1);
        return AdviseTravel(route[Math.Max(FirstMapIndex, reachedIndex)], currentZone);
    }

    private QuestAdvice AdviseBoss(ZoneDefinition lair, ZoneDefinition? currentZone)
    {
        return currentZone == lair
            ? new QuestAdvice(Localize($"É aqui! Derrote {FindBossName(lair)}."))
            : AdvisePath(lair, currentZone);
    }

    private QuestAdvice AdviseDifficulty(DifficultyDefinition difficulty, ZoneDefinition? currentZone)
    {
        if (!world.HasUnlocked(difficulty))
        {
            return new QuestAdvice(Localize($"Vença antes a dificuldade {world.FindPrevious(difficulty)!.Name}."));
        }

        if (world.Difficulty != difficulty)
        {
            return new QuestAdvice(
                Localize($"Num waypoint, abra o mapa (M) e escolha {difficulty.Name} no topo."), QuestLandmark.Waypoint);
        }

        var nextLair = catalog.Zones.First(zone => zone.Kind == ZoneKind.Boss && !HasWonOn(difficulty, zone));
        return AdviseBoss(nextLair, currentZone);
    }

    private QuestAdvice AdviseRift(ZoneDefinition? currentZone)
    {
        if (!world.HasUnlockedRifts)
        {
            var requiredDifficulty = catalog.GetDifficultyOrDefault(catalog.Rifts.RequiredDifficultyId);
            return new QuestAdvice(Localize($"As Fendas abrem quando você vencer a dificuldade {requiredDifficulty.Name}."));
        }

        if (currentZone is not { IsTown: true })
        {
            return new QuestAdvice(Localize("Volte à cidade (T). O portal das Fendas fica lá."));
        }

        var nextLevel = world.HighestRiftLevel + 1;
        return nextLevel <= world.HighestOpenableRiftLevel
            ? new QuestAdvice(Localize($"Entre no portal das Fendas e vença o nível {nextLevel}."), QuestLandmark.RiftGate)
            : new QuestAdvice(
                Localize($"No portal das Fendas, aba Chefes, derrote {FindBlockingBossName()}."), QuestLandmark.RiftGate);
    }

    private QuestAdvice AdvisePath(ZoneDefinition target, ZoneDefinition? currentZone)
    {
        var route = ListRoute(target.Act);
        var reachedIndex = Math.Min(FindReachedIndex(route), route.IndexOf(target) - 1);
        if (reachedIndex < 0)
        {
            return new QuestAdvice(Localize($"Avance na história até chegar ao Ato {target.Act}."));
        }

        var currentIndex = currentZone is null ? -1 : route.IndexOf(currentZone);
        var startIndex = Math.Max(reachedIndex, FirstMapIndex);
        if (currentIndex > startIndex && currentZone!.Kind == ZoneKind.Hunt)
        {
            return new QuestAdvice(Localize("Ache o waypoint deste mapa e passe por ele."), QuestLandmark.Waypoint);
        }

        return currentIndex == startIndex
            ? new QuestAdvice(Localize($"Ache a saída deste mapa. Ela leva a {route[startIndex + 1].Name}."), QuestLandmark.Exit)
            : AdviseTravel(route[startIndex], currentZone);
    }

    private static QuestAdvice AdviseTravel(ZoneDefinition destination, ZoneDefinition? currentZone)
    {
        var text = currentZone is { IsTown: true }
            ? Localize($"No waypoint, abra o mapa (M) e viaje para {destination.Name}.")
            : Localize($"Volte à cidade (T) e viaje para {destination.Name} pelo mapa (M).");
        return new QuestAdvice(text, QuestLandmark.Waypoint, destination.Id);
    }

    private List<ZoneDefinition> ListRoute(int act)
    {
        var route = new List<ZoneDefinition> { catalog.GetTownOfAct(act) };
        while (route[^1].Kind != ZoneKind.Boss)
        {
            route.Add(catalog.GetZone(route[^1].NextZoneId!));
        }

        return route;
    }

    private int FindReachedIndex(List<ZoneDefinition> route) => route.FindLastIndex(world.HasUnlocked);

    private ZoneDefinition FindLair(int act) => catalog.Zones.Single(zone => zone.Kind == ZoneKind.Boss && zone.Act == act);

    private bool HasWonOn(DifficultyDefinition difficulty, ZoneDefinition lair)
    {
        if (world.ClearedDifficultyIds.Contains(difficulty.Id))
        {
            return true;
        }

        return world.Difficulty == difficulty
            && lair != catalog.FinalLair
            && world.HasUnlocked(catalog.GetZone(lair.NextZoneId!));
    }

    private string FindBlockingBossName() =>
        FindShortName(catalog.GetEnemy(world.FindBlockingRiftBoss()!.EnemyId).Name);

    private string FindBossName(ZoneDefinition lair) => FindShortName(catalog.GetEnemy(lair.Enemies[0].EnemyId).Name);

    private string DescribeZone(ZoneDefinition zone) => Localize($"{zone.Name} (nível {world.Difficulty.GetLevel(zone)})");

    private static string FindShortName(string fullName) => fullName.Split(',')[0];
}

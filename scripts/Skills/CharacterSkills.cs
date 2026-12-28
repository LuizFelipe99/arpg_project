using ArpgBase.Combat;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Skills;

public sealed class CharacterSkills
{
    private readonly GameCatalog _catalog;
    private readonly Func<int> _readLevel;
    private readonly float _skillDamageScale;
    private readonly Func<SkillHaste> _readSkillHaste;
    private readonly Func<Element, int> _readSkillLevelBonus;
    private readonly Func<SkillDefinition, IEnumerable<UniqueEffect>> _findEquipmentEffects;
    private readonly MinionSquadPlanner _squadPlanner;
    private readonly Dictionary<(SkillDefinition Skill, int AdditionalRanks), SkillProfile> _profiles = [];

    public CharacterSkills(
        GameCatalog catalog,
        CharacterClass characterClass,
        CharacterSave save,
        Func<int> readLevel,
        Func<SkillHaste> readSkillHaste,
        Func<Element, int> readSkillLevelBonus,
        Func<SkillDefinition, IEnumerable<UniqueEffect>> findEquipmentEffects,
        Func<StatType, float> readStatBonus,
        Func<string, bool> hasReachedZone)
    {
        _catalog = catalog;
        _readLevel = readLevel;
        _skillDamageScale = characterClass.SkillDamageScale;
        _readSkillHaste = readSkillHaste;
        _readSkillLevelBonus = readSkillLevelBonus;
        _findEquipmentEffects = findEquipmentEffects;
        _squadPlanner = new MinionSquadPlanner(
            catalog.Minions, readStatBonus, () => Book!.GetPassiveBonus(PassiveEffectKind.EternalMinions) > 0f);
        Trees = catalog.FindTrees(characterClass);
        Book = new SkillBook(Trees, catalog.Passives, save.SkillRanks, save.Level);
        Access = new SkillTreeAccess(Trees, characterClass.Id, catalog.TreeUnlockRules, Book, readLevel, hasReachedZone);
        Augments = new AugmentBook(catalog.Augments, catalog.AugmentTiers, save.AugmentRanks, save.Level);
        Loadout = new SkillLoadout(save.SkillSlots);
    }

    public event Action? Changed;

    public IReadOnlyList<SkillTreeDefinition> Trees { get; }
    public SkillBook Book { get; }
    public SkillTreeAccess Access { get; }
    public AugmentBook Augments { get; }
    public SkillLoadout Loadout { get; }
    public int AvailableSkillPoints => Book.CountAvailablePoints(_readLevel());
    public int AvailableAugmentPoints => Augments.CountAvailablePoints(_readLevel());
    public int EarnedSkillPoints => SkillBook.PointsPerLevel * _readLevel();
    public int EarnedAugmentPoints => AugmentBook.PointsPerLevel * _readLevel();

    public bool CanInvestSkillPoint()
    {
        return AvailableSkillPoints > 0 && Trees.SelectMany(tree => tree.Nodes).Any(HasRoom);
    }

    public bool CanInvestAugmentPoint()
    {
        return AvailableAugmentPoints > 0
            && _catalog.Skills.Where(skill => IsLearned(skill.Id)).Any(HasAugmentRoom);
    }

    public bool HasAugmentRoom(SkillDefinition skill)
    {
        return Augments.FindBySkill(skill).Any(augment => Augments.HasRoom(augment, _readLevel()));
    }

    public bool IsLearned(string nodeId) => Book.GetRank(nodeId) > 0;

    public bool IsUnlocked(SkillTreeNode node)
    {
        return Book.IsUnlocked(node, _readLevel()) && Access.CanEnter(FindTree(node));
    }

    public ResourceDefinition? FindResource()
    {
        return Trees.FirstOrDefault(tree => tree.Resource is not null && Access.IsActive(tree))?.Resource;
    }

    public SkillTreeDefinition FindTree(SkillTreeNode node) => Trees.First(tree => tree.Nodes.Contains(node));

    private bool HasRoom(SkillTreeNode node)
    {
        return IsUnlocked(node) && Book.GetRank(node.Id) < Book.GetRankLimit(node, _readLevel());
    }

    public SkillProfile? FindInSlot(int slotIndex)
    {
        return Loadout.SkillIds[slotIndex] is { } skillId && IsLearned(skillId)
            ? CreateProfile(_catalog.GetSkill(skillId))
            : null;
    }

    public SkillProfile CreateProfile(SkillDefinition skill, int additionalRanks = 0)
    {
        if (_profiles.TryGetValue((skill, additionalRanks), out var knownProfile))
        {
            return knownProfile;
        }

        return _profiles[(skill, additionalRanks)] = CalculateProfile(skill, additionalRanks);
    }

    public void ForgetProfiles()
    {
        _profiles.Clear();
    }

    private SkillProfile CalculateProfile(SkillDefinition skill, int additionalRanks)
    {
        var investedRank = Math.Clamp(Book.GetRank(skill.Id) + additionalRanks, 1, SkillBook.MaximumRank);
        var rank = investedRank + GetBonusRank(skill);
        var equipmentEffects = _findEquipmentEffects(skill).ToList();
        var transformations = UniqueTransformations.Merge(Augments.FindActiveTransformations(skill), equipmentEffects);
        var modifiers = Augments.SumModifiers(skill);
        foreach (var equipmentModifier in equipmentEffects.SelectMany(UniqueTransformations.FindGeneralModifiers))
        {
            modifiers[equipmentModifier.Modifier] = modifiers.GetValueOrDefault(equipmentModifier.Modifier) + equipmentModifier.Value;
        }

        var profile = SkillProfile.Create(skill, rank, modifiers, transformations, _readSkillHaste());
        var tagScale = SkillTagRules.CalculateDamageScale(skill, _catalog.SkillTagBalances);
        return _squadPlanner.Arrange(
            profile with { DamageMultiplier = profile.DamageMultiplier * _skillDamageScale * tagScale });
    }

    public IEnumerable<MinionSquad> FindSquads()
    {
        return _catalog.Skills
            .Where(skill => skill.Kind == SkillKind.Summon && IsLearned(skill.Id))
            .SelectMany(skill => CreateProfile(skill).Squads);
    }

    public int GetBonusRank(SkillDefinition skill)
    {
        return Book.GetRank(skill.Id) > 0 ? Math.Max(0, _readSkillLevelBonus(skill.Element)) : 0;
    }

    public void Invest(SkillTreeNode node, int points)
    {
        if (!Access.CanEnter(FindTree(node)) || !Book.TryInvest(node, points, _readLevel()))
        {
            return;
        }

        if (_catalog.FindSkill(node.Id) is not null)
        {
            Loadout.AssignToFreeSlot(node.Id, IsLearned);
        }

        NotifyChange();
    }

    public void Invest(AugmentDefinition augment)
    {
        if (!IsLearned(augment.SkillId) || !Augments.TryInvest(augment, _readLevel()))
        {
            return;
        }

        NotifyChange();
    }

    public void Assign(int slotIndex, SkillDefinition skill)
    {
        if (!IsLearned(skill.Id))
        {
            return;
        }

        Loadout.Assign(slotIndex, skill.Id);
        NotifyChange();
    }

    public void Reset()
    {
        Book.Reset();
        Augments.Reset();
        NotifyChange();
    }

    public void Load(CharacterBuildSave build, int level)
    {
        Book.Load(build.SkillRanks, level);
        Augments.Load(build.AugmentRanks, level);
        Loadout.Load(build.SkillSlots);
        NotifyChange();
    }

    public void ResetAugments(SkillDefinition skill)
    {
        Augments.Reset(skill);
        NotifyChange();
    }

    private void NotifyChange()
    {
        ForgetProfiles();
        Changed?.Invoke();
    }
}

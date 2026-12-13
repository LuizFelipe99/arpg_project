using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class ActionBar : HBoxContainer
{
    private const string UnarmedIconPath = "res://assets/sprites/talent_effect.png";
    private const string EmptySkillIconPath = "res://assets/sprites/talent_keystone.png";
    private const string DashIconPath = "res://assets/sprites/dash.png";
    private const string PortalIconPath = "res://assets/sprites/portal.png";
    private const string EmptySlotDescription =
        "Espaço vazio\n[color=#8c879c]Na árvore de magias (K), passe o mouse em uma magia aprendida e aperte a tecla.[/color]";

    private Player _player = null!;
    private SkillDescriber _describer = null!;
    private SkillTooltip _tooltip = null!;

    public void Initialize(Player player, GameCatalog catalog, SkillTooltip tooltip)
    {
        _player = player;
        _tooltip = tooltip;
        _describer = new SkillDescriber(catalog, player.Character);
        AddSlot("Esq.", ReadAttackState, _describer.DescribeAttack);
        for (var slotIndex = 0; slotIndex < SkillLoadout.SlotCount; slotIndex++)
        {
            AddSkillSlot(slotIndex);
        }

        AddPotionSlot(catalog.GetPotion(PotionType.Health), "Q");
        AddPotionSlot(catalog.GetPotion(PotionType.Mana), "E");
        for (var slotIndex = 0; slotIndex < EffectPotionBelt.SlotCount; slotIndex++)
        {
            AddEffectPotionSlot(slotIndex);
        }

        AddSlot("Espaço", () => new ActionSlotState(DashIconPath, _player.DashCooldown.RemainingRatio, true, ""));
        AddSlot("T", () => new ActionSlotState(PortalIconPath, 0f, !_player.IsInTown, ""));
    }

    private void AddSkillSlot(int slotIndex)
    {
        var slot = AddSlot(
            SkillInput.KeyNames[slotIndex], () => ReadSkillState(slotIndex), () => DescribeSkillSlot(slotIndex));
        slot.TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    private void AddPotionSlot(PotionDefinition potion, string keyName)
    {
        AddSlot(keyName, () =>
        {
            var potionCount = _player.Character.CountPotions(potion.Type);
            var cooldownRatio = _player.PotionCooldowns[potion.Type].RemainingRatio;
            return new ActionSlotState(potion.IconPath, cooldownRatio, potionCount > 0, potionCount.ToString());
        });
    }

    private void AddEffectPotionSlot(int slotIndex)
    {
        AddSlot(
            EffectPotionInput.KeyNames[slotIndex],
            () => ReadEffectPotionState(slotIndex),
            () => DescribeEffectPotion(slotIndex));
    }

    private ActionSlotState ReadEffectPotionState(int slotIndex)
    {
        var belt = _player.Character.EffectPotions;
        if (belt.FindInSlot(slotIndex) is not { } potion)
        {
            return new ActionSlotState(EmptySkillIconPath, 0f, false, "");
        }

        var activeRatio = belt.GetRemainingSeconds(potion) / potion.Duration;
        return new ActionSlotState(potion.IconPath, activeRatio, belt.CountUses(potion) > 0, belt.CountCharges(potion).ToString());
    }

    private string DescribeEffectPotion(int slotIndex)
    {
        var belt = _player.Character.EffectPotions;
        if (belt.FindInSlot(slotIndex) is not { } potion)
        {
            return "Espaço de poção de efeito vazio";
        }

        var rules = belt.Rules;
        var remainingSeconds = belt.GetRemainingSeconds(potion);
        var activeLine = remainingSeconds > 0f ? $"\nAtiva: {remainingSeconds:0.0} s" : "";
        return $"[color=#{potion.ColorHex}]{potion.Name}[/color]\n"
            + $"{EffectPotionTexts.DescribeEffect(potion)} por {potion.Duration:0} s\n"
            + $"Cargas: {belt.CountCharges(potion)}/{rules.MaximumCharges} ({belt.CountUses(potion)} usos)"
            + activeLine
            + $"\n[color=#8c879c]Cada uso gasta {rules.ChargesPerUse}. Abates dão {rules.ChargesPerKill}, elites {rules.ChargesPerEliteKill}, e cada 10% da vida de um chefe dá {rules.ChargesPerBossTenth}. A fonte enche tudo.[/color]";
    }

    private ActionSlot AddSlot(string keyName, Func<ActionSlotState> readState, Func<string>? describe = null)
    {
        var slot = new ActionSlot();
        slot.Initialize(keyName, readState);
        AddChild(slot);
        if (describe is null)
        {
            return slot;
        }

        slot.PointerEntered += () => _tooltip.Track(slot, describe);
        slot.PointerLeft += () => _tooltip.Release(slot);
        return slot;
    }

    private string DescribeSkillSlot(int slotIndex)
    {
        return _player.Character.Skills.FindInSlot(slotIndex) is { } profile
            ? _describer.DescribeSkill(profile.Skill)
            : EmptySlotDescription;
    }

    private ActionSlotState ReadAttackState()
    {
        var iconPath = _player.Character.EquippedWeapon?.IconPath ?? UnarmedIconPath;
        return new ActionSlotState(iconPath, 0f, true, "");
    }

    private ActionSlotState ReadSkillState(int slotIndex)
    {
        if (_player.Character.Skills.FindInSlot(slotIndex) is not { } profile)
        {
            return new ActionSlotState(EmptySkillIconPath, 0f, false, "");
        }

        var isAvailable = _player.IsInTown || _player.Vitals.Mana >= profile.ManaCost;
        var cooldownRatio = _player.GetCooldown(profile.Skill).RemainingRatio;
        var iconPath = _player.Character.Skin.FindSkillIcon(profile.Skill.IconPath, profile.Skill.Element);
        return new ActionSlotState(iconPath, cooldownRatio, isAvailable, "");
    }
}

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
    private GameCatalog _catalog = null!;
    private SkillDescriber _describer = null!;
    private SkillTooltip _tooltip = null!;

    public void Initialize(Player player, GameCatalog catalog, SkillTooltip tooltip)
    {
        _player = player;
        _catalog = catalog;
        _tooltip = tooltip;
        _describer = new SkillDescriber(catalog, player.Character);
        AddSlot("Esq.", ReadAttackState, _describer.DescribeAttack);
        for (var slotIndex = 0; slotIndex < SkillLoadout.SlotCount; slotIndex++)
        {
            AddSkillSlot(slotIndex);
        }

        for (var slotIndex = 0; slotIndex < PotionBelt.SlotCount; slotIndex++)
        {
            AddPotionSlot(slotIndex);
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

    private void AddPotionSlot(int slotIndex)
    {
        AddSlot(PotionInput.KeyNames[slotIndex], () => ReadPotionState(slotIndex), () => DescribePotionSlot(slotIndex));
    }

    private ActionSlotState ReadPotionState(int slotIndex)
    {
        var belt = _player.Character.PotionBelt;
        if (belt.FindBasicInSlot(slotIndex) is { } basicType)
        {
            var potion = _catalog.GetPotion(basicType);
            var potionCount = _player.Character.CountPotions(basicType);
            var cooldownRatio = _player.PotionCooldowns[basicType].RemainingRatio;
            return new ActionSlotState(potion.IconPath, cooldownRatio, potionCount > 0, potionCount.ToString());
        }

        if (belt.FindInSlot(slotIndex) is not { } effectPotion)
        {
            return new ActionSlotState(EmptySkillIconPath, 0f, false, "");
        }

        var activeRatio = belt.GetRemainingSeconds(effectPotion) / effectPotion.Duration;
        var charges = belt.CountCharges(effectPotion).ToString();
        return new ActionSlotState(effectPotion.IconPath, activeRatio, belt.CountUses(effectPotion) > 0, charges);
    }

    private string DescribePotionSlot(int slotIndex)
    {
        var belt = _player.Character.PotionBelt;
        if (belt.FindBasicInSlot(slotIndex) is { } basicType)
        {
            return _catalog.GetPotion(basicType).Name;
        }

        if (belt.FindInSlot(slotIndex) is not { } potion)
        {
            return "Espaço de poção vazio\n[color=#8c879c]Escolha as poções no inventário (I).[/color]";
        }

        var rules = belt.Rules;
        var remainingSeconds = belt.GetRemainingSeconds(potion);
        var activeLine = remainingSeconds > 0f ? $"\nAtiva: {remainingSeconds:0.0} s" : "";
        return $"[color=#{potion.ColorHex}]{potion.Name}[/color]\n"
            + $"{EffectPotionTexts.DescribeEffect(potion)} por {potion.Duration:0} s\n"
            + $"Cargas: {belt.CountCharges(potion)}/{rules.MaximumCharges} ({belt.CountUses(potion)} usos)"
            + activeLine
            + $"\n[color=#8c879c]{EffectPotionTexts.DescribeCharging(rules)}[/color]";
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
        var caption = _player.IsSustaining(profile.Skill) ? "ON" : "";
        return new ActionSlotState(iconPath, cooldownRatio, isAvailable, caption);
    }
}

using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Interface;

public partial class ActionBar : HBoxContainer
{
    private const string UnarmedIconPath = "res://assets/sprites/talent_effect.png";
    private const string EmptySkillIconPath = "res://assets/sprites/talent_keystone.png";
    private const string DashIconPath = "res://assets/sprites/dash.png";
    private const string WalkIconPath = "res://assets/sprites/footprints.svg";
    private const string PortalIconPath = "res://assets/sprites/portal.png";
    private static string EmptySlotDescription =>
        Localize("Espaço vazio\n[color=#b3a796]Na árvore de magias (K), passe o mouse em uma magia aprendida e aperte a tecla.[/color]");

    private Player _player = null!;
    private GameCatalog _catalog = null!;
    private SkillDescriber _describer = null!;
    private SkillTooltip _tooltip = null!;
    private readonly List<ActionSlot> _slots = [];
    private readonly ActionBarLayer _smoothIconLayer = new() { TextureFilter = TextureFilterEnum.LinearWithMipmaps };
    private readonly ActionBarLayer _overlayLayer = new();
    private readonly LeftClickMenu _leftClickMenu = new();
    private ActionBarPainter _painter = null!;

    private static bool WalksWithLeftClick =>
        !MobilePlatform.IsActive && GameSettings.LeftClickAction == LeftClickAction.Move;

    public ActionSlot AttackSlot => _slots[0];
    public IReadOnlyList<ActionSlot> SkillSlots => _slots.GetRange(1, SkillLoadout.SlotCount);
    public IReadOnlyList<ActionSlot> PotionSlots => _slots.GetRange(1 + SkillLoadout.SlotCount, PotionBelt.SlotCount);
    public ActionSlot DashSlot => _slots[1 + SkillLoadout.SlotCount + PotionBelt.SlotCount];

    public void Initialize(Player player, GameCatalog catalog, SkillTooltip tooltip)
    {
        _player = player;
        _catalog = catalog;
        _tooltip = tooltip;
        _describer = new SkillDescriber(catalog, player.Character);
        AddLeftClickSlot();
        for (var slotIndex = 0; slotIndex < SkillLoadout.SlotCount; slotIndex++)
        {
            AddSkillSlot(slotIndex);
        }

        for (var slotIndex = 0; slotIndex < PotionBelt.SlotCount; slotIndex++)
        {
            AddPotionSlot(slotIndex);
        }

        AddSlot(Localize("Espaço"), () => new ActionSlotState(DashIconPath, _player.DashCooldown.RemainingRatio, true, ""));
        AddSlot("T", () => new ActionSlotState(PortalIconPath, 0f, !_player.IsInTown, ""));
        _painter = new ActionBarPainter(_slots);
        _smoothIconLayer.Initialize(_painter.PaintSmoothIcons);
        _overlayLayer.Initialize(_painter.PaintOverlays);
        AddChild(_smoothIconLayer);
        AddChild(_overlayLayer);
    }

    public override void _Process(double delta)
    {
        var hasChanged = false;
        foreach (var slot in _slots)
        {
            hasChanged |= slot.RefreshState();
        }

        if (!hasChanged)
        {
            return;
        }

        RedrawLayers();
    }

    public override void _Draw()
    {
        _painter?.PaintBackgroundsAndPixelIcons(this);
    }

    private void RedrawLayers()
    {
        QueueRedraw();
        _smoothIconLayer.QueueRedraw();
        _overlayLayer.QueueRedraw();
    }

    private void AddLeftClickSlot()
    {
        AddSlot(Localize("Esq."), ReadLeftClickState, DescribeLeftClick, usesSmoothIcon: true);
        var slot = _slots[^1];
        slot.EnableClicks();
        slot.Clicked += () => ToggleLeftClickMenu(slot);
        _leftClickMenu.Initialize(slot);
        AddChild(_leftClickMenu);
    }

    private void ToggleLeftClickMenu(ActionSlot slot)
    {
        _leftClickMenu.Toggle(GD.Load<Texture2D>(FindAttackIconPath()), GD.Load<Texture2D>(WalkIconPath));
        _tooltip.Release(slot);
    }

    private string DescribeLeftClick()
    {
        var description = WalksWithLeftClick
            ? Localize("Andar\nSegure para andar na direção do mouse. Shift + botão esquerdo ataca parado.")
            : _describer.DescribeAttack();
        return description + Localize("\n[color=#b3a796]Clique: escolher entre atacar e andar.[/color]");
    }

    private void AddSkillSlot(int slotIndex)
    {
        AddSlot(
            SkillInput.KeyNames[slotIndex],
            () => ReadSkillState(slotIndex),
            () => DescribeSkillSlot(slotIndex),
            usesSmoothIcon: true);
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
            return Localize("Espaço de poção vazio\n[color=#b3a796]Escolha as poções no inventário (I).[/color]");
        }

        var rules = belt.Rules;
        var remainingSeconds = belt.GetRemainingSeconds(potion);
        var activeLine = remainingSeconds > 0f ? Localize($"\nAtiva: {remainingSeconds:0.0} s") : "";
        return Localize($"[color=#{potion.ColorHex}]{potion.Name}[/color]\n"
            + $"{EffectPotionTexts.DescribeEffect(potion)} por {potion.Duration:0} s\n"
            + $"Cargas: {belt.CountCharges(potion)}/{rules.MaximumCharges} ({belt.CountUses(potion)} usos)")
            + activeLine
            + $"\n[color=#b3a796]{EffectPotionTexts.DescribeCharging(rules)}[/color]";
    }

    private void AddSlot(
        string keyName,
        Func<ActionSlotState> readState,
        Func<string>? describe = null,
        bool usesSmoothIcon = false)
    {
        var slot = new ActionSlot();
        slot.Initialize(keyName, readState, usesSmoothIcon);
        slot.ItemRectChanged += RedrawLayers;
        AddChild(slot);
        _slots.Add(slot);
        if (describe is null)
        {
            return;
        }

        slot.PointerEntered += () => _tooltip.Track(slot, describe);
        slot.PointerLeft += () => _tooltip.Release(slot);
    }

    private string DescribeSkillSlot(int slotIndex)
    {
        return _player.Character.Skills.FindInSlot(slotIndex) is { } profile
            ? _describer.DescribeSkill(profile.Skill)
            : EmptySlotDescription;
    }

    private ActionSlotState ReadLeftClickState()
    {
        var iconPath = WalksWithLeftClick ? WalkIconPath : FindAttackIconPath();
        return new ActionSlotState(iconPath, 0f, true, "");
    }

    private string FindAttackIconPath() => _player.Character.EquippedWeapon?.IconPath ?? UnarmedIconPath;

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

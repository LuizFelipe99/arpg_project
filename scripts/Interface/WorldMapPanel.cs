using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using ArpgBase.Items;
using ArpgBase.Players;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class WorldMapPanel : PanelContainer
{
    private static string TravelHint => Localize("Clique em uma área descoberta para viajar.");
    private static string ViewOnlyHint => Localize("Chegue perto de um waypoint para viajar pelo mapa.");
    private static string ZoneTravelHint => Localize("Clique para viajar.");
    private static string ZoneViewOnlyHint => Localize("Vá a um waypoint para viajar.");

    private static readonly Color LockedDifficultyColor = InterfacePalette.Muted;

    [Export] private WorldMapView _mapView = null!;
    [Export] private Label _detailsLabel = null!;
    [Export] private Button _closeButton = null!;
    [Export] private HBoxContainer _actRow = null!;
    [Export] private HBoxContainer _difficultyRow = null!;

    private readonly Dictionary<DifficultyDefinition, Button> _difficultyButtons = [];

    private GameCatalog _catalog = null!;
    private WorldProgress _progress = null!;
    private Character _character = null!;

    public event Action<ZoneDefinition>? DestinationSelected;
    public event Action<DifficultyDefinition>? DifficultySelected;

    public bool IsTravelAllowed { get; set; }

    public ObjectiveMarker? Objective
    {
        set => _mapView.Objective = value;
    }

    public void Initialize(Character character, GameCatalog catalog)
    {
        _catalog = catalog;
        _progress = character.World;
        _character = character;
        _mapView.Initialize(character, catalog);
        _mapView.ZoneClicked += SelectZone;
        _closeButton.Pressed += () => Visible = false;
        VisibilityChanged += FocusOnCurrentAct;
        foreach (var difficulty in catalog.Difficulties)
        {
            AddDifficultyButton(difficulty);
        }

        foreach (var act in catalog.Zones.GroupBy(zone => zone.Act))
        {
            var actButton = new Button
            {
                Text = Localize($"Ato {act.Key}"),
                FocusMode = FocusModeEnum.None,
                CustomMinimumSize = new Vector2(90f, 0f)
            };
            actButton.Pressed += () => _mapView.FocusOn(act.ToList());
            _actRow.AddChild(actButton);
        }
    }

    public void ShowZone(ZoneDefinition currentZone)
    {
        _mapView.CurrentZone = currentZone;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        RefreshDifficultyButtons();
        _detailsLabel.Text = _mapView.HoveredZone is { } hoveredZone
            ? DescribeZone(hoveredZone, _mapView.GetState(hoveredZone))
            : DescribeHoveredDifficulty() ?? (IsTravelAllowed ? TravelHint : ViewOnlyHint);
    }

    private void AddDifficultyButton(DifficultyDefinition difficulty)
    {
        var difficultyButton = new Button
        {
            Text = difficulty.Name,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(96f, 0f)
        };
        difficultyButton.Pressed += () => DifficultySelected?.Invoke(difficulty);
        _difficultyButtons[difficulty] = difficultyButton;
        _difficultyRow.AddChild(difficultyButton);
    }

    private void RefreshDifficultyButtons()
    {
        foreach (var (difficulty, button) in _difficultyButtons)
        {
            var isCurrent = difficulty == _progress.Difficulty;
            button.Disabled = isCurrent || !IsTravelAllowed || !_progress.HasUnlocked(difficulty);
            button.AddThemeColorOverride("font_color", Color.FromHtml(difficulty.ColorHex));
            button.AddThemeColorOverride(
                "font_disabled_color", isCurrent ? Color.FromHtml(difficulty.ColorHex) : LockedDifficultyColor);
        }
    }

    private string? DescribeHoveredDifficulty()
    {
        var hoveredDifficulty = _difficultyButtons
            .FirstOrDefault(entry => entry.Value.GetGlobalRect().HasPoint(GetGlobalMousePosition()))
            .Key;
        if (hoveredDifficulty is null)
        {
            return null;
        }

        if (hoveredDifficulty == _progress.Difficulty)
        {
            return Localize($"Você está na dificuldade {hoveredDifficulty.Name}.");
        }

        if (!_progress.HasUnlocked(hoveredDifficulty))
        {
            var lairGuardian = _catalog.GetEnemy(_catalog.FinalLair.Enemies[0].EnemyId);
            return Localize($"Derrote {lairGuardian.Name} na dificuldade {_progress.FindPrevious(hoveredDifficulty)!.Name}.");
        }

        var summary = Localize($"Inimigos a partir do nível {hoveredDifficulty.LevelBonus + 1}. O progresso é separado.");
        return IsTravelAllowed ? summary : Localize($"{summary} Vá a um waypoint para trocar.");
    }

    private void FocusOnCurrentAct()
    {
        if (!Visible || _mapView.CurrentZone is not { } currentZone)
        {
            return;
        }

        _mapView.FocusOn(_catalog.Zones.Where(zone => zone.Act == currentZone.Act).ToList());
    }

    private void SelectZone(ZoneDefinition zone)
    {
        if (!IsTravelAllowed || _mapView.GetState(zone) != MapZoneState.Available)
        {
            return;
        }

        DestinationSelected?.Invoke(zone);
    }

    private string DescribeZone(ZoneDefinition zone, MapZoneState state)
    {
        return state switch
        {
            MapZoneState.Hidden => Localize("Área desconhecida. Ache a saída da área anterior para chegar até aqui."),
            MapZoneState.Current => Localize($"{zone.Name}: você está aqui.") + DescribeExperienceGap(zone),
            MapZoneState.BossLair => Localize($"{zone.Name}: covil do chefe do Ato {zone.Act}. Só se chega a pé.")
                + DescribeBossUniques(zone)
                + DescribeBossHeroics(zone)
                + DescribeBossBuilds(zone),
            _ => $"{DescribeAvailableZone(zone)} {(IsTravelAllowed ? ZoneTravelHint : ZoneViewOnlyHint)}"
        };
    }

    private string DescribeBossUniques(ZoneDefinition zone)
    {
        var uniques = zone.Enemies.SelectMany(enemy => _catalog.FindBossUniques(enemy.EnemyId)).ToList();
        return uniques.Count == 0 ? string.Empty : Localize($" Únicos: {DescribeDiscoveries(uniques)}.");
    }

    private string DescribeBossHeroics(ZoneDefinition zone)
    {
        var heroics = zone.Enemies.SelectMany(enemy => _catalog.FindBossHeroics(enemy.EnemyId)).ToList();
        return heroics.Count == 0
            ? string.Empty
            : Localize($" Heroicos (a partir do Pesadelo): {DescribeDiscoveries(heroics)}.");
    }

    private string DescribeDiscoveries(IReadOnlyList<ItemDefinition> definitions)
    {
        var foundNames = definitions
            .Where(definition => _character.FoundUniqueIds.Contains(definition.Id))
            .Select(definition => definition.Name)
            .ToList();
        var missingCount = definitions.Count - foundNames.Count;
        return string.Join(", ", missingCount == 0 ? foundNames : foundNames.Append(Localize($"{missingCount} por descobrir")));
    }

    private string DescribeBossBuilds(ZoneDefinition zone)
    {
        var buildNames = zone.Enemies
            .SelectMany(enemy => _catalog.FindBossBuilds(enemy.EnemyId))
            .Select(build => build.Name)
            .ToList();
        return buildNames.Count == 0 ? string.Empty : Localize($" Itens de build: {string.Join(", ", buildNames)}.");
    }

    private string DescribeAvailableZone(ZoneDefinition zone)
    {
        if (zone.IsTown)
        {
            return Localize($"{zone.Name}: cidade do Ato {zone.Act}.");
        }

        var enemyNames = zone.Enemies.Select(enemy => _catalog.GetEnemy(enemy.EnemyId).Name);
        return Localize($"{zone.Name}: nível {_progress.Difficulty.GetLevel(zone)} ({string.Join(", ", enemyNames)}).")
            + DescribeExperienceGap(zone)
            + DescribeSpecialty(zone)
            + DescribeMechanics(zone)
            + DescribeBossUniques(zone)
            + DescribeBossBuilds(zone);
    }

    private string DescribeExperienceGap(ZoneDefinition zone)
    {
        var ratio = _catalog.ExperienceGap.CalculateRatio(_character.Level, _progress.Difficulty.GetLevel(zone));
        return zone.IsTown || _character.IsAtMaximumLevel || ratio >= 1f
            ? string.Empty
            : Localize($" XP reduzido: {ratio:P0}.");
    }

    private string DescribeMechanics(ZoneDefinition zone)
    {
        var mechanicNames = _progress.FindActiveMechanics(zone, _progress.Difficulty)
            .Select(mechanic => mechanic.Name)
            .ToList();
        return mechanicNames.Count == 0 ? string.Empty : Localize($" Mecânica: {string.Join(", ", mechanicNames)}.");
    }

    private static string DescribeSpecialty(ZoneDefinition zone)
    {
        if (zone.Specialty is not { } specialty)
        {
            return string.Empty;
        }

        var slotNames = specialty.Slots.Select(SlotNames.DescribePlural);
        return Localize($" Cai mais: {string.Join(Localize(" e "), slotNames)}.");
    }
}

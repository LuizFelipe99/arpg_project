using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class GemPicker : VBoxContainer
{
    private const int ColumnCount = 5;
    private const int GemSeparation = 5;
    private static string EmptyText => Localize("Você ainda não tem gemas. Elas caem de monstros, mais de elites e chefes.");

    private static readonly Vector2 GemSize = new(44f, 44f);

    private readonly List<GemButton> _gemButtons = [];
    private readonly Label _emptyLabel = WorkbenchStyle.CreateWrappedLabel(12, WorkbenchStyle.MutedColor, EmptyText);

    public void Initialize(IEnumerable<GemDefinition> gems, Action<GemDefinition> choose)
    {
        var grid = new GridContainer { Columns = ColumnCount, MouseFilter = MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", GemSeparation);
        grid.AddThemeConstantOverride("v_separation", GemSeparation);
        foreach (var gem in gems)
        {
            var gemButton = new GemButton();
            gemButton.Initialize(gem, GemSize, choose);
            _gemButtons.Add(gemButton);
            grid.AddChild(gemButton);
        }

        SizeFlagsVertical = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 6);
        AddChild(WorkbenchStyle.CreateTitle(Localize("Engastar uma gema")));
        AddChild(_emptyLabel);
        AddChild(WorkbenchStyle.CreateScroll(grid));
    }

    public void Display(Func<string, int> countGems, GemDefinition? chosenGem)
    {
        var ownsAnyGem = false;
        foreach (var gemButton in _gemButtons)
        {
            var count = countGems(gemButton.Gem.Id);
            ownsAnyGem |= count > 0;
            gemButton.Visible = count > 0;
            gemButton.Display(count, gemButton.Gem == chosenGem);
        }

        _emptyLabel.Visible = !ownsAnyGem;
    }
}

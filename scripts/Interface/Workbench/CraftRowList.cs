using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public partial class CraftRowList : VBoxContainer
{
    private const int RowSeparation = 4;

    private readonly List<CraftRow> _rows = [];

    public event Action<StatType>? StatChosen;

    public CraftRowList()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", RowSeparation);
    }

    public void Display(IReadOnlyList<CraftRowContent> contents)
    {
        while (_rows.Count < contents.Count)
        {
            AddRow();
        }

        for (var rowIndex = 0; rowIndex < _rows.Count; rowIndex++)
        {
            var hasContent = rowIndex < contents.Count;
            _rows[rowIndex].Visible = hasContent;
            if (hasContent)
            {
                _rows[rowIndex].Display(contents[rowIndex]);
            }
        }
    }

    private void AddRow()
    {
        var row = new CraftRow();
        row.Initialize();
        row.Chosen += stat => StatChosen?.Invoke(stat);
        _rows.Add(row);
        AddChild(row);
    }
}

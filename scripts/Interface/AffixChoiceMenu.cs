using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface;

public partial class AffixChoiceMenu : PopupMenu
{
    private readonly List<StatType> _stats = [];

    private Action<StatType>? _choose;

    public override void _Ready()
    {
        IndexPressed += Choose;
    }

    public void Offer(Control anchor, IReadOnlyList<StatRoll> affixes, Action<StatType> choose)
    {
        Clear();
        _stats.Clear();
        _choose = choose;
        foreach (var affix in affixes)
        {
            _stats.Add(affix.Stat);
            AddItem(StatFormatter.Describe(affix));
        }

        ResetSize();
        Position = (Vector2I)(anchor.GetGlobalTransform() * (Vector2.Down * anchor.Size.Y));
        Popup();
    }

    private void Choose(long index)
    {
        if (index < 0 || index >= _stats.Count)
        {
            return;
        }

        _choose?.Invoke(_stats[(int)index]);
    }
}

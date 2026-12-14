using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class GlacialGazeHazard : IHazard
{
    private readonly HashSet<Vector2I> _exposedCells = [];
    private readonly HashSet<Vector2I> _shelteredCells = [];
    private readonly Vector2 _origin;
    private readonly float _delay;
    private readonly float _damage;
    private float _remainingSeconds;

    public GlacialGazeHazard(ZoneLayout layout, Vector2 origin, float delay, float damage)
    {
        _origin = origin;
        _delay = delay;
        _damage = damage;
        _remainingSeconds = delay;
        foreach (var cell in ZoneLayout.EnumerateCells(new Rect2I(0, 0, layout.Width, layout.Height)))
        {
            if (!layout.IsWalkable(cell))
            {
                continue;
            }

            var isExposed = layout.HasClearPath(origin, ZoneLayout.ToPosition(cell), 0f);
            (isExposed ? _exposedCells : _shelteredCells).Add(cell);
        }
    }

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _remainingSeconds -= elapsedSeconds;
        if (_remainingSeconds > 0f)
        {
            return false;
        }

        field.Effects.ShowExplosion(
            _origin, field.Layout.Bounds.Size.X / 2f, ElementPalette.FromColor(HazardField.SafeColor), true);
        field.HitPlayers(_damage, 0f, player => !_shelteredCells.Contains(ZoneLayout.ToCell(player.GlobalPosition)));
        return true;
    }

    public void Draw(HazardField field)
    {
        var progress = 1f - _remainingSeconds / _delay;
        DrawCells(field, _exposedCells, new Color(HazardField.WarningColor, 0.1f + 0.26f * progress));
        DrawCells(field, _shelteredCells, new Color(HazardField.SafeColor, 0.42f));
    }

    private static void DrawCells(HazardField field, IEnumerable<Vector2I> cells, Color color)
    {
        foreach (var cell in cells)
        {
            field.DrawRect(new Rect2(cell * ZoneLayout.CellSize, Vector2.One * ZoneLayout.CellSize), color);
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.GlacialGaze, [_origin], _delay, _damage);
}

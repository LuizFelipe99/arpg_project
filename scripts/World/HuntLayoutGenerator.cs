using Godot;

namespace ArpgBase.World;

public sealed class HuntLayoutGenerator(ZoneDefinition definition, Random random)
{
    private const int BorderThickness = 3;
    private const int MinimumRoomWidth = 10;
    private const int MaximumRoomWidth = 17;
    private const int MinimumRoomHeight = 8;
    private const int MaximumRoomHeight = 13;
    private const int RoomSpacing = 3;
    private const int RoomPlacementAttempts = 600;
    private const int MinimumRoomCount = 4;
    private const int CorridorRadius = 1;
    private const int ExtraCorridorCount = 2;
    private const int TorchesPerRoom = 2;
    private const int MinimumTorchSpacing = 5;

    private readonly ZoneLayout _layout = new(definition.Width, definition.Height);
    private readonly List<Rect2I> _rooms = [];

    public static ZoneLayout Generate(ZoneDefinition definition, Random random)
    {
        while (true)
        {
            var generator = new HuntLayoutGenerator(definition, random);
            generator.PlaceRooms();
            if (generator._rooms.Count >= MinimumRoomCount)
            {
                return generator.CompleteLayout();
            }
        }
    }

    private ZoneLayout CompleteLayout()
    {
        ConnectRooms();
        RoughenEdges();
        PlaceObstacles();
        AssignLandmarks();
        PlaceTorches();
        return _layout;
    }

    private void PlaceRooms()
    {
        for (var attempt = 0; attempt < RoomPlacementAttempts && _rooms.Count < definition.RoomCount; attempt++)
        {
            var size = new Vector2I(
                random.Next(MinimumRoomWidth, MaximumRoomWidth + 1),
                random.Next(MinimumRoomHeight, MaximumRoomHeight + 1));
            var position = new Vector2I(
                random.Next(BorderThickness, definition.Width - size.X - BorderThickness),
                random.Next(BorderThickness, definition.Height - size.Y - BorderThickness));
            var candidateRoom = new Rect2I(position, size);
            if (_rooms.Any(room => room.Grow(RoomSpacing).Intersects(candidateRoom)))
            {
                continue;
            }

            _rooms.Add(candidateRoom);
            _layout.Carve(candidateRoom);
        }
    }

    private void ConnectRooms()
    {
        var connectedRooms = new List<Rect2I> { _rooms[0] };
        var pendingRooms = _rooms.Skip(1).ToList();
        while (pendingRooms.Count > 0)
        {
            var (origin, destination) = connectedRooms
                .SelectMany(connected => pendingRooms.Select(pending => (connected, pending)))
                .MinBy(pair => GetCenter(pair.connected).DistanceSquaredTo(GetCenter(pair.pending)));
            CarveCorridor(GetCenter(origin), GetCenter(destination));
            connectedRooms.Add(destination);
            pendingRooms.Remove(destination);
        }

        for (var corridorIndex = 0; corridorIndex < ExtraCorridorCount; corridorIndex++)
        {
            var origin = _rooms[random.Next(_rooms.Count)];
            var destination = _rooms
                .Where(room => room != origin)
                .OrderBy(room => GetCenter(room).DistanceSquaredTo(GetCenter(origin)))
                .ElementAt(1);
            CarveCorridor(GetCenter(origin), GetCenter(destination));
        }
    }

    private void CarveCorridor(Vector2I origin, Vector2I destination)
    {
        var isHorizontalFirst = random.Next(2) == 0;
        var corner = isHorizontalFirst
            ? new Vector2I(destination.X, origin.Y)
            : new Vector2I(origin.X, destination.Y);
        CarveStraightCorridor(origin, corner);
        CarveStraightCorridor(corner, destination);
    }

    private void CarveStraightCorridor(Vector2I origin, Vector2I destination)
    {
        var start = origin.Min(destination);
        var end = origin.Max(destination);
        _layout.Carve(new Rect2I(start, end - start + Vector2I.One).Grow(CorridorRadius));
    }

    private void RoughenEdges()
    {
        var interior = new Rect2I(0, 0, _layout.Width, _layout.Height).Grow(-BorderThickness + 1);
        var carvedCells = ZoneLayout.EnumerateCells(interior)
            .Where(cell => !_layout.IsWalkable(cell) && IsBesideFloor(cell))
            .Where(_ => random.NextSingle() < definition.Roughness)
            .ToList();
        foreach (var cell in carvedCells)
        {
            _layout.SetWalkable(cell, true);
        }
    }

    private bool IsBesideFloor(Vector2I cell)
    {
        return _layout.IsWalkable(cell + Vector2I.Up)
            || _layout.IsWalkable(cell + Vector2I.Down)
            || _layout.IsWalkable(cell + Vector2I.Left)
            || _layout.IsWalkable(cell + Vector2I.Right);
    }

    private void PlaceObstacles()
    {
        foreach (var room in _rooms)
        {
            Vector2I[] obstacleCells =
            [
                room.Position + new Vector2I(2, 2),
                new(room.End.X - 3, room.Position.Y + 2),
                new(room.Position.X + 2, room.End.Y - 3),
                room.End - new Vector2I(3, 3)
            ];
            foreach (var obstacleCell in obstacleCells.Where(_ => random.Next(2) == 0))
            {
                _layout.SetWalkable(obstacleCell, false);
            }
        }
    }

    private void AssignLandmarks()
    {
        var entryRoom = _rooms[random.Next(_rooms.Count)];
        var entryCell = GetCenter(entryRoom);
        var flowField = new FlowField(_layout);
        flowField.Rebuild([entryCell], _layout.Width * _layout.Height);

        var roomsByDistance = _rooms.OrderBy(room => flowField.GetDistance(GetCenter(room))).ToList();
        var waypointRoom = roomsByDistance[1];
        var exitRoom = roomsByDistance[^1];
        _layout.EntryCell = entryCell;
        _layout.WaypointCell = GetCenter(waypointRoom);
        _layout.ExitCell = GetCenter(exitRoom);
        PlacePacks(_rooms.Where(room => room != entryRoom && room != waypointRoom).ToList());
    }

    private void PlacePacks(IReadOnlyList<Rect2I> packRooms)
    {
        for (var packIndex = 0; packIndex < definition.PackCount; packIndex++)
        {
            var room = packRooms[packIndex % packRooms.Count].Grow(-2);
            _layout.PackCells.Add(new Vector2I(
                random.Next(room.Position.X, room.End.X),
                random.Next(room.Position.Y, room.End.Y)));
        }
    }

    private void PlaceTorches()
    {
        foreach (var room in _rooms)
        {
            var wallCells = ZoneLayout.EnumerateCells(room.Grow(1))
                .Where(cell => cell.Y <= room.Position.Y && _layout.IsWallFront(cell))
                .OrderBy(_ => random.Next())
                .ToList();
            var roomTorches = new List<Vector2I>();
            foreach (var wallCell in wallCells)
            {
                var isCrowded = roomTorches.Any(torch => Math.Abs(torch.X - wallCell.X) < MinimumTorchSpacing);
                if (isCrowded || roomTorches.Count == TorchesPerRoom)
                {
                    continue;
                }

                roomTorches.Add(wallCell);
            }

            _layout.TorchCells.AddRange(roomTorches);
        }
    }

    private static Vector2I GetCenter(Rect2I room) => room.Position + room.Size / 2;
}

using ArpgBase.Combat;
using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Online;

public sealed class HordeSnapshotFilter
{
    private const float NoticeableMovement = 0.5f;
    private const float NearbyDistance = 1300f;
    private const int SnapshotsPerDistantUpdate = 4;
    private const int SnapshotsPerRefresh = 20;

    private readonly Dictionary<int, Dictionary<int, SentState>> _sentStatesByMember = [];
    private int _snapshotIndex;

    public void BeginSnapshot()
    {
        _snapshotIndex++;
    }

    public void Forget(int memberId)
    {
        _sentStatesByMember.Remove(memberId);
    }

    public List<Enemy> SelectFor(int memberId, Vector2 memberPosition, IReadOnlyList<Enemy> awakeEnemies)
    {
        var sentStates = FindSentStates(memberId);
        var selectedEnemies = new List<Enemy>();
        foreach (var enemy in awakeEnemies)
        {
            var state = new SentState(enemy.GlobalPosition, enemy.Health, enemy.AttackCount, enemy.Status.Mask);
            if (!ShouldSend(enemy.NetworkId, state, sentStates, memberPosition))
            {
                continue;
            }

            sentStates[enemy.NetworkId] = state;
            selectedEnemies.Add(enemy);
        }

        return selectedEnemies;
    }

    private Dictionary<int, SentState> FindSentStates(int memberId)
    {
        if (_sentStatesByMember.TryGetValue(memberId, out var sentStates))
        {
            return sentStates;
        }

        return _sentStatesByMember[memberId] = [];
    }

    private bool ShouldSend(
        int networkId, SentState state, Dictionary<int, SentState> sentStates, Vector2 memberPosition)
    {
        if (!sentStates.TryGetValue(networkId, out var sentState) || IsTurn(networkId, SnapshotsPerRefresh))
        {
            return true;
        }

        if (!state.DiffersFrom(sentState))
        {
            return false;
        }

        return state.Position.DistanceTo(memberPosition) <= NearbyDistance
            || IsTurn(networkId, SnapshotsPerDistantUpdate);
    }

    private bool IsTurn(int networkId, int interval) => (_snapshotIndex + networkId) % interval == 0;

    private readonly record struct SentState(Vector2 Position, float Health, int AttackCount, StatusMask Statuses)
    {
        public bool DiffersFrom(SentState other)
        {
            return AttackCount != other.AttackCount
                || Statuses != other.Statuses
                || !Health.Equals(other.Health)
                || Position.DistanceTo(other.Position) > NoticeableMovement;
        }
    }
}

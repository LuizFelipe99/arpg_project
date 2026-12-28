using ArpgBase.Combat;
using ArpgBase.Combat.Spells;
using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Online;

public partial class MinionChannel : Node
{
    private const double ShareIntervalSeconds = 0.5d;
    private const int MaximumSharedMinions = 60;

    private GameRoom _room = null!;
    private Player _player = null!;
    private GameCatalog _catalog = null!;
    private CombatDirector _combatDirector = null!;
    private Func<int, Player?> _findEcho = null!;
    private double _shareCountdown;
    private bool _hadMinions;

    private int SenderId => Multiplayer.GetRemoteSenderId();

    public void Initialize(
        GameRoom room, Player player, GameCatalog catalog, CombatDirector combatDirector, Func<int, Player?> findEcho)
    {
        _room = room;
        _player = player;
        _catalog = catalog;
        _combatDirector = combatDirector;
        _findEcho = findEcho;
    }

    public void Watch(int memberId, Player echo)
    {
        echo.Minions.MinionSlain += key => ReportSlain(memberId, key, echo.Minions.Generation);
    }

    public override void _PhysicsProcess(double delta)
    {
        _shareCountdown -= delta;
        if (_shareCountdown > 0d || _player.Minions.Skill is not { } skill)
        {
            return;
        }

        _shareCountdown = ShareIntervalSeconds;
        var standingKeys = _player.Minions.Standing.Select(minion => minion.Key.ToString()).ToArray();
        var hasNews = standingKeys.Length > 0 || _hadMinions;
        _hadMinions = standingKeys.Length > 0;
        if (!hasNews)
        {
            return;
        }

        foreach (var memberId in _room.Presence.NearbyPlayers.Keys)
        {
            RpcId(memberId, MethodName.ReceiveMinions, skill.Id, _player.Minions.Generation, standingKeys);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveMinions(string skillId, int generation, string[] standingKeys)
    {
        if (standingKeys.Length > MaximumSharedMinions || _findEcho(SenderId) is not { } echo)
        {
            return;
        }

        if (_catalog.FindSkill(skillId) is not { Kind: SkillKind.Summon } skill || !echo.Character.Skills.IsLearned(skillId))
        {
            return;
        }

        var keys = standingKeys.Select(MinionKey.Parse).OfType<MinionKey>().ToHashSet();
        _combatDirector.ReconcileMinions(echo, skill, generation, keys);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void ReceiveSlain(string keyText, int generation)
    {
        if (!_room.Presence.NearbyPlayers.ContainsKey(SenderId) || MinionKey.Parse(keyText) is not { } key)
        {
            return;
        }

        _player.Minions.Slay(key, generation);
    }

    private void ReportSlain(int memberId, MinionKey key, int generation)
    {
        if (!_room.Presence.NearbyPlayers.ContainsKey(memberId))
        {
            return;
        }

        RpcId(memberId, MethodName.ReceiveSlain, key.ToString(), generation);
    }
}

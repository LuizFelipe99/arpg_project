using ArpgBase.Players;

namespace ArpgBase.Enemies;

public interface IDecoy : IEnemyTarget
{
    Player Summoner { get; }
}

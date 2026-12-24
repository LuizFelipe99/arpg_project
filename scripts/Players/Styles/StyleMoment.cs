namespace ArpgBase.Players.Styles;

public readonly record struct StyleMoment(float ElapsedSeconds, bool IsMoving);

public readonly record struct StyleSurroundings(int NearbyEnemyCount, int MinionCount);

public readonly record struct StrikeTarget(object Identity, float Distance, float Toughness);

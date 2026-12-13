namespace ArpgBase.Players;

public sealed class AttributeAllocation
{
    public const int PointsPerLevel = 4;

    private readonly CharacterClass _characterClass;
    private readonly Dictionary<CharacterAttribute, int> _investedPoints;

    public AttributeAllocation(
        CharacterClass characterClass,
        IReadOnlyDictionary<CharacterAttribute, int> investedPoints,
        int level)
    {
        _characterClass = characterClass;
        _investedPoints = [];
        Load(investedPoints, level);
    }

    public void Load(IReadOnlyDictionary<CharacterAttribute, int> investedPoints, int level)
    {
        _investedPoints.Clear();
        foreach (var (attribute, points) in investedPoints)
        {
            _investedPoints[attribute] = points;
        }

        if (_investedPoints.Values.Sum() > PointsPerLevel * level)
        {
            _investedPoints.Clear();
        }
    }

    public IReadOnlyDictionary<CharacterAttribute, int> InvestedPoints => _investedPoints;

    public int GetValue(CharacterAttribute attribute)
    {
        return _characterClass.StartingAttributes.GetValueOrDefault(attribute)
            + _investedPoints.GetValueOrDefault(attribute);
    }

    public int CountAvailablePoints(int level)
    {
        return Math.Max(0, PointsPerLevel * level - _investedPoints.Values.Sum());
    }

    public bool TryInvest(CharacterAttribute attribute, int requestedPoints, int level)
    {
        var grantedPoints = Math.Min(requestedPoints, CountAvailablePoints(level));
        if (grantedPoints <= 0)
        {
            return false;
        }

        _investedPoints[attribute] = _investedPoints.GetValueOrDefault(attribute) + grantedPoints;
        return true;
    }

    public void Reset()
    {
        _investedPoints.Clear();
    }
}

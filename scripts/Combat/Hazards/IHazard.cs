namespace ArpgBase.Combat.Hazards;

public interface IHazard
{
    bool Advance(HazardField field, float elapsedSeconds);

    void Draw(HazardField field);

    HazardMessage Describe();
}

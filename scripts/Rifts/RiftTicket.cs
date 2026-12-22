namespace ArpgBase.Rifts;

public enum RiftFightMode
{
    Normal,
    Torment,
    Final
}

public sealed record RiftTicket(int Level, int Act, RiftFightMode Mode = RiftFightMode.Normal)
{
    public bool IsTormented => Mode is RiftFightMode.Torment or RiftFightMode.Final;
}

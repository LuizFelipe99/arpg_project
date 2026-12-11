namespace ArpgBase.Items;

public sealed record StatBounds(float Minimum, float Maximum)
{
    public bool HasSpread => Maximum > Minimum;

    public float MeasureQuality(float value)
    {
        if (!HasSpread)
        {
            return 1f;
        }

        return Math.Clamp((value - Minimum) / (Maximum - Minimum), 0f, 1f);
    }

    public bool IsMaximum(float value) => value >= Maximum;
}

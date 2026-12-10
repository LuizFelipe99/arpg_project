namespace ArpgBase.Core;

public static class RandomExtensions
{
    public static TOption PickWeighted<TOption>(
        this Random random,
        IReadOnlyList<TOption> options,
        Func<TOption, float> getWeight)
    {
        var remainingWeight = random.NextSingle() * options.Sum(getWeight);
        foreach (var option in options)
        {
            remainingWeight -= getWeight(option);
            if (remainingWeight <= 0f)
            {
                return option;
            }
        }

        return options[^1];
    }
}

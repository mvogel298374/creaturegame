using creaturegame.Combat;

namespace creaturegame.Generations;

public static class WeightedPick
{
    public static T From<T>(IReadOnlyList<T> options, Func<T, int> weight, IRandomSource rng)
    {
        int roll = rng.Next(options.Sum(weight));
        foreach (var option in options)
            if ((roll -= weight(option)) < 0)
                return option;
        return options[^1];
    }
}

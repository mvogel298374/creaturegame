namespace creaturegame.Web.Battle;

/// <summary>The generation's money in run gold; prices and prizes share one scale (<c>ENCOUNTER_DESIGN.md</c> §5.1, §5.2).</summary>
internal static class RunMoney
{
    private const double Divisor = 35.0;

    public static int ToGold(int money, double factor = 1.0) =>
        Math.Max(1, (int)Math.Round(money / Divisor * factor));
}

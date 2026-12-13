using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;

namespace creaturegame.Tests.TestSupport;

/// <summary>Sets up a creature's stages within Gen 1's limit.</summary>
public static class StatStagesExtensions
{
    public static int Raise(this StatStages stages, StageStat stat, int delta) =>
        stages.Raise(stat, delta, Gen1BattleRules.Instance.MaxStatStage);

    public static void RaiseAttack(this StatStages stages, int delta) =>
        stages.Raise(StageStat.Attack, delta);

    public static void RaiseDefense(this StatStages stages, int delta) =>
        stages.Raise(StageStat.Defense, delta);

    public static void RaiseSpecial(this StatStages stages, int delta) =>
        stages.Raise(StageStat.Special, delta);

    public static void RaiseSpeed(this StatStages stages, int delta) =>
        stages.Raise(StageStat.Speed, delta);

    public static void RaiseAccuracy(this StatStages stages, int delta) =>
        stages.Raise(StageStat.Accuracy, delta);

    public static void RaiseEvasion(this StatStages stages, int delta) =>
        stages.Raise(StageStat.Evasion, delta);
}

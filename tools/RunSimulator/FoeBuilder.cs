using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Generations;
using creaturegame.Web.Battle;
using Microsoft.EntityFrameworkCore;

namespace RunSimulator;

/// <summary>Builds a foe of a named species, where the game's factory only picks one by base stats.</summary>
internal sealed class FoeBuilder(IReadOnlyList<PokemonLearnset> learnsets)
{
    private const int TrainerAttackDv = 9;
    private const int TrainerOtherDv = 8;

    public static async Task<FoeBuilder> CreateAsync()
    {
        var ids = Road
            .Legs.Select(l => l.Leader.SpeciesId)
            .Concat(LegOne.Spots.SelectMany(s => s.Everyone))
            .ToHashSet();
        int generation = (int)Gen1Profile.Instance.Generation;
        await using var ctx = new PokemonDbContext();
        return new FoeBuilder(
            await ctx
                .Learnsets.AsNoTracking()
                .Where(l => ids.Contains(l.SpeciesId) && l.Generation == generation)
                .ToListAsync()
        );
    }

    /// <summary>The Leader's strongest Pokémon: last four level-up moves, the signature move in slot three.</summary>
    public Creature Leader(Leader leader, RunSetup setup, IRandomSource rng)
    {
        var creature = Blank(leader.SpeciesId, leader.Level, setup, rng, out var species);
        creature.DvAttack = TrainerAttackDv;
        creature.DvHP = creature.DvDefense = creature.DvSpecial = creature.DvSpeed = TrainerOtherDv;
        creature.InitializeFromSpecies(species);
        creature.Experience = creature.CalculateExperienceForLevel(leader.Level);

        var moves = Moves(species, leader.Level, MoveSelectionStrategy.CanonicalLatest, setup, rng);
        var signature = setup.AllMoves.First(m => m.Id == leader.SignatureMoveId);
        if (moves.Count > 2)
            moves[2] = signature;
        else
            moves.Add(signature);
        foreach (var move in moves)
            creature.AddAttack(move);
        return creature;
    }

    /// <summary>The tier's own DVs and moves, as in the game's archetypes.</summary>
    public Creature Foe(
        int speciesId,
        int level,
        EncounterTier tier,
        RunSetup setup,
        IRandomSource rng
    )
    {
        var (dvs, strategy) = tier switch
        {
            EncounterTier.Boss => (DvQuality.Perfect, MoveSelectionStrategy.Optimal),
            EncounterTier.Elite => (DvQuality.High, MoveSelectionStrategy.TmEnhanced),
            _ => (DvQuality.Average, MoveSelectionStrategy.WeightedSmart),
        };
        var creature = Blank(speciesId, level, setup, rng, out var species);
        creature.StatCalculator.RandomiseDvs(creature, dvs);
        creature.InitializeFromSpecies(species);
        creature.Experience = creature.CalculateExperienceForLevel(level);
        foreach (var move in Moves(species, level, strategy, setup, rng))
            creature.AddAttack(move);
        return creature;
    }

    private static Creature Blank(
        int speciesId,
        int level,
        RunSetup setup,
        IRandomSource rng,
        out PokemonSpecies species
    )
    {
        species = setup.AllSpecies.First(s => s.Id == speciesId);
        return new Creature(species.Name.ToUpperInvariant())
        {
            Level = level,
            StatCalculator = Gen1Profile.Instance.BuildStatCalculator(rng),
        };
    }

    private List<creaturegame.Attacks.Attack> Moves(
        PokemonSpecies species,
        int level,
        MoveSelectionStrategy strategy,
        RunSetup setup,
        IRandomSource rng
    )
    {
        bool machines =
            strategy is MoveSelectionStrategy.TmEnhanced or MoveSelectionStrategy.Optimal;
        return
        [
            .. LearnsetMoveSelector.SelectWithFallback(
                strategy,
                [
                    .. learnsets.Where(l =>
                        l.SpeciesId == species.Id && (machines || l.Method == LearnMethod.LevelUp)
                    ),
                ],
                setup.AllMoves,
                level,
                species.Type1,
                species.Type2,
                EncounterFactory.MachineFloorOrThrow,
                rng
            ),
        ];
    }
}

using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;

namespace creaturegame.Web.Battle;

/// <summary>Which Pokémon waits at a stop of a Story place, and how strong it is (<c>ENCOUNTER_DESIGN.md</c> §10).</summary>
internal sealed record StoryFoe(
    int SpeciesId,
    int Level,
    DvQuality Dvs,
    MoveSelectionStrategy Moves
)
{
    private const int MostEliteLevels = 3;

    public static StoryFoe Pick(
        StoryRoute route,
        BiomeDefinition stop,
        EncounterTier tier,
        IRandomSource rng
    )
    {
        var place = route.PlaceFor(stop);
        if (tier == EncounterTier.Boss)
            return new(
                place.Bosses[rng.Next(place.Bosses.Count)],
                route.BossLevelAt(stop),
                DvQuality.Perfect,
                MoveSelectionStrategy.Optimal
            );

        var met = WeightedPick.From(place.Wild, w => w.Weight, rng);
        return tier == EncounterTier.Elite
            ? new(
                met.SpeciesId,
                met.Level + rng.Next(1, MostEliteLevels + 1),
                DvQuality.High,
                MoveSelectionStrategy.TmEnhanced
            )
            : new(met.SpeciesId, met.Level, DvQuality.Average, MoveSelectionStrategy.WeightedSmart);
    }
}

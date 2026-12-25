using creaturegame.Creatures;
using creaturegame.DB;

namespace creaturegame.Evolution;

/// <summary>
/// Gen 1 evolution rules, adapted for this single-player roguelite. Default singleton
/// (<see cref="Instance"/>) used everywhere, mirroring <c>Gen1BattleRules.Instance</c> et al.
/// <para>Gen 1 has exactly three triggers; this is how each is interpreted:</para>
/// <list type="bullet">
/// <item><b>Level</b> — fires when the creature has reached the edge's <see cref="PokemonEvolution.LevelThreshold"/>.</item>
/// <item><b>Trade</b> — there is no trading here, so a trade evolution is converted to a level
/// evolution at <see cref="TradeEvolutionLevel"/> (a game-mode rule, kept on the seam, not in the data).
/// A genuine <see cref="EvolutionContext.Traded"/> also fires it, for a future trade-capable mode.</item>
/// <item><b>Stone</b> — fires only on a <see cref="EvolutionContext.StoneUsed"/> whose item matches the
/// edge, at any level. Stones come from reward cards (<c>ENCOUNTER_DESIGN.md</c> §5.1).</item>
/// </list>
/// </summary>
public sealed class Gen1EvolutionRules : IEvolutionRules
{
    public static readonly Gen1EvolutionRules Instance = new();

    /// <summary>
    /// The level at which a Gen 1 <see cref="EvolutionTrigger.Trade"/> evolution fires in this roguelite,
    /// standing in for the unavailable trade. Flat across all four trade lines (Alakazam, Machamp, Golem,
    /// Gengar) for consistency. A game-mode constant, not a canonical Gen 1 value — a different mode or
    /// generation would override it (or restore real trading).
    /// </summary>
    public const int TradeEvolutionLevel = 37;

    /// <summary>Encounter floor for a Moon Stone evolution (<c>ENCOUNTER_DESIGN.md</c> §3.8).</summary>
    public const int MoonStoneEncounterLevel = 12;

    /// <summary>Encounter floor for the four stones sold in Celadon (<c>ENCOUNTER_DESIGN.md</c> §3.8).</summary>
    public const int CeladonStoneEncounterLevel = 30;

    /// <summary>Encounter floor for Nidoqueen and Nidoking (<c>ENCOUNTER_DESIGN.md</c> §3.8).</summary>
    public const int NidoEncounterLevel = 23;

    private const int MoonStoneItemId = 81;
    private const int NidoqueenId = 31;
    private const int NidokingId = 34;

    public EvolutionResult? CheckEvolution(
        Creature creature,
        EvolutionContext context,
        IReadOnlyList<PokemonEvolution> edges
    )
    {
        foreach (var edge in edges)
        {
            if (edge.FromSpeciesId != creature.SpeciesId)
                continue;

            if (Fires(edge, context))
                return new EvolutionResult(edge.FromSpeciesId, edge.ToSpeciesId, edge.Trigger);
        }

        return null;
    }

    // pokered evos_moves.asm:183-204 adds the max-HP gain to current HP and never checks for 0.
    public bool EvolvingRevivesFainted => true;

    // pokered evolution.asm, Evolution_CheckForCancel: wForceEvolution, set only by a stone, ignores B.
    public bool CanBeCancelled(EvolutionContext context) =>
        context is not EvolutionContext.StoneUsed;

    private static bool Fires(PokemonEvolution edge, EvolutionContext context) =>
        edge.Trigger switch
        {
            EvolutionTrigger.Level => context is EvolutionContext.LeveledTo lt
                && edge.LevelThreshold is int threshold
                && lt.Level >= threshold,

            // Roguelite adaptation: a level-up reaching TradeEvolutionLevel stands in for the trade;
            // a real Traded context (future mode) also fires it.
            EvolutionTrigger.Trade => context is EvolutionContext.Traded
                || (context is EvolutionContext.LeveledTo lt && lt.Level >= TradeEvolutionLevel),

            EvolutionTrigger.Stone => context is EvolutionContext.StoneUsed used
                && edge.StoneItemId == used.StoneItemId,

            _ => false,
        };

    /// <inheritdoc/>
    public int MinLevelFor(PokemonEvolution edge) =>
        edge.Trigger switch
        {
            EvolutionTrigger.Level => edge.LevelThreshold ?? 0,
            EvolutionTrigger.Trade => TradeEvolutionLevel,
            EvolutionTrigger.Stone => StoneEncounterLevel(edge),
            _ => 0,
        };

    private static int StoneEncounterLevel(PokemonEvolution edge) =>
        edge switch
        {
            { ToSpeciesId: NidoqueenId or NidokingId } => NidoEncounterLevel,
            { StoneItemId: MoonStoneItemId } => MoonStoneEncounterLevel,
            _ => CeladonStoneEncounterLevel,
        };
}

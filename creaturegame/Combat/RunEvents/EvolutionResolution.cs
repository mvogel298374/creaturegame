using creaturegame.Creatures;
using creaturegame.Evolution;

namespace creaturegame.Combat;

/// <summary>The one evolve step, shared by level-ups and stones (<c>ENCOUNTER_DESIGN.md</c> §5.1).</summary>
internal static class EvolutionResolution
{
    /// <summary>Evolves <paramref name="member"/> if <paramref name="trigger"/> fires; true when it changed form.</summary>
    public static async Task<bool> TryEvolveAsync(
        Creature member,
        EvolutionContext trigger,
        RunContext ctx
    )
    {
        if (ctx.CheckEvolution is null)
            return false;
        if (await ctx.CheckEvolution(member, trigger) is not { } evolution)
            return false;

        // Captured before EvolveTo overwrites them.
        string fromName = member.Name;
        int fromSpeciesId = member.SpeciesId;
        var newForm = evolution.NewForm;
        string toName = newForm.Name.ToUpper(); // matches how EvolveTo names the creature

        if (!evolution.CanBeCancelled)
        {
            ctx.Emitter?.Emit(new EvolutionStarted(fromName, member.Id));
        }
        else
        {
            ctx.Emitter?.Emit(
                new EvolutionOffered(fromName, toName, member.Id, fromSpeciesId, newForm.Id)
            );
            bool allow = await ctx.PlayerInput.ConfirmEvolutionAsync(
                new EvolutionPromptContext(member, newForm.Id, toName)
            );
            if (!allow)
            {
                ctx.Emitter?.Emit(new EvolutionCancelled(fromName, member.Id));
                return false;
            }
        }

        bool staysFainted = !member.IsAlive() && !evolution.RevivesFainted;
        member.EvolveTo(newForm);
        if (staysFainted)
            member.Attributes.HP = 0;
        member.Learnset = evolution.NewLearnset;

        ctx.Emitter?.Emit(
            new CreatureEvolved(
                fromName,
                member.Name,
                member.Id,
                fromSpeciesId,
                member.SpeciesId,
                toName
            )
        );

        // Evolution grants no moves itself, but the evolved form may learn one at the current level.
        await MoveLearning.LearnMovesForLevelAsync(
            member,
            member.Level,
            ctx.Emitter,
            ctx.PlayerInput
        );
        return true;
    }
}

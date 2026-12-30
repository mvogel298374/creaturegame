using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>The PC at a Poké Center, before the heal (<c>ENCOUNTER_DESIGN.md</c> §4).</summary>
internal sealed class StorageRunEvent : IRunEvent
{
    public async Task<Outcome> RunAsync(RunContext ctx)
    {
        var party = ctx.State.Party;
        var storage = ctx.State.Storage;

        ctx.Emitter?.Emit(
            new StorageOffered(
                PartyProjection.Snapshot(party),
                PartyProjection.Snapshot(storage),
                Party.MaxSize,
                storage.Capacity
            )
        );

        while (true)
        {
            var action = await ctx.PlayerInput.ChooseStorageActionAsync(
                new StorageContext(party, storage)
            );
            if (action is CloseStorage)
                return new StorageClosedOutcome();

            var lead = party.Lead;
            var (stored, takenOut) = Apply(action, party, storage);
            if (stored is null && takenOut is null)
                continue;

            ctx.Emitter?.Emit(
                new StorageChanged(
                    stored?.Name,
                    stored?.Id,
                    takenOut?.Name,
                    takenOut?.Id,
                    PartyProjection.Snapshot(party),
                    PartyProjection.Snapshot(storage)
                )
            );
            if (party.Lead != lead)
                ctx.Emitter?.Emit(
                    new LeadChanged(party.Lead.Name, party.Lead.Id, party.Lead.SpeciesId)
                );
            ctx.Emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(party)));
        }
    }

    // A stale or invalid request changes nothing.
    private static (Creature? Stored, Creature? TakenOut) Apply(
        StorageAction action,
        Party party,
        PokemonStorage storage
    )
    {
        switch (action)
        {
            case StoreCreature store when !storage.IsFull:
            {
                var leaving = party.Find(store.Id);
                if (leaving is null || !party.Remove(leaving))
                    return default;
                storage.Store(leaving);
                return (leaving, null);
            }
            case TakeOutCreature takeOut when !party.IsFull:
            {
                var joining = storage.TakeOut(takeOut.Id);
                if (joining is not null)
                    party.Add(joining);
                return (null, joining);
            }
            case SwapCreatures swap when party.Find(swap.StoreId) is { } leaving:
            {
                bool someoneStands = party
                    .Members.Where(m => m != leaving)
                    .Concat(storage.Stored.Where(c => c.Id == swap.TakeOutId))
                    .Any(c => c.IsAlive());
                var joining = someoneStands ? storage.TakeOut(swap.TakeOutId) : null;
                if (joining is null)
                    return default;
                bool leadLeaves = leaving == party.Lead;
                party.Replace(party.IndexOf(leaving), joining);
                if (leadLeaves)
                    party.SetLead(party.FirstLiveIndex());
                storage.Store(leaving);
                return (leaving, joining);
            }
            default:
                return default;
        }
    }
}

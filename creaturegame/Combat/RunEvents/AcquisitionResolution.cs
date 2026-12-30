using creaturegame.Creatures;

namespace creaturegame.Combat;

/// <summary>
/// Shared acquisition-offer resolution used by every acquisition channel (themed draft, boss catch, Master Ball and gym reward):
/// raise the blocking offer — the client shows the modal, so the player accepts / declines / (on a full party)
/// picks a member to swap out — then deposit the result into the <see cref="Party"/> and announce it. A
/// <em>decline</em> (the automated / AI default) is a pure sequencing no-op: the roster is unchanged and only an
/// <see cref="AcquisitionDeclined"/> line is emitted. An accept a full party can't honour (no valid replace slot)
/// falls back to a decline, so a stale pick never strands the run. On a deposit a <see cref="CreatureAcquired"/>
/// plus a fresh <see cref="PartyUpdated"/> snapshot follow. Every channel reuses this — only the offered creature
/// and the <paramref name="source"/> label differ.
/// </summary>
internal static class AcquisitionResolution
{
    public static async Task OfferAndDepositAsync(
        Creature offered,
        string source,
        Party party,
        RunContext ctx
    )
    {
        var storage = ctx.State.Storage;
        ctx.Emitter?.Emit(
            new AcquisitionOffered(
                source,
                offered.SpeciesId,
                offered.Name,
                offered.Id,
                offered.Level,
                offered.Types,
                offered.Attributes.MaxHP,
                party.IsFull,
                storage.IsFull,
                PartyProjection.Snapshot(party)
            )
        );

        var decision = await ctx.PlayerInput.ChooseAcquisitionAsync(
            new AcquisitionContext(offered, party, source)
        );

        if (!decision.Accept)
        {
            ctx.Emitter?.Emit(new AcquisitionDeclined(offered.Name, offered.Id));
            return;
        }

        if (decision.SendToPc)
        {
            if (!party.IsFull || !storage.Store(offered))
            {
                ctx.Emitter?.Emit(new AcquisitionDeclined(offered.Name, offered.Id));
                return;
            }
            offered.Name = NicknameRules.Normalize(decision.Nickname, offered.Name);
            ctx.Emitter?.Emit(new SentToPc(offered.Name, offered.Id, offered.SpeciesId));
            return;
        }

        if (party.IsFull)
        {
            // Full roster → the accept must name a bench slot to swap out; an out-of-range / missing slot (a
            // stale pick) is tolerated as a decline rather than stranding the run. The lead slot is refused too:
            // swapping the active creature mid-chain is a lead change, which is Stage 1d's between-biome
            // ChooseLeadAsync flow — this offer must never reassign the lead (the client hides it as a target,
            // and the server enforces the same rule so a malformed / regressed client can't slip it through).
            if (
                decision.ReplaceSlot is not int slot
                || slot < 0
                || slot >= party.Count
                || slot == party.LeadIndex
            )
            {
                ctx.Emitter?.Emit(new AcquisitionDeclined(offered.Name, offered.Id));
                return;
            }
            // Creature Naming Stage B: apply the nickname (falling back to the species default on a
            // blank/cancelled step) before the deposit, so both events below already carry the chosen name —
            // same call site pattern as the starter path (GameController.Start).
            offered.Name = NicknameRules.Normalize(decision.Nickname, offered.Name);
            var replaced = party.Members[slot];
            party.Replace(slot, offered);
            ctx.Emitter?.Emit(
                new CreatureAcquired(
                    offered.Name,
                    offered.Id,
                    offered.SpeciesId,
                    true,
                    replaced.Name,
                    replaced.Id
                )
            );
        }
        else
        {
            offered.Name = NicknameRules.Normalize(decision.Nickname, offered.Name);
            party.Add(offered);
            ctx.Emitter?.Emit(
                new CreatureAcquired(offered.Name, offered.Id, offered.SpeciesId, false, null, null)
            );
        }

        ctx.Emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(party)));
    }
}

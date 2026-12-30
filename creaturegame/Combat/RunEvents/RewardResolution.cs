using creaturegame.Creatures;
using creaturegame.Evolution;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>
/// Shared reward-choice resolution used by every reward-earning node (battle win, Treasure, Mystery): if the
/// roll produced a choice, offer it — a blocking pick-one-of-N the client raises the modal for — clamp the
/// picked index, apply the chosen option (gold → wallet, item → bag), and announce it with a
/// <see cref="RewardGranted"/> (so the HUD/log render exactly as before, now driven by the <em>chosen</em>
/// option). An empty roll (<see cref="RewardChoice.None"/>) is silent. Headless / AI inputs auto-pick option 0
/// via the <see cref="IBattleInput.ChooseRewardAsync"/> default, so a run never stalls on the modal.
/// </summary>
internal static class RewardResolution
{
    public static async Task OfferAndApplyAsync(
        RewardChoice choice,
        string source,
        Wallet? wallet,
        Bag? playerBag,
        RunContext ctx
    )
    {
        if (choice.IsEmpty)
            return;

        ctx.Emitter?.Emit(new RewardChoiceOffered(source, choice.Options));
        int index = await ctx.PlayerInput.ChooseRewardAsync(
            new RewardChoiceContext(source, choice.Options)
        );
        // Tolerate a stale / malformed pick — fall back to the first option (mirrors the biome-choice fallback),
        // so the run is never left unresolved on an out-of-range index.
        if (index < 0 || index >= choice.Options.Count)
            index = 0;

        if (choice.Options[index] is CreatureRewardOption joining)
        {
            await AcquisitionResolution.OfferAndDepositAsync(
                joining.Creature,
                "GymReward",
                ctx.State.Party,
                ctx
            );
            return;
        }

        int gold = 0;
        var itemNames = new List<string>();
        var picked = choice.Options[index];
        switch (picked)
        {
            case GoldRewardOption g:
                gold = g.Gold;
                wallet?.Credit(gold);
                break;
            case ItemRewardOption item:
                playerBag?.Add(item.ItemId);
                itemNames.Add(item.ItemName);
                break;
            case HealRewardOption heal:
                ApplyHeal(heal, ctx.State.Player, ctx.Emitter);
                itemNames.Add(heal.Label);
                break;
            case MoveTeachRewardOption teach:
                itemNames.Add(teach.Move.Name ?? "");
                break;
            case StoneRewardOption stone:
                itemNames.Add(stone.ItemName);
                break;
        }

        ctx.Emitter?.Emit(new RewardGranted(source, gold, wallet?.Balance ?? gold, itemNames));

        // The move-teach target picker runs AFTER the "you got X" announcement above — you're handed the move
        // first, then decide who learns it, same beat as finding a TM then opening the party menu.
        if (picked is MoveTeachRewardOption teachOption)
            await ApplyMoveTeachAsync(teachOption, ctx);
        else if (picked is StoneRewardOption stoneOption)
            await ApplyStoneAsync(stoneOption, ctx);
    }

    // Raises the "teach to a Pokémon?" screen (every current member, ABLE/NOT ABLE per
    // MoveTeachRewardOption.AbleBySlot — see ENCOUNTER_DESIGN.md §5.1 for why this is a QoL improvement over
    // real Gen 1, not a reproduction of it) and, if the player picks an able member, runs it through the shared
    // MoveLearning teach flow (free-slot auto-learn, or the forget-a-move prompt on a full moveset).
    private static async Task ApplyMoveTeachAsync(MoveTeachRewardOption teach, RunContext ctx)
    {
        var party = ctx.State.Party;
        var candidates = Candidates(party, teach.AbleBySlot);

        ctx.Emitter?.Emit(
            new MoveTeachTargetRequired(
                teach.Move.Name ?? "",
                teach.Move.BaseDamage,
                teach.Move.Accuracy,
                teach.Move.DamageType,
                teach.Move.AttackType,
                teach.Move.PowerPointsMax,
                candidates
            )
        );

        int? slot = await ctx.PlayerInput.ChooseMoveTeachTargetAsync(
            new MoveTeachTargetContext(teach.Move, party, teach.AbleBySlot)
        );

        // An ineligible / stale / out-of-range pick is a no-op — nothing is taught, same as an explicit
        // decline. The reward is still granted (the RewardGranted above already fired); only the teach itself
        // is skipped.
        if (AbleMember(party, teach.AbleBySlot, slot) is { } learner)
            await MoveLearning.TeachMoveAsync(learner, teach.Move, ctx.Emitter, ctx.PlayerInput);
    }

    private static async Task ApplyStoneAsync(StoneRewardOption stone, RunContext ctx)
    {
        var party = ctx.State.Party;
        ctx.Emitter?.Emit(
            new StoneTargetRequired(stone.ItemName, Candidates(party, stone.AbleBySlot))
        );
        int? slot = await ctx.PlayerInput.ChooseStoneTargetAsync(
            new StoneTargetContext(stone.ItemName, party, stone.AbleBySlot)
        );

        if (
            AbleMember(party, stone.AbleBySlot, slot) is { } target
            && await EvolutionResolution.TryEvolveAsync(
                target,
                new EvolutionContext.StoneUsed(stone.ItemId),
                firstTaughtLevel: target.Level,
                ctx
            )
        )
            ctx.Emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(party)));
    }

    private static List<MoveTeachCandidateInfo> Candidates(
        Party party,
        IReadOnlyList<bool> ableBySlot
    ) =>
        PartyProjection
            .Snapshot(party)
            .Select(
                (m, i) =>
                    new MoveTeachCandidateInfo(
                        m.SpeciesId,
                        m.Name,
                        m.Id,
                        m.Level,
                        m.Hp,
                        m.MaxHp,
                        m.Status,
                        i < ableBySlot.Count && ableBySlot[i]
                    )
            )
            .ToList();

    private static Creature? AbleMember(Party party, IReadOnlyList<bool> ableBySlot, int? slot) =>
        slot is { } s && s >= 0 && s < party.Count && s < ableBySlot.Count && ableBySlot[s]
            ? party.Members[s]
            : null;

    // Applies a pre-resolved quick-heal to the player's creature on the spot — but only the components the option
    // carries (the web policy set each flag from what the creature actually needed): restore some HP, cure any
    // status, and — when RestoreLowPp is set — top EVERY non-full move back to max (Elixir-style, matching
    // PpRestoreItemEffect's all-moves precedent), not only the move that tripped the low-PP threshold. Reuses the
    // same gen-invariant primitives + events as item use (Healed / StatusCleared / PpRestored), so the client's
    // timeline renders it exactly like a potion/status-cure.
    internal static void ApplyHeal(
        HealRewardOption heal,
        Creature player,
        IBattleEventEmitter? emitter
    )
    {
        if (heal.HpRestore > 0 && player.Attributes.HP < player.Attributes.MaxHP)
        {
            int before = player.Attributes.HP;
            player.Attributes.ReceiveHealing(heal.HpRestore); // caps at MaxHP
            emitter?.Emit(
                new Healed(
                    player.Name,
                    player.Id,
                    player.Attributes.HP - before,
                    player.Attributes.HP
                )
            );
        }

        if (heal.CureStatus && player.Battle.Status != StatusCondition.None)
            StatusCures.Clear(player, emitter);

        if (heal.RestoreLowPp)
        {
            foreach (var move in player.MoveSet)
            {
                if (move.PowerPointsCurrent < move.Base.PowerPointsMax)
                {
                    move.PowerPointsCurrent = move.Base.PowerPointsMax;
                    emitter?.Emit(
                        new PpRestored(
                            player.Name,
                            player.Id,
                            move.Base.Name ?? "",
                            move.PowerPointsCurrent
                        )
                    );
                }
            }
        }
    }
}

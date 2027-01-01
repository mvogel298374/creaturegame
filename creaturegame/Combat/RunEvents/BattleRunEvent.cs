using creaturegame.Attacks;
using creaturegame.Creatures;
using creaturegame.Evolution;
using creaturegame.Generations;
using creaturegame.Items;

namespace creaturegame.Combat;

/// <summary>
/// The battle node (loop-event): build the next foe scaled to run depth, run the <see cref="Battle"/> to a
/// faint, then resolve the post-win consequences — depth++, the level-up evolution offer, and capturing the
/// carried major status for the next encounter. Returns whether the player survived. Evolution stays inside
/// this win resolution rather than as its own node: it is an immediate consequence of <em>this</em> battle's
/// level-up, not an independently sequenced event (<c>GAME_LOOP.md §5</c>).
/// </summary>
internal sealed class BattleRunEvent(
    Func<Creature, int, BiomeDefinition?, EncounterTier, Task<Creature>> enemySupplier,
    EncounterTier tier,
    ITypeChart typeChart,
    IBattleInput enemyInput,
    IReadOnlyList<Attack> movePool,
    IBattleRules? rules,
    Bag? playerBag,
    Wallet? wallet,
    Func<Creature, RewardContext, IRandomSource, Task<RewardChoice>> rewardSupplier,
    RunRules? runRules,
    Func<DraftContext, IRandomSource, Task<Creature?>>? draftSupplier,
    Func<BossCatchContext, IRandomSource, Task<Creature?>>? bossCatchSupplier,
    Func<Creature, IRandomSource, Task<Creature?>>? caughtFoeSupplier,
    Func<BiomeDefinition, TrainerItemStock?>? foeItemSupplier,
    Func<string?>? badgeSupplier,
    Func<TrainerClass?>? trainerSupplier,
    Func<TrainerClass, int, int>? prizeSupplier,
    Func<int, int>? moneyToGold
) : IRunEvent
{
    public async Task<Outcome> RunAsync(RunContext ctx)
    {
        var s = ctx.State;
        var player = s.Player;

        // Announce the node so the encounter map can advance its position pin. Elite/Boss always fire (and the
        // client titles a text banner for them, as before); a plain wild node fires only in biome mode — it
        // drives the map pin but the client filters WildBattle out of the text log, so the wild encounter still
        // slides the foe in with no banner. The legacy endless chain (no current biome, no map) stays silent.
        string nodeKind = tier switch
        {
            EncounterTier.Elite => nameof(RunNodeKind.EliteBattle),
            EncounterTier.Boss => nameof(RunNodeKind.BossBattle),
            _ => nameof(RunNodeKind.WildBattle),
        };
        var trainer = tier == EncounterTier.Normal ? null : trainerSupplier?.Invoke();
        if (tier != EncounterTier.Normal || s.CurrentBiome is not null)
            ctx.Emitter?.Emit(new RunNodeEntered(nodeKind, trainer?.Id));

        // The supplier scales the next foe to RunDepth/biome/tier — see EncounterFactory.CreateEnemyAsync.
        var enemy = await enemySupplier(player, s.RunDepth, s.CurrentBiome, tier);
        // The fought-only pool the themed draft offers from (ENCOUNTER_DESIGN.md §4); cleared on biome change.
        s.FoughtSpeciesInBiome.Add(enemy.SpeciesId);
        // Per-member pre-battle level snapshot (keyed by reference — Creature overrides neither Equals nor
        // GetHashCode) so the post-win evolution check fires for ANY creature that levelled — STATE_MODEL.md §2.
        var preLevel = s.Party.Members.ToDictionary(m => m, m => m.Level);
        var battle = new Battle(
            player,
            enemy,
            typeChart,
            ctx.PlayerInput,
            enemyInput,
            new BattleOptions
            {
                MovePool = movePool,
                Rules = rules,
                Emitter = ctx.Emitter,
                Rng = ctx.Rng,
                PlayerEntryStatus = player.CarriedStatus,
                PlayerBag = playerBag,
                // Roar/Whirlwind escape a plain wild battle but fail vs the trainer-analog tiers (Elite/Boss).
                Escapable = tier == EncounterTier.Normal,
                // Those same trainer-analog tiers (Elite/Boss) are "trainer-owned" for XP — the Gen-1 trainer ×1.5
                // bonus (applied in the seam); a plain wild battle gets none.
                TrainerBattle = tier != EncounterTier.Normal,
                RunRules = runRules,
                // Party-aware battle (Phase 4 Stage 3): when the lead faints and a bench member is alive, Battle sends
                // in a replacement against this same enemy instead of ending the run. `player` is the party's Lead, so
                // a switch reassigns Party.Lead (⇒ RunState.Player) and the run continues on the survivor.
                PlayerParty = s.Party,
                FoeItems = s.CurrentBiome is { } place ? foeItemSupplier?.Invoke(place) : null,
            }
        );
        await battle.StartFightAsync();

        // A forced switch-on-faint (Phase 4 Stage 3) may have changed the active creature mid-battle: Battle
        // reassigns Party.Lead when it sends in a replacement, so the finisher is the *current* lead, not the
        // `player` that started the fight (which may now be fainted on the bench). Re-read it for every post-battle
        // consequence (win/loss, carried status, evolution). When no switch happened, `active` == `player`.
        var active = s.Player;

        // A side fled: neither a win nor a loss. See GAME_LOOP.md §2 (Outcome).
        if (battle.EndedInFlee)
        {
            PickUpCoins(battle, ctx);
            active.CarriedStatus = CaptureCarriedStatus(active);
            return new FledOutcome(PlayerFled: active.Battle.HasFled);
        }

        if (battle.EndedInCatch)
        {
            PickUpCoins(battle, ctx);
            await EvolveLevelledAsync(s, active, preLevel, ctx);
            active.CarriedStatus = CaptureCarriedStatus(active);
            await OfferCaughtFoeAsync(enemy, s, ctx);
            return new CaughtOutcome();
        }

        // A fainted active creature normally means the whole party is down. The exception is a mutual KO
        // (battle.PlayerWon true despite the finisher fainting) — TODO_ARCHIVE.md → "Mutual KO ends the run
        // even with a live bench". Counted here, above the guard, so a trade-kill still shows in the run summary.
        if (battle.PlayerWon)
            s.BattlesWon++;

        if (!active.IsAlive() && (!battle.PlayerWon || s.Party.FirstLiveIndex() < 0))
            return new BattleOutcome(false);

        PayPrizeMoney(trainer, enemy.Level, ctx);
        PickUpCoins(battle, ctx);
        if (!active.IsAlive())
            await PromoteSurvivorAsync(s, ctx, active);
        if (badgeSupplier?.Invoke() is { } badge)
        {
            s.Badges.Add(badge);
            ctx.Emitter?.Emit(new BadgeWon(badge));
        }
        bool rewardOffersJoin = await GrantBattleRewardAsync(enemy, s, ctx);

        await EvolveLevelledAsync(s, active, preLevel, ctx);

        // A fainted finisher (mutual KO) has no ailment to carry.
        if (active.IsAlive())
            active.CarriedStatus = CaptureCarriedStatus(active);

        // At most one acquisition offer per win, routed by tier (ENCOUNTER_DESIGN.md §4) — Boss catches, every
        // other win themed-drafts. XP/reward is already applied, so the catch is pure upside.
        if (tier == EncounterTier.Boss)
        {
            bool joinOffered = await OfferBossCatchAsync(enemy, s, ctx);
            s.BossesWithoutJoinOffer =
                joinOffered || rewardOffersJoin ? 0 : s.BossesWithoutJoinOffer + 1;
        }
        else
            await OfferDraftAsync(s, ctx);

        return new BattleOutcome(true);
    }

    private void PayPrizeMoney(TrainerClass? trainer, int lastLevel, RunContext ctx)
    {
        if (trainer is null || wallet is null || prizeSupplier is null)
            return;
        int amount = prizeSupplier(trainer, lastLevel);
        wallet.Credit(amount);
        ctx.Emitter?.Emit(new PrizeMoneyWon(amount, wallet.Balance));
    }

    private void PickUpCoins(Battle battle, RunContext ctx)
    {
        if (wallet is null || moneyToGold is null || battle.CoinsPickedUp <= 0)
            return;
        int amount = moneyToGold(battle.CoinsPickedUp);
        wallet.Credit(amount);
        ctx.Emitter?.Emit(new CoinsPickedUp(amount, wallet.Balance));
    }

    // Active first, then the bench in roster order (STATE_MODEL.md §2).
    private async Task EvolveLevelledAsync(
        RunState s,
        Creature active,
        IReadOnlyDictionary<Creature, int> preLevel,
        RunContext ctx
    )
    {
        bool teachSkipped = runRules?.SkippedLevelsTeachMoves ?? false;
        bool anyEvolved = false;
        foreach (var member in EvolutionOrder(s.Party, active))
        {
            if (member.IsAlive() && preLevel.TryGetValue(member, out int lvl) && member.Level > lvl)
                anyEvolved |= await EvolutionResolution.TryEvolveAsync(
                    member,
                    new EvolutionContext.LeveledTo(member.Level),
                    levelBeforeWin: teachSkipped ? lvl : null,
                    ctx
                );
        }

        // Only a PartyUpdated repaints the strip, and an evolution renames the creature.
        if (anyEvolved)
            ctx.Emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(s.Party)));
    }

    private async Task OfferCaughtFoeAsync(Creature foe, RunState s, RunContext ctx)
    {
        if (caughtFoeSupplier is null)
            return;
        if (await caughtFoeSupplier(foe, ctx.Rng ?? SystemRandomSource.Instance) is { } offered)
            await AcquisitionResolution.OfferAndDepositAsync(offered, "MasterBall", s.Party, ctx);
    }

    /// <summary>A mutual KO left the finisher fainted but the party still standing: the player picks who leads
    /// on (reusing the forced-switch prompt — its modal already disables fainted members), and the run
    /// continues. A lead reassignment, not a send-in: no entry status, no <c>CreatureSwitchedIn</c>. Needs a
    /// live member to pick. Full rationale: TODO_ARCHIVE.md → "Mutual KO ends the run even with
    /// a live bench".</summary>
    private static async Task PromoteSurvivorAsync(RunState s, RunContext ctx, Creature fainted)
    {
        var party = s.Party;
        ctx.Emitter?.Emit(
            new SwitchInOffered(PartyProjection.Snapshot(party), fainted.Name, fainted.Id)
        );
        int index = await ctx.PlayerInput.ChooseSwitchInAsync(new SwitchInContext(party));

        party.SetLead(party.CorrectSwitchInPick(index));
        ctx.Emitter?.Emit(new LeadChanged(party.Lead.Name, party.Lead.Id, party.Lead.SpeciesId));
        ctx.Emitter?.Emit(new PartyUpdated(PartyProjection.Snapshot(party)));
    }

    // Rolls the themed draft for this win and, if the supplier offers a creature, raises the acquisition offer
    // (blocking; the client shows the modal) and deposits the result into the party. Silent when no supplier is
    // configured (tests / the legacy chain) or the roll declined to offer (null) — no RNG is drawn on a
    // non-cadence win, so the seeded stream only moves when a draft actually rolls.
    private async Task OfferDraftAsync(RunState s, RunContext ctx)
    {
        if (draftSupplier is null)
            return;
        var offered = await draftSupplier(
            new DraftContext(
                s.Player,
                s.RunDepth,
                s.CurrentBiome,
                s.FoughtSpeciesInBiome,
                s.BattlesWon
            ),
            ctx.Rng ?? SystemRandomSource.Instance
        );
        if (offered is null)
            return;
        await AcquisitionResolution.OfferAndDepositAsync(offered, "ThemedDraft", s.Party, ctx);
    }

    // Rolls the boss catch for this Boss win and, if the supplier offers the defeated boss, raises the acquisition
    // offer (blocking; the client shows the modal) and deposits it into the party — the same offer + roster
    // plumbing the draft uses, only the source ("BossCatch") + the single offered option differ. Silent when no
    // supplier is configured (tests / the legacy chain) or the small catch roll declined (null). Only reached on a
    // Boss win, so a plain wild/elite win never draws the catch roll and can't perturb the seeded stream.
    private async Task<bool> OfferBossCatchAsync(Creature boss, RunState s, RunContext ctx)
    {
        if (bossCatchSupplier is null)
            return false;
        var offered = await bossCatchSupplier(
            new BossCatchContext(boss),
            ctx.Rng ?? SystemRandomSource.Instance
        );
        if (offered is null)
            return false;
        await AcquisitionResolution.OfferAndDepositAsync(offered, "BossCatch", s.Party, ctx);
        return true;
    }

    // True when the choice could have brought in a Pokémon, which resets the Master Ball's catch-up (§5.1).
    private async Task<bool> GrantBattleRewardAsync(Creature enemy, RunState s, RunContext ctx)
    {
        var choice = await rewardSupplier(
            enemy,
            new RewardContext(
                NodeKindForTier(tier),
                enemy.Level,
                s.RunDepth,
                PlayerCondition.From(s.Player),
                s.Party,
                s.BossesWithoutJoinOffer
            ),
            ctx.Rng ?? SystemRandomSource.Instance
        );
        await RewardResolution.OfferAndApplyAsync(choice, "Battle", wallet, playerBag, ctx);
        return choice.OffersMasterBall || choice.Options.Any(o => o is CreatureRewardOption);
    }

    private static RunNodeKind NodeKindForTier(EncounterTier tier) =>
        tier switch
        {
            EncounterTier.Elite => RunNodeKind.EliteBattle,
            EncounterTier.Boss => RunNodeKind.BossBattle,
            _ => RunNodeKind.WildBattle,
        };

    // Evolution offer order: the on-field finisher first (the creature the player just watched level up), then the
    // other party members in roster order. Keeps a bench member's evolution prompt from jumping ahead of the
    // active creature's, so the surfacing reads in the order the player expects.
    private static IEnumerable<Creature> EvolutionOrder(Party party, Creature active)
    {
        yield return active;
        foreach (var m in party.Members)
            if (!ReferenceEquals(m, active))
                yield return m;
    }

    // Major status carries into the next encounter; the generation decides what each status becomes out of
    // battle (Gen 1 reverts Toxic to regular Poison). Volatile conditions (confusion, stat stages, …) live only
    // in BattleState and are dropped by the per-battle reset — they are never captured. Shares the single capture
    // rule with Battle's voluntary switch-out (CarriedStatus.Capture).
    private CarriedStatus? CaptureCarriedStatus(Creature c) =>
        CarriedStatus.Capture(rules ?? Gen1BattleRules.Instance, c);
}

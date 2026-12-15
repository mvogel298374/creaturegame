using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Unit;

/// <summary>
/// How a win's XP is distributed across the party — two rules stacked on each other.
/// <para><b>The Gen 1 participation split:</b> every creature that took the field this battle and is still
/// standing splits the award evenly. A creature that fought and was switched back out earns exactly what the
/// finisher earns; a fainted participant earns nothing and is excluded from the divisor (so a forced
/// faint-switch leaves the survivor taking the whole award).</para>
/// <para><b>The innate party Exp-Share</b> (roguelite Exp-All, <see cref="RunRules.BenchXpShare"/>): a living
/// member that <em>never</em> took the field earns a configurable fraction of the <em>full</em> award plus the
/// full Stat-Exp, so a drafted roster keeps pace and stays swappable. A deliberate roguelite deviation living
/// in <see cref="RunRules"/>, not the Gen-1 seam; it never fires for a party-less <see cref="Battle"/>.</para>
/// <para>Because the two are based on different figures, a non-participant can out-earn a participant at the
/// Easy/Normal presets — a known, user-accepted limitation, pinned by a test below.</para>
/// <para>Every off-field award is logged (<c>ExperienceGained.OnBench</c>) by the recipient's name, without
/// moving the on-field creature's XP bar — a never-deployed member's innate bench share and a switched-out
/// participant's split share are announced the same way. A level-up additionally surfaces attributed
/// (<c>LeveledUp.OnBench</c>).</para>
/// </summary>
public class PartyExpShareTests
{
    // A one-shot lead that wins cleanly, and a low-XP foe with known base stats (for the Stat-Exp assertions).
    private static Creature OneShotLead(string name = "Lead", int level = 60)
    {
        var c = TestCreatures.Make(name, level: level, hp: 400);
        c.Attributes.Attack = 999;
        c.Attributes.Speed = 300;
        c.AddAttack(
            new Attack("Slam", "")
            {
                Id = 1,
                BaseDamage = 250,
                Accuracy = 100,
            }
        );
        return c;
    }

    private static Creature Foe(int hp = 20)
    {
        var enemy = TestCreatures.Make("Foe", level: 30, hp: hp);
        enemy.BaseHP = 10;
        enemy.BaseAttack = 20;
        enemy.BaseDefense = 30;
        enemy.BaseSpecial = 40;
        enemy.BaseSpeed = 50;
        enemy.SpeciesBaseExperience = 200;
        enemy.AddAttack(
            new Attack("Poke", "")
            {
                Id = 2,
                BaseDamage = 1,
                Accuracy = 100,
            }
        );
        return enemy;
    }

    private static Creature Bench(string name, int level = 55)
    {
        var c = TestCreatures.Make(name, level: level, hp: 150);
        c.GrowthRate = GrowthRate.MediumFast;
        c.Experience = c.CalculateExperienceForLevel(level); // sit exactly at the level floor
        return c;
    }

    // Every living member earns the bench bonus, the lead its award on top (STATE_MODEL.md §2).
    [Fact]
    public async Task LivingBenchEarnsAShareOfTheAward_FaintedEarnsNothing()
    {
        var lead = OneShotLead();
        var alive = Bench("Alive");
        var fainted = Bench("Fainted");
        fainted.Attributes.HP = 0; // knocked out before the win → excluded from the share

        var party = new Party(lead);
        party.Add(alive);
        party.Add(fainted);

        int leadXpBefore = lead.Experience;
        int leadExpHpBefore = lead.ExpHP;
        int aliveXpBefore = alive.Experience;
        int aliveExpHpBefore = alive.ExpHP;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerUses("Slam")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.5 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Lead", result.Winner);

        // One ExperienceGained for the lead, and one for the living bench member (attributed, OnBench) — the
        // fainted bench member gets none, so the text log names every party member that actually gained XP.
        var xpEvents = result.All<ExperienceGained>();
        Assert.Equal(2, xpEvents.Count);
        Assert.Equal("Lead", xpEvents[0].CreatureName);
        Assert.False(xpEvents[0].OnBench);
        int bonus = Bonus(0.5);
        Assert.Equal(FullAward() + bonus, xpEvents[0].Amount);
        Assert.Equal("Alive", xpEvents[1].CreatureName);
        Assert.True(xpEvents[1].OnBench);
        Assert.Equal(bonus, xpEvents[1].Amount);

        // Lead: full award + bonus. Living bench: the bonus. Fainted bench: nothing.
        Assert.Equal(FullAward() + bonus, lead.Experience - leadXpBefore);
        Assert.Equal(bonus, alive.Experience - aliveXpBefore);
        Assert.Equal(fainted.CalculateExperienceForLevel(55), fainted.Experience); // untouched

        // The foe's base HP (10): the lead gets its own yield plus the bonus yield; the fainted one gets none.
        Assert.Equal(leadExpHpBefore + 20, lead.ExpHP);
        Assert.Equal(aliveExpHpBefore + 10, alive.ExpHP);
        Assert.Equal(0, fainted.ExpHP);
    }

    // A zero share (the property default / an off run) leaves the bench completely untouched — no XP, no
    // Stat-Exp — so a party-aware battle with the share off matches the legacy "only the active earns" behaviour.
    [Fact]
    public async Task BenchShareOfZero_LeavesBenchUntouched()
    {
        var lead = OneShotLead();
        var bench = Bench("Bench");
        var party = new Party(lead);
        party.Add(bench);

        int benchXpBefore = bench.Experience;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerUses("Slam")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.0 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Lead", result.Winner);
        Assert.Equal(benchXpBefore, bench.Experience); // no XP
        Assert.Equal(0, bench.ExpHP); // no Stat-Exp
    }

    // A NONZERO share that still floors to 0 XP (a tiny fraction of the award — not reachable with real Gen-1
    // base-exp values, but pinned so it can't regress) must not emit a "gained 0 EXP." log line: the emit is
    // gated by the same `share > 0` check as the XP grant itself, so Stat-Exp-only training stays silent.
    [Fact]
    public async Task BenchShareThatFloorsToZero_EmitsNoAwardLine()
    {
        var lead = OneShotLead();
        var bench = Bench("Bench");
        var party = new Party(lead);
        party.Add(bench);

        int benchXpBefore = bench.Experience;
        int benchExpHpBefore = bench.ExpHP;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerUses("Slam")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.0001 }) // nonzero, but floor(award × share) = 0
            .Seed(1)
            .RunAsync();

        Assert.Equal("Lead", result.Winner);
        Assert.Equal(benchXpBefore, bench.Experience); // floored to 0 → no XP granted
        Assert.Equal(benchExpHpBefore + 10, bench.ExpHP); // Stat-Exp is still unconditional

        // Only the lead's award is announced — no "Bench gained 0 EXP." artifact.
        var xpEvents = result.All<ExperienceGained>();
        Assert.Equal("Lead", Assert.Single(xpEvents).CreatureName);
    }

    // A bench member the share pushes over a level threshold levels up like any other creature, and the event is
    // ATTRIBUTED to it (its name) and flagged OnBench — so the client shows a named panel without touching the
    // on-field creature's nameplate. The high-level lead does not level here, so every LeveledUp is the bench's.
    [Fact]
    public async Task BenchLevelUpIsAttributedAndFlaggedOnBench()
    {
        var lead = OneShotLead(level: 80); // high enough that the full award never crosses a threshold
        var rookie = Bench("Rookie", level: 5); // low floor → the shared XP takes it up several levels
        var party = new Party(lead);
        party.Add(rookie);

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerUses("Slam")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.5 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Lead", result.Winner);

        var levelUps = result.All<LeveledUp>();
        Assert.NotEmpty(levelUps);
        Assert.All(
            levelUps,
            e =>
            {
                Assert.Equal("Rookie", e.CreatureName);
                Assert.True(e.OnBench, "a bench Exp-Share level-up must be flagged OnBench");
            }
        );
        Assert.True(rookie.Level > 5, "the shared XP should have levelled the bench rookie");

        // The party strip is fed only by PartyUpdated snapshots — a bench level-up must push a fresh one so the
        // roster panel doesn't read stale until an unrelated later event.
        var snapshots = result.All<PartyUpdated>();
        Assert.NotEmpty(snapshots);
        var rookieRow = snapshots[^1].Members.Single(m => m.Name == "Rookie");
        Assert.Equal(rookie.Level, rookieRow.Level);
        Assert.True(rookieRow.Level > 5);
    }

    // The ON-FIELD creature's own strip row is fed by the same snapshots — its nameplate/HUD follow LeveledUp
    // directly, its strip row does not. So a win where ONLY the active creature levels must still push a
    // PartyUpdated, or the strip shows a stale level right next to a correct nameplate.
    [Fact]
    public async Task ActiveCreatureLevellingAlone_StillPushesAPartySnapshot()
    {
        var lead = OneShotLead(level: 5); // low floor → the award crosses a threshold
        lead.GrowthRate = GrowthRate.MediumFast;
        lead.Experience = lead.CalculateExperienceForLevel(5);
        var bench = Bench("Bench", level: 80); // high, and the share is off → nothing off-field levels
        var party = new Party(lead);
        party.Add(bench);

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerUses("Slam")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.0 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Lead", result.Winner);

        // Only the on-field creature levelled…
        var levelUps = result.All<LeveledUp>();
        Assert.NotEmpty(levelUps);
        Assert.All(
            levelUps,
            e =>
            {
                Assert.Equal("Lead", e.CreatureName);
                Assert.False(e.OnBench, "the only level-up here is the active creature's");
            }
        );
        Assert.True(lead.Level > 5, "the win should have levelled the on-field creature");
        Assert.Equal(80, bench.Level); // untouched

        // …and the roster panel is still refreshed, with the lead's row carrying the NEW level.
        var snapshots = result.All<PartyUpdated>();
        Assert.NotEmpty(snapshots);
        var leadRow = snapshots[^1].Members.Single(m => m.Name == "Lead");
        Assert.Equal(lead.Level, leadRow.Level);
        Assert.True(leadRow.Level > 5);
    }

    // The bench bonus comes off the curve-scaled full award, not the raw Gen-1 base.
    [Fact]
    public async Task BenchShareIsTakenOffTheCurveScaledAward()
    {
        var lead = OneShotLead();
        var bench = Bench("Bench");
        var party = new Party(lead);
        party.Add(bench);

        int benchXpBefore = bench.Experience;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerUses("Slam")
            .EnemyUses("Poke")
            // Flat 2.0 multiplier at every level so the expected award is exact: baseXp × 2.
            .RunRules(
                new RunRules
                {
                    XpMultiplierEarly = 2.0,
                    XpMultiplierLate = 2.0,
                    BenchXpShare = 0.5,
                }
            )
            .Seed(1)
            .RunAsync();

        Assert.Equal("Lead", result.Winner);

        int scaled = FullAward() * 2;
        int bonus = (int)Math.Floor(scaled * 0.5);
        var xpEvents = result.All<ExperienceGained>();
        Assert.Equal(scaled + bonus, xpEvents.Single(e => e.CreatureName == "Lead").Amount);
        Assert.Equal(bonus, bench.Experience - benchXpBefore);
        var benchEvent = xpEvents.Single(e => e.CreatureName == "Bench");
        Assert.True(benchEvent.OnBench);
        Assert.Equal(bench.Experience - benchXpBefore, benchEvent.Amount);
    }

    // ---- Participation XP (2026-07-27): every creature that took the field splits the award evenly ----

    // A hard hitter that can win a fight on its own, sitting exactly at its level floor so an award's XP delta
    // is exact and no level-up fires. Used on BOTH sides of a voluntary switch, so a battle can end with two
    // LIVE participants — the case the split is about.
    private static Creature Striker(string name, string moveName, int level = 60)
    {
        var c = TestCreatures.Make(name, level: level, hp: 400);
        c.Attributes.Attack = 999;
        c.Attributes.Speed = 300;
        c.GrowthRate = GrowthRate.MediumFast;
        c.Experience = c.CalculateExperienceForLevel(level);
        c.AddAttack(
            new Attack(moveName, "")
            {
                Id = 1,
                BaseDamage = 250,
                Accuracy = 100,
            }
        );
        return c;
    }

    /// <summary>The undivided Gen 1 award for beating <see cref="Foe"/> (base exp 200, level 30, wild).</summary>
    private static int FullAward() => Share(1);

    /// <summary>Each live participant's Gen 1 award for beating <see cref="Foe"/> among <paramref name="s"/>.</summary>
    private static int Share(int s) =>
        ExperienceFormula.Award(Gen1BattleRules.Instance.Experience, 200, 30, false, s);

    /// <summary>The bench bonus every living member earns for beating <see cref="Foe"/>, at multiplier 1.</summary>
    private static int Bonus(double benchShare) => (int)Math.Floor(FullAward() * benchShare);

    // pokered's own yields for Pidgey: base exp 55, base stats 40/45/40/35/56 (HP/Atk/Def/Spc/Spd).
    private static Creature Pidgey()
    {
        var enemy = TestCreatures.Make("Pidgey", level: 10, hp: 20);
        enemy.BaseHP = 40;
        enemy.BaseAttack = 45;
        enemy.BaseDefense = 40;
        enemy.BaseSpecial = 35;
        enemy.BaseSpeed = 56;
        enemy.SpeciesBaseExperience = 55;
        enemy.AddAttack(
            new Attack("Poke", "")
            {
                Id = 2,
                BaseDamage = 1,
                Accuracy = 100,
            }
        );
        return enemy;
    }

    private static (int Hp, int Atk, int Def, int Spc, int Spd) StatExp(Creature c) =>
        (c.ExpHP, c.ExpAttack, c.ExpDefense, c.ExpSpecial, c.ExpSpeed);

    private static async Task<(
        Creature Lead,
        Creature Sub,
        Creature Rester
    )> TwoParticipantsBeatPidgey(
        bool trainerBattle = false,
        IBattleRules? rules = null,
        double benchShare = 0.0
    )
    {
        var lead = Striker("Lead", "Slam");
        var sub = Striker("Sub", "Bash");
        var rester = Bench("Rester");
        var party = new Party(lead);
        party.Add(sub);
        party.Add(rester);

        var scenario = new BattleScenario()
            .Party(party)
            .Enemy(Pidgey())
            .PlayerTurnPlan(1)
            .PlayerUses("Bash")
            .EnemyUses("Poke")
            .TrainerBattle(trainerBattle)
            .RunRules(new RunRules { BenchXpShare = benchShare })
            .Seed(1);
        if (rules is not null)
            scenario = scenario.Rules(rules);

        var result = await scenario.RunAsync();
        Assert.Equal("Sub", result.Winner);
        return (lead, sub, rester);
    }

    private static int XpGained(Creature c) =>
        c.Experience - c.CalculateExperienceForLevel(c.Level);

    // Yields split before the formula: 38 each, not ⌊78 / 2⌋ = 39 (GEN_DIFFERENCES.md → Experience).
    [Fact]
    public async Task TwoParticipants_EachEarnPokeredsSplitYield_XpAndStatExp()
    {
        var (lead, sub, rester) = await TwoParticipantsBeatPidgey();

        Assert.Equal(38, XpGained(lead));
        Assert.Equal(38, XpGained(sub));
        Assert.Equal((20, 22, 20, 17, 28), StatExp(lead));
        Assert.Equal((20, 22, 20, 17, 28), StatExp(sub));
        Assert.Equal(0, XpGained(rester));
        Assert.Equal((0, 0, 0, 0, 0), StatExp(rester));
    }

    // Each fighter: split + the bonus (⌊78 × 0.5⌋ = 39 and the full yield); the bench: the bonus only.
    [Fact]
    public async Task BenchBonus_RidesOnTopOfEachFightersSplit()
    {
        var (lead, sub, rester) = await TwoParticipantsBeatPidgey(benchShare: 0.5);

        Assert.Equal(77, XpGained(lead));
        Assert.Equal(77, XpGained(sub));
        Assert.Equal((60, 67, 60, 52, 84), StatExp(lead));
        Assert.Equal((60, 67, 60, 52, 84), StatExp(sub));
        Assert.Equal(39, XpGained(rester));
        Assert.Equal((40, 45, 40, 35, 56), StatExp(rester));
    }

    // The run multiplier scales each finished per-participant award: round(38 × 2) + ⌊round(78 × 2) × 0.5⌋.
    [Fact]
    public async Task RunMultiplier_ScalesTheSplitAwardAndTheBonus()
    {
        var lead = Striker("Lead", "Slam");
        var sub = Striker("Sub", "Bash");
        var rester = Bench("Rester");
        var party = new Party(lead);
        party.Add(sub);
        party.Add(rester);

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Pidgey())
            .PlayerTurnPlan(1)
            .PlayerUses("Bash")
            .EnemyUses("Poke")
            .RunRules(
                new RunRules
                {
                    XpMultiplierEarly = 2.0,
                    XpMultiplierLate = 2.0,
                    BenchXpShare = 0.5,
                }
            )
            .Seed(1)
            .RunAsync();

        Assert.Equal("Sub", result.Winner);
        Assert.Equal(76 + 78, XpGained(lead));
        Assert.Equal(76 + 78, XpGained(sub));
        Assert.Equal(78, XpGained(rester));
    }

    // BoostExp runs on the already-split award: 38 + ⌊38 / 2⌋ = 57, not ⌊(78 + 39) / 2⌋ = 58.
    [Fact]
    public async Task TwoParticipants_TrainerBattle_BoostTheSplitAward()
    {
        var (lead, sub, _) = await TwoParticipantsBeatPidgey(trainerBattle: true);

        Assert.Equal(57, XpGained(lead));
        Assert.Equal(57, XpGained(sub));
    }

    [Fact]
    public async Task NoSplitProfile_PaysEachParticipantTheWholeAwardAndYield()
    {
        var (lead, sub, _) = await TwoParticipantsBeatPidgey(
            rules: TestAltProfile.Instance.BattleRules
        );

        Assert.Equal(78, XpGained(lead));
        Assert.Equal(78, XpGained(sub));
        Assert.Equal((40, 45, 40, 35, 56), StatExp(lead));
        Assert.Equal((40, 45, 40, 35, 56), StatExp(sub));
    }

    // THE HEADLINE REQUIREMENT: taking the field is what makes you a participant. A creature that fought and was
    // switched back out earns exactly what the creature that happened to land the last hit earns — participants
    // are not ranked by who was standing there when the enemy fainted.
    [Fact]
    public async Task SwitchedOutParticipantEarnsTheSameShareAsTheFinisher()
    {
        var lead = Striker("Lead", "Slam");
        var sub = Striker("Sub", "Bash");
        var rester = Bench("Rester");

        var party = new Party(lead);
        party.Add(sub);
        party.Add(rester);

        int leadBefore = lead.Experience;
        int subBefore = sub.Experience;
        int resterBefore = rester.Experience;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerTurnPlan(1) // turn 1: SWITCH to Sub — Lead fought, then left the field
            .PlayerUses("Bash") // turn 2: Sub finishes the foe
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.5 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Sub", result.Winner);

        int bonus = Bonus(0.5);
        int share = Share(2) + bonus; // the yield split before the formula (Gen 1), plus the bench bonus

        Assert.Equal(share, sub.Experience - subBefore);
        Assert.Equal(share, lead.Experience - leadBefore);
        // …and the finisher is no longer paid the WHOLE award just for being the one left standing.
        Assert.NotEqual(FullAward() + bonus, sub.Experience - subBefore);

        // A member that never took the field is not a participant — it earns only the bench bonus.
        Assert.Equal(bonus, rester.Experience - resterBefore);

        // Exactly one award event per participant (nobody is paid twice — the easy double-pay bug here, since
        // the active creature appears both at the award site and in the participant set), plus one for the
        // never-deployed bench member's innate share. The finisher's drives the on-field XP bar; both the
        // switched-out participant's and the bench member's are flagged so the client logs them WITHOUT moving
        // that bar.
        var xpEvents = result.All<ExperienceGained>();
        Assert.Equal(3, xpEvents.Count);
        Assert.Equal(
            new[] { "Sub", "Lead", "Rester" },
            xpEvents.Select(e => e.CreatureName).ToArray()
        );
        Assert.False(xpEvents[0].OnBench);
        Assert.True(xpEvents[1].OnBench);
        Assert.True(xpEvents[2].OnBench);
        Assert.Equal(share, xpEvents[0].Amount);
        Assert.Equal(share, xpEvents[1].Amount);
        Assert.Equal(bonus, xpEvents[2].Amount); // the bench bonus, off the full award
    }

    // A switched-out participant is paid through a different path than the innate bench share, so its level-up
    // surfacing needs its own guard: the LeveledUp must be attributed to it and flagged off-field, so the client
    // shows that creature's stat panel without dragging the on-field creature's nameplate/XP bar with it.
    [Fact]
    public async Task SwitchedOutParticipantLevelsUpAttributedAndFlaggedOffField()
    {
        var rookie = Striker("Rookie", "Slam", level: 5); // its half-share crosses several thresholds
        var veteran = Striker("Vet", "Bash", level: 80); // finishes; too high for the share to level it

        var party = new Party(rookie);
        party.Add(veteran);

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerTurnPlan(1) // turn 1: SWITCH — Rookie fought, then left the field
            .PlayerUses("Bash") // turn 2: Vet finishes
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.5 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Vet", result.Winner);
        Assert.True(
            rookie.Level > 5,
            "the switched-out participant's split share should have levelled it"
        );

        var levelUps = result.All<LeveledUp>();
        Assert.NotEmpty(levelUps);
        Assert.All(
            levelUps,
            e =>
            {
                Assert.Equal("Rookie", e.CreatureName);
                Assert.True(
                    e.OnBench,
                    "a switched-out participant's level-up must be flagged off-field"
                );
            }
        );

        // …and the roster panel is refreshed, since it is fed only by PartyUpdated snapshots.
        var snapshot = result.All<PartyUpdated>()[^1];
        Assert.Equal(rookie.Level, snapshot.Members.Single(m => m.Name == "Rookie").Level);
    }

    // A fighter out-earns a creature that sat out, even at Easy's 0.75 share.
    [Fact]
    public async Task BenchBonusRidesOnTheSplit_SoAFighterOutEarnsTheBenchEvenAtEasy()
    {
        var lead = Striker("Lead", "Slam");
        var sub = Striker("Sub", "Bash");
        var rester = Bench("Rester");

        var party = new Party(lead);
        party.Add(sub);
        party.Add(rester);

        int subBefore = sub.Experience;
        int resterBefore = rester.Experience;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerTurnPlan(1)
            .PlayerUses("Bash")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.75 }) // the Easy preset
            .Seed(1)
            .RunAsync();

        Assert.Equal("Sub", result.Winner);

        int participantShare = sub.Experience - subBefore;
        int benchShare = rester.Experience - resterBefore;

        Assert.Equal(Share(2) + Bonus(0.75), participantShare);
        Assert.Equal(Bonus(0.75), benchShare);
        Assert.True(participantShare > benchShare, "a fighter must out-earn the bench");
    }

    // A fainted participant earns nothing AND is excluded from the divisor (Gen 1). So the forced faint-switch
    // is never penalised by the split: the survivor is the only LIVE participant and takes the whole award —
    // identical to the behaviour before participation was tracked at all.
    [Fact]
    public async Task FaintedParticipantEarnsNothingAndIsExcludedFromTheDivisor()
    {
        var frail = TestCreatures.Make("Frail", level: 60, hp: 1);
        frail.Attributes.Speed = 300; // acts first, so its scripted move is consumed before the KO
        frail.GrowthRate = GrowthRate.MediumFast;
        frail.Experience = frail.CalculateExperienceForLevel(60);
        frail.AddAttack(
            new Attack("Tap", "")
            {
                Id = 3,
                BaseDamage = 1,
                Accuracy = 100,
            }
        );

        var striker = Striker("Striker", "Slam");
        var party = new Party(frail);
        party.Add(striker);

        int frailBefore = frail.Experience;
        int strikerBefore = striker.Experience;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            // Turn 1: Frail taps, the foe KOs it → forced switch. Turn 2: Striker finishes.
            .PlayerUses("Tap", "Slam")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.5 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Striker", result.Winner);
        Assert.False(frail.IsAlive());

        Assert.Equal(FullAward() + Bonus(0.5), striker.Experience - strikerBefore); // sole LIVE participant ⇒ undivided
        Assert.Equal(frailBefore, frail.Experience); // fainted ⇒ nothing
        Assert.Single(result.All<ExperienceGained>());
    }

    // MUTUAL KO: the enemy-faint check runs BEFORE the player-faint branch, so a finisher that dies on the same
    // turn it wins (here Recoil, applied within the winning move's own execution — Self-Destruct and Struggle
    // recoil reach the same place) arrives at the award site already fainted. It is a fainted participant like
    // any other — it earns nothing and is not counted in the divisor, so the creature that fought and survived
    // takes the award UNDIVIDED. Without the IsAlive() guards this paid the corpse a half share and told the
    // client to fill its XP bar.
    // (Previously built with end-of-turn Burn instead of Recoil — corrected 2026-09-12 alongside the Battle.cs
    // fix for the real Gen 1 rule "if a Pokémon faints, the turn ends there and then": once a KO happens during
    // the action-execution phase, the end-of-turn residual phase no longer runs at all, so a finisher can't be
    // burned to death by its OWN status after already winning the fight that same turn. Recoil still reaches
    // the same "finisher fainted on the winning turn" case because it resolves inside the move's own execution,
    // before that end-of-turn phase is even reached — same as Self-Destruct/Struggle in the real games.)
    [Fact]
    public async Task MutualKo_FaintedFinisherEarnsNothingAndIsExcludedFromTheDivisor()
    {
        var survivor = Striker("Survivor", "Slam"); // fights turn 1, switches out, still standing at the end
        var doomed = Striker("Doomed", "Bash");
        doomed.MoveSet[0].Base.Effect = MoveEffect.Recoil; // same mechanism as Take Down/Double-Edge
        doomed.Attributes.HP = 30; // recoil (¼ of the foe's 400 HP) comfortably exceeds this

        var party = new Party(survivor);
        party.Add(doomed);

        int survivorBefore = survivor.Experience;
        int doomedBefore = doomed.Experience;

        var result = await new BattleScenario()
            .Party(party)
            .Enemy(Foe(hp: 400))
            .PlayerTurnPlan(1) // turn 1: SWITCH — Survivor fought, Doomed comes in
            .PlayerUses("Bash") // turn 2: Doomed wins the fight and recoils to death the same turn
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.5 })
            .Seed(1)
            .RunAsync();

        Assert.False(doomed.IsAlive(), "the finisher must have fainted on the winning turn");
        Assert.True(survivor.IsAlive());

        Assert.Equal(FullAward() + Bonus(0.5), survivor.Experience - survivorBefore); // sole LIVE participant ⇒ undivided
        Assert.Equal(doomedBefore, doomed.Experience); // fainted ⇒ nothing, despite landing the KO

        // …and only the survivor's award is announced. The dead finisher must not emit an on-field
        // ExperienceGained, which would fill the XP bar of a creature that just fainted.
        var xpEvents = result.All<ExperienceGained>();
        Assert.Equal("Survivor", Assert.Single(xpEvents).CreatureName);
        Assert.True(
            xpEvents[0].OnBench,
            "the survivor is off-field here, so its award must not drive the bar"
        );
    }

    // The participant SET gates the split, not the bench share: with the share switched off entirely, a creature
    // that fought is still paid its equal share (only the never-deployed members lose out).
    [Fact]
    public async Task BenchShareOfZero_StillPaysEveryParticipantItsSplitShare()
    {
        var lead = Striker("Lead", "Slam");
        var sub = Striker("Sub", "Bash");
        var rester = Bench("Rester");

        var party = new Party(lead);
        party.Add(sub);
        party.Add(rester);

        int leadBefore = lead.Experience;
        int subBefore = sub.Experience;
        int resterBefore = rester.Experience;

        await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerTurnPlan(1)
            .PlayerUses("Bash")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.0 })
            .Seed(1)
            .RunAsync();

        int share = Share(2);
        Assert.Equal(share, lead.Experience - leadBefore);
        Assert.Equal(share, sub.Experience - subBefore);
        Assert.Equal(resterBefore, rester.Experience); // never took the field, share off ⇒ nothing
    }

    // A party-less Battle has exactly one participant, so the split is a 1-way division = the full award. Pins
    // that every direct single-creature caller (tests, the legacy endless chain) is untouched by this change.
    [Fact]
    public async Task NoPartyWired_TheSoleParticipantStillEarnsTheWholeAward()
    {
        var solo = Striker("Solo", "Slam");
        int before = solo.Experience;

        var result = await new BattleScenario()
            .Player(solo)
            .Enemy(Foe())
            .PlayerUses("Slam")
            .EnemyUses("Poke")
            .Seed(1)
            .RunAsync();

        Assert.Equal("Solo", result.Winner);
        Assert.Equal(FullAward(), solo.Experience - before);
        Assert.Equal(FullAward(), result.All<ExperienceGained>().Single().Amount);
    }

    // Participation is per-BATTLE. This is the regression guard for the trap that ruled out tracking it as a
    // flag on Creature.BattleState: ResetBattleState() only ever reaches the active creature and the enemy, so a
    // benched creature is NEVER reset between battles and a per-creature flag set in battle 1 would still read
    // true in battle 2 — silently paying a participant's share to a creature that never took the field.
    [Fact]
    public async Task ParticipationDoesNotLeakIntoTheNextBattle()
    {
        var lead = Striker("Lead", "Slam");
        var sub = Striker("Sub", "Bash");
        var party = new Party(lead);
        party.Add(sub);

        // Battle 1: Lead fights, switches out, Sub finishes → both participants.
        await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerTurnPlan(1)
            .PlayerUses("Bash")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.25 })
            .Seed(1)
            .RunAsync();

        Assert.Same(sub, party.Lead); // the switch left Sub leading, so it leads battle 2

        int leadBefore = lead.Experience;
        int subBefore = sub.Experience;

        // Battle 2: a FRESH Battle. Sub fights alone; Lead never takes the field.
        var second = await new BattleScenario()
            .Party(party)
            .Enemy(Foe())
            .PlayerUses("Bash")
            .EnemyUses("Poke")
            .RunRules(new RunRules { BenchXpShare = 0.25 })
            .Seed(1)
            .RunAsync();

        Assert.Equal("Sub", second.Winner);

        Assert.Equal(FullAward() + Bonus(0.25), sub.Experience - subBefore); // sole live participant ⇒ undivided
        Assert.Equal(Bonus(0.25), lead.Experience - leadBefore); // bench, not participant
        // The two figures are deliberately distinct (0.25 share ≠ a half split), so a leak can't pass unnoticed.
        Assert.NotEqual(Share(2), lead.Experience - leadBefore);
    }
}

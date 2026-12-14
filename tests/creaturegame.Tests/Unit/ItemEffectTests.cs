using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Unit;

/// <summary>
/// Pure tests of the in-battle item effects (<see cref="ItemEffects"/>) and the <see cref="Bag"/> — no
/// Battle, no DB. Each effect drives a real <see cref="Creature"/> and the resolved Gen-1 item data.
/// </summary>
public class ItemEffectTests
{
    private static Item Item(
        int id,
        string name,
        ItemCategory category,
        int? heal = null,
        bool healsAll = false,
        bool curesAll = false,
        StatusCondition? cured = null,
        int? pp = null,
        bool restoresAllPp = false,
        bool ppAllMoves = false,
        StageStat? boostStat = null,
        int? boostStages = null,
        bool boostsCrit = false,
        bool setsMist = false,
        int? revivePercent = null
    ) =>
        new()
        {
            Id = id,
            Name = name,
            Category = category,
            HealAmount = heal,
            HealsAllHp = healsAll,
            CuresAllStatus = curesAll,
            CuredStatus = cured,
            PpRestoreAmount = pp,
            RestoresAllPp = restoresAllPp,
            RestoresPpAllMoves = ppAllMoves,
            StatBoostStat = boostStat,
            StatBoostStages = boostStages,
            BoostsCrit = boostsCrit,
            SetsMist = setsMist,
            RevivePercent = revivePercent,
        };

    private static Attack Move(string name, int id, int pp = 20) =>
        new()
        {
            Id = id,
            Name = name,
            PowerPointsMax = pp,
            BaseDamage = 40,
        };

    private static (Creature, RecordingEmitter) Apply(
        Item item,
        Creature user,
        int? slot = null,
        IBattleRules? rules = null
    )
    {
        var emitter = new RecordingEmitter();
        var effect = ItemEffects.For(item.Category)!;
        var ctx = new ItemEffectContext
        {
            User = user,
            Item = item,
            TargetMoveSlot = slot,
            Emitter = emitter,
            Rules = rules ?? Gen1BattleRules.Instance,
        };
        Assert.True(effect.CanApply(ctx));
        effect.Apply(ctx);
        return (user, emitter);
    }

    private static bool CanApply(
        Item item,
        Creature user,
        int? slot = null,
        IBattleRules? rules = null
    ) =>
        ItemEffects
            .For(item.Category)!
            .CanApply(
                new ItemEffectContext
                {
                    User = user,
                    Item = item,
                    Rules = rules ?? Gen1BattleRules.Instance,
                    TargetMoveSlot = slot,
                }
            );

    private sealed class RulesWithThreeStages : RulesRefusingNoEffectBoosters
    {
        public override int MaxStatStage => 3;
    }

    private class RulesRefusingNoEffectBoosters : DelegatingBattleRules
    {
        public override bool RepeatFlagItemRefused => true;

        public override bool CappedXItemRefused => true;
    }

    private static Item XAccuracy() =>
        Item(
            61,
            "x-accuracy",
            ItemCategory.BattleStatBoost,
            boostStat: StageStat.Accuracy,
            boostStages: 1
        );

    // Drives an effect against a specific PARTY member instead of the active creature (`User` stays the lead,
    // matching how `ItemAction` always builds the context — the party pick is `TargetPartySlot`, not `User`).
    // Shared across every category now that party-targeting isn't Revive-only.
    private static (Party, RecordingEmitter) ApplyToPartyMember(
        Item item,
        Party party,
        int targetSlot,
        int? moveSlot = null,
        IBattleRules? rules = null
    )
    {
        var emitter = new RecordingEmitter();
        var effect = ItemEffects.For(item.Category)!;
        var ctx = new ItemEffectContext
        {
            User = party.Lead,
            Item = item,
            Rules = rules ?? Gen1BattleRules.Instance,
            Party = party,
            TargetPartySlot = targetSlot,
            TargetMoveSlot = moveSlot,
            Emitter = emitter,
        };
        Assert.True(effect.CanApply(ctx));
        effect.Apply(ctx);
        return (party, emitter);
    }

    private static bool CanApplyToPartyMember(
        Item item,
        Party party,
        int targetSlot,
        int? moveSlot = null,
        IBattleRules? rules = null
    ) =>
        ItemEffects
            .For(item.Category)!
            .CanApply(
                new ItemEffectContext
                {
                    User = party.Lead,
                    Item = item,
                    Rules = rules ?? Gen1BattleRules.Instance,
                    Party = party,
                    TargetPartySlot = targetSlot,
                    TargetMoveSlot = moveSlot,
                }
            );

    // A lead + one living bench member, both full HP/healthy — the fixture for "does this category actually
    // act on the picked member, not the active one" tests.
    private static Party PartyWithLivingBench(int leadHp = 200, int benchHp = 200)
    {
        var party = new Party(TestCreatures.Make("Lead", hp: leadHp));
        party.Add(TestCreatures.Make("Bench", hp: benchHp));
        return party;
    }

    // ── Bag ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Bag_AddCountConsume()
    {
        var bag = new Bag();
        Assert.False(bag.Has(7));
        bag.Add(7, 2);
        Assert.Equal(2, bag.Count(7));
        Assert.True(bag.Consume(7));
        Assert.Equal(1, bag.Count(7));
        Assert.True(bag.Consume(7));
        Assert.Equal(0, bag.Count(7));
        Assert.False(bag.Consume(7)); // nothing left
    }

    // ── Registry ────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(ItemCategory.Healing)]
    [InlineData(ItemCategory.StatusCure)]
    [InlineData(ItemCategory.PpRestore)]
    [InlineData(ItemCategory.BattleStatBoost)]
    [InlineData(ItemCategory.Revive)] // now targets a fainted party member
    public void Registry_HasEffectForInScopeCategories(ItemCategory category) =>
        Assert.NotNull(ItemEffects.For(category));

    [Theory]
    [InlineData(ItemCategory.Ball)] // catch — deferred
    [InlineData(ItemCategory.Other)]
    public void Registry_NoEffectForDeferredCategories(ItemCategory category) =>
        Assert.Null(ItemEffects.For(category));

    // ── Healing ─────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Potion_RestoresFixedHp()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Attributes.ReceiveDamage(80); // HP 120
        var (user, em) = Apply(Item(17, "potion", ItemCategory.Healing, heal: 20), c);

        Assert.Equal(140, user.Attributes.HP);
        Assert.Equal(20, em.Of<Healed>().Single().HealAmount);
    }

    [Fact]
    public void Potion_AtFullHp_HasNoEffect()
    {
        var c = TestCreatures.Make(hp: 200); // full
        Assert.False(CanApply(Item(17, "potion", ItemCategory.Healing, heal: 20), c));
    }

    [Fact]
    public void Potion_OverhealCapsAtMax()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Attributes.ReceiveDamage(5); // HP 195
        var (user, em) = Apply(Item(17, "potion", ItemCategory.Healing, heal: 20), c);

        Assert.Equal(200, user.Attributes.HP);
        Assert.Equal(5, em.Of<Healed>().Single().HealAmount); // reports actual restored, not 20
    }

    [Fact]
    public void MaxPotion_RestoresToFull()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Attributes.ReceiveDamage(150); // HP 50
        var (user, _) = Apply(Item(24, "max-potion", ItemCategory.Healing, healsAll: true), c);
        Assert.Equal(200, user.Attributes.HP);
    }

    [Fact]
    public void FullRestore_HealsAndCuresStatus()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Attributes.ReceiveDamage(100);
        c.Battle.Status = StatusCondition.Poison;
        var (user, em) = Apply(
            Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true),
            c
        );

        Assert.Equal(200, user.Attributes.HP);
        Assert.Equal(StatusCondition.None, user.Battle.Status);
        Assert.Equal(StatusCondition.Poison, em.Of<StatusCleared>().Single().WasStatus);
    }

    [Fact]
    public void FullRestore_AtFullHpWithAStatus_CuresItWithoutAHealedEvent()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Battle.Status = StatusCondition.Paralysis;
        var item = Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true);

        var (user, em) = Apply(item, c);

        Assert.Equal(StatusCondition.None, user.Battle.Status);
        Assert.Equal(StatusCondition.Paralysis, em.Of<StatusCleared>().Single().WasStatus);
        Assert.False(em.Of<Healed>().Any());
    }

    [Fact]
    public void FullRestore_AtFullHpWithNoStatus_HasNoEffect() =>
        Assert.False(
            CanApply(
                Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true),
                TestCreatures.Make(hp: 200)
            )
        );

    [Fact]
    public void Potion_AtFullHpWithAStatus_HasNoEffect()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Battle.Status = StatusCondition.Poison;
        Assert.False(CanApply(Item(17, "potion", ItemCategory.Healing, heal: 20), c));
    }

    [Fact]
    public void FullRestore_OnAFaintedCreatureWithAStatus_HasNoEffect()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Attributes.ReceiveDamage(200);
        c.Battle.Status = StatusCondition.Poison;
        Assert.False(
            CanApply(
                Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true),
                c
            )
        );
    }

    [Fact]
    public void FullRestore_AtFullHp_ResetsTheToxicCounter()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Battle.Status = StatusCondition.BadPoison;
        c.Battle.ToxicCounter = 4;

        var (user, _) = Apply(
            Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true),
            c
        );

        Assert.Equal(StatusCondition.None, user.Battle.Status);
        Assert.Equal(1, user.Battle.ToxicCounter);
    }

    [Fact]
    public void FullRestore_AtFullHp_ClearsTheSleepCounter()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Battle.Status = StatusCondition.Sleep;
        c.Battle.SleepTurns = 3;

        var (user, _) = Apply(
            Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true),
            c
        );

        Assert.Equal(StatusCondition.None, user.Battle.Status);
        Assert.Equal(0, user.Battle.SleepTurns);
    }

    [Fact]
    public void Potion_OnBenchMember_HealsThatMemberNotTheActiveOne()
    {
        var party = PartyWithLivingBench(leadHp: 200, benchHp: 200);
        party.Members[1].Attributes.ReceiveDamage(80); // bench HP 120; lead stays full
        var (p, em) = ApplyToPartyMember(
            Item(17, "potion", ItemCategory.Healing, heal: 20),
            party,
            targetSlot: 1
        );

        Assert.Equal(140, p.Members[1].Attributes.HP); // bench healed
        Assert.Equal(200, p.Lead.Attributes.HP); // active creature untouched
        Assert.Equal("Bench", em.Of<Healed>().Single().CreatureName);
    }

    [Fact]
    public void Potion_OnFaintedBenchMember_HasNoEffect()
    {
        var party = PartyWithLivingBench();
        party.Members[1].Attributes.ReceiveDamage(200); // faint it
        Assert.False(
            CanApplyToPartyMember(
                Item(17, "potion", ItemCategory.Healing, heal: 20),
                party,
                targetSlot: 1
            )
        );
    }

    // ── Status cures ────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Antidote_CuresPoison()
    {
        var c = TestCreatures.Make();
        c.Battle.Status = StatusCondition.Poison;
        var (user, em) = Apply(
            Item(18, "antidote", ItemCategory.StatusCure, cured: StatusCondition.Poison),
            c
        );
        Assert.Equal(StatusCondition.None, user.Battle.Status);
        Assert.Equal(StatusCondition.Poison, em.Of<StatusCleared>().Single().WasStatus);
    }

    [Fact]
    public void Antidote_AlsoCuresBadPoison()
    {
        var c = TestCreatures.Make();
        c.Battle.Status = StatusCondition.BadPoison;
        c.Battle.ToxicCounter = 4;
        var (user, _) = Apply(
            Item(18, "antidote", ItemCategory.StatusCure, cured: StatusCondition.Poison),
            c
        );
        Assert.Equal(StatusCondition.None, user.Battle.Status);
        Assert.Equal(1, user.Battle.ToxicCounter); // escalation reset
    }

    [Fact]
    public void Antidote_OnWrongStatus_HasNoEffect()
    {
        var c = TestCreatures.Make();
        c.Battle.Status = StatusCondition.Burn;
        Assert.False(
            CanApply(
                Item(18, "antidote", ItemCategory.StatusCure, cured: StatusCondition.Poison),
                c
            )
        );
    }

    [Fact]
    public void Awakening_CuresSleepAndResetsCounter()
    {
        var c = TestCreatures.Make();
        c.Battle.Status = StatusCondition.Sleep;
        c.Battle.SleepTurns = 3;
        var (user, _) = Apply(
            Item(21, "awakening", ItemCategory.StatusCure, cured: StatusCondition.Sleep),
            c
        );
        Assert.Equal(StatusCondition.None, user.Battle.Status);
        Assert.Equal(0, user.Battle.SleepTurns);
    }

    [Fact]
    public void FullHeal_CuresAnyStatus()
    {
        var c = TestCreatures.Make();
        c.Battle.Status = StatusCondition.Paralysis;
        var (user, _) = Apply(Item(27, "full-heal", ItemCategory.StatusCure, curesAll: true), c);
        Assert.Equal(StatusCondition.None, user.Battle.Status);
    }

    [Fact]
    public void StatusCure_WithNoStatus_HasNoEffect()
    {
        var c = TestCreatures.Make(); // healthy
        Assert.False(CanApply(Item(27, "full-heal", ItemCategory.StatusCure, curesAll: true), c));
    }

    [Fact]
    public void Antidote_OnBenchMember_CuresThatMembersStatusNotTheActiveOnes()
    {
        var party = PartyWithLivingBench();
        party.Lead.Battle.Status = StatusCondition.Poison;
        party.Members[1].Battle.Status = StatusCondition.Poison;
        var (p, _) = ApplyToPartyMember(
            Item(18, "antidote", ItemCategory.StatusCure, cured: StatusCondition.Poison),
            party,
            targetSlot: 1
        );

        Assert.Equal(StatusCondition.None, p.Members[1].Battle.Status); // cured
        Assert.Equal(StatusCondition.Poison, p.Lead.Battle.Status); // active creature untouched
    }

    [Fact]
    public void Antidote_OnBenchMember_AlsoClearsItsCarriedStatus_SoTheAilmentCannotReApplyOnSwitchIn()
    {
        // A switched-out member holds its ailment in BOTH Battle.Status and the persisted CarriedStatus; the
        // switch-in re-applies CarriedStatus, so curing only the former resurrects the poison.
        var party = PartyWithLivingBench();
        party.Members[1].Battle.Status = StatusCondition.Poison;
        party.Members[1].CarriedStatus = new CarriedStatus(StatusCondition.Poison, 0);
        party.Lead.CarriedStatus = new CarriedStatus(StatusCondition.Paralysis, 0);

        var (p, _) = ApplyToPartyMember(
            Item(18, "antidote", ItemCategory.StatusCure, cured: StatusCondition.Poison),
            party,
            targetSlot: 1
        );

        Assert.Null(p.Members[1].CarriedStatus);
        Assert.Equal(StatusCondition.Paralysis, p.Lead.CarriedStatus?.Status); // other members untouched
    }

    [Fact]
    public void FullRestore_AlsoClearsTheCarriedStatus()
    {
        var c = TestCreatures.Make(hp: 200);
        c.Attributes.ReceiveDamage(100);
        c.Battle.Status = StatusCondition.Poison;
        c.CarriedStatus = new CarriedStatus(StatusCondition.Poison, 0); // Gen 1 carries Toxic out as Poison

        var (user, _) = Apply(
            Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true),
            c
        );

        Assert.Null(user.CarriedStatus);
    }

    [Fact]
    public void Antidote_OnFaintedBenchMember_HasNoEffect()
    {
        var party = PartyWithLivingBench();
        party.Members[1].Battle.Status = StatusCondition.Poison;
        party.Members[1].Attributes.ReceiveDamage(200); // faint it
        Assert.False(
            CanApplyToPartyMember(
                Item(18, "antidote", ItemCategory.StatusCure, cured: StatusCondition.Poison),
                party,
                targetSlot: 1
            )
        );
    }

    private static readonly Item[] CureItems =
    [
        Item(18, "antidote", ItemCategory.StatusCure, cured: StatusCondition.Poison),
        Item(19, "burn-heal", ItemCategory.StatusCure, cured: StatusCondition.Burn),
        Item(20, "ice-heal", ItemCategory.StatusCure, cured: StatusCondition.Freeze),
        Item(21, "awakening", ItemCategory.StatusCure, cured: StatusCondition.Sleep),
        Item(22, "paralyze-heal", ItemCategory.StatusCure, cured: StatusCondition.Paralysis),
        Item(23, "full-restore", ItemCategory.Healing, healsAll: true, curesAll: true),
        Item(27, "full-heal", ItemCategory.StatusCure, curesAll: true),
        Item(17, "potion", ItemCategory.Healing, heal: 20),
    ];

    private static string[] ItemsCuring(StatusCondition status, IBattleRules rules) =>
        [
            .. CureItems
                .Where(item =>
                {
                    var target = TestCreatures.Make(hp: 200);
                    target.Battle.Status = status;
                    var ctx = new ItemEffectContext
                    {
                        User = target,
                        Item = item,
                        Rules = rules,
                    };
                    var effect = ItemEffects.For(item.Category)!;
                    if (effect.CanApply(ctx))
                        effect.Apply(ctx);
                    return target.Battle.Status != status;
                })
                .Select(item => item.Name!),
        ];

    [Theory]
    [InlineData(StatusCondition.Poison, "antidote")]
    [InlineData(StatusCondition.BadPoison, "antidote")]
    [InlineData(StatusCondition.Burn, "burn-heal")]
    [InlineData(StatusCondition.Freeze, "ice-heal")]
    [InlineData(StatusCondition.Sleep, "awakening")]
    [InlineData(StatusCondition.Paralysis, "paralyze-heal")]
    public void EachStatus_IsCuredByItsOwnItemAndTheCureAllItemsOnly(
        StatusCondition status,
        string own
    ) =>
        Assert.Equal(
            [own, "full-restore", "full-heal"],
            ItemsCuring(status, Gen1BattleRules.Instance)
        );

    [Fact]
    public void WhatACureItemClears_FollowsTheRules() =>
        Assert.Empty(ItemsCuring(StatusCondition.BadPoison, TestAltProfile.Instance.BattleRules));

    // pokered's medicine never reads the confusion bit (item_effects.asm:868-913, :1153-1176).
    [Theory]
    [InlineData("full-heal", 200, false, false)]
    [InlineData("full-restore", 200, false, false)]
    [InlineData("full-restore", 100, false, false)]
    [InlineData("full-heal", 200, true, true)]
    [InlineData("full-restore", 200, true, true)]
    [InlineData("full-restore", 100, true, true)]
    [InlineData("antidote", 200, true, false)]
    public void ACureAllItem_CuresConfusionOnlyWhereTheRulesSaySo(
        string name,
        int hp,
        bool curesConfusion,
        bool cured
    )
    {
        var user = TestCreatures.Make("Lead", hp: 200);
        user.Attributes.HP = hp;
        user.Battle.ConfusedTurns = 3;
        var item = CureItems.Single(i => i.Name == name);
        IBattleRules rules = curesConfusion ? new RulesCuringConfusion() : Gen1BattleRules.Instance;

        bool usable = CanApply(item, user, rules: rules);
        Assert.Equal(cured || hp < 200, usable);
        if (!usable)
            return;
        var (_, em) = Apply(item, user, rules: rules);

        Assert.Equal(cured ? 0 : 3, user.Battle.ConfusedTurns);
        Assert.Equal(cured ? 1 : 0, em.Of<ConfusionCleared>().Count());
    }

    [Fact]
    public void ACureAllItemOnABenchedMember_NeverCuresConfusion()
    {
        var party = PartyWithLivingBench();
        party.Members[1].Battle.ConfusedTurns = 3;

        Assert.False(
            CanApplyToPartyMember(
                Item(27, "full-heal", ItemCategory.StatusCure, curesAll: true),
                party,
                targetSlot: 1,
                rules: new RulesCuringConfusion()
            )
        );
    }

    private sealed class RulesCuringConfusion : DelegatingBattleRules
    {
        public override bool CureAllItemCuresConfusion => true;
    }

    // ── Who an item may target ──────────────────────────────────────────────────────────────────

    private sealed class RulesTargeting(ItemTarget target) : DelegatingBattleRules
    {
        public override ItemTarget ItemTargetFor(ItemCategory category) => target;
    }

    public static TheoryData<ItemCategory> PartyItemCategories =>
        [
            ItemCategory.Healing,
            ItemCategory.StatusCure,
            ItemCategory.PpRestore,
            ItemCategory.Revive,
        ];

    [Theory]
    [MemberData(nameof(PartyItemCategories))]
    public void WhomAnItemMayTarget_FollowsTheRules(ItemCategory category)
    {
        var item = Item(
            1,
            "item",
            category,
            heal: 20,
            cured: StatusCondition.Poison,
            pp: 10,
            ppAllMoves: true,
            revivePercent: 50
        );

        bool Allowed(ItemTarget target, bool fainted)
        {
            var party = PartyWithLivingBench();
            var bench = party.Members[1];
            bench.AddAttack(Move("ember", 2, pp: 25));
            bench.MoveSet[0].PowerPointsCurrent = 5;
            bench.Battle.Status = StatusCondition.Poison;
            bench.Attributes.HP = fainted ? 0 : 50;
            return CanApplyToPartyMember(
                item,
                party,
                targetSlot: 1,
                rules: new RulesTargeting(target)
            );
        }

        Assert.Equal(
            (true, false),
            (Allowed(ItemTarget.LivingMember, false), Allowed(ItemTarget.LivingMember, true))
        );
        Assert.Equal(
            (false, true),
            (Allowed(ItemTarget.FaintedMember, false), Allowed(ItemTarget.FaintedMember, true))
        );
        Assert.Equal(
            (true, true),
            (Allowed(ItemTarget.AnyMember, false), Allowed(ItemTarget.AnyMember, true))
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABoosterReachesTheBenchOnlyWhereTheRulesLetItTargetAMember(bool allowed)
    {
        var party = PartyWithLivingBench();

        var (_, em) = ApplyToPartyMember(
            Item(
                57,
                "x-attack",
                ItemCategory.BattleStatBoost,
                boostStat: StageStat.Attack,
                boostStages: 1
            ),
            party,
            targetSlot: 1,
            rules: allowed ? new RulesTargeting(ItemTarget.LivingMember) : null
        );

        Assert.Equal(allowed ? 0 : 1, party.Lead.Battle.Stages.Attack);
        Assert.Equal(allowed ? 1 : 0, party.Members[1].Battle.Stages.Attack);
        Assert.Equal(
            allowed ? party.Members[1].Name : party.Lead.Name,
            em.Of<StatStageChanged>().Single().CreatureName
        );
    }

    // ── PP restore ──────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Ether_RestoresOneMove()
    {
        var c = TestCreatures.Make();
        c.AddAttack(Move("tackle", 1, pp: 35));
        c.AddAttack(Move("growl", 2, pp: 40));
        c.MoveSet[0].PowerPointsCurrent = 5;
        c.MoveSet[1].PowerPointsCurrent = 10;

        var (user, em) = Apply(Item(38, "ether", ItemCategory.PpRestore, pp: 10), c, slot: 0);

        Assert.Equal(15, user.MoveSet[0].PowerPointsCurrent); // +10
        Assert.Equal(10, user.MoveSet[1].PowerPointsCurrent); // untouched
        Assert.Equal("tackle", em.Of<PpRestored>().Single().MoveName);
    }

    [Fact]
    public void Ether_OnFullMove_HasNoEffect()
    {
        var c = TestCreatures.Make();
        c.AddAttack(Move("tackle", 1, pp: 35)); // full
        Assert.False(CanApply(Item(38, "ether", ItemCategory.PpRestore, pp: 10), c, slot: 0));
    }

    [Fact]
    public void Ether_OnBenchMember_RestoresThatMembersMoveNotTheActiveOnes()
    {
        var party = PartyWithLivingBench();
        party.Lead.AddAttack(Move("tackle", 1, pp: 35));
        party.Lead.MoveSet[0].PowerPointsCurrent = 5;
        party.Members[1].AddAttack(Move("ember", 2, pp: 25));
        party.Members[1].MoveSet[0].PowerPointsCurrent = 5;

        var (p, em) = ApplyToPartyMember(
            Item(38, "ether", ItemCategory.PpRestore, pp: 10),
            party,
            targetSlot: 1,
            moveSlot: 0
        );

        Assert.Equal(15, p.Members[1].MoveSet[0].PowerPointsCurrent); // bench move restored (+10)
        Assert.Equal(5, p.Lead.MoveSet[0].PowerPointsCurrent); // active creature's move untouched
        Assert.Equal("ember", em.Of<PpRestored>().Single().MoveName);
    }

    // pokered's ItemUsePPRestore has no faint check (item_effects.asm:1954-2128).
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APpItemOnAFaintedBenchMember_RestoresItsPp(bool allMoves)
    {
        var party = PartyWithLivingBench();
        party.Members[1].AddAttack(Move("ember", 2, pp: 25));
        party.Members[1].MoveSet[0].PowerPointsCurrent = 5;
        party.Members[1].Attributes.ReceiveDamage(200);

        ApplyToPartyMember(
            Item(38, "ether", ItemCategory.PpRestore, pp: 10, ppAllMoves: allMoves),
            party,
            targetSlot: 1,
            moveSlot: allMoves ? null : 0
        );

        Assert.Equal(15, party.Members[1].MoveSet[0].PowerPointsCurrent);
        Assert.False(party.Members[1].IsAlive());
    }

    [Fact]
    public void Elixir_RestoresAllMoves()
    {
        var c = TestCreatures.Make();
        c.AddAttack(Move("tackle", 1, pp: 35));
        c.AddAttack(Move("growl", 2, pp: 40));
        c.MoveSet[0].PowerPointsCurrent = 5;
        c.MoveSet[1].PowerPointsCurrent = 0;

        var (user, em) = Apply(
            Item(40, "elixir", ItemCategory.PpRestore, pp: 10, ppAllMoves: true),
            c
        );

        Assert.Equal(15, user.MoveSet[0].PowerPointsCurrent);
        Assert.Equal(10, user.MoveSet[1].PowerPointsCurrent);
        Assert.Equal(2, em.Of<PpRestored>().Count());
    }

    [Fact]
    public void MaxElixir_RestoresAllMovesToFull()
    {
        var c = TestCreatures.Make();
        c.AddAttack(Move("tackle", 1, pp: 35));
        c.AddAttack(Move("growl", 2, pp: 40));
        c.MoveSet[0].PowerPointsCurrent = 1;
        c.MoveSet[1].PowerPointsCurrent = 2;

        var (user, _) = Apply(
            Item(41, "max-elixir", ItemCategory.PpRestore, restoresAllPp: true, ppAllMoves: true),
            c
        );

        Assert.Equal(35, user.MoveSet[0].PowerPointsCurrent);
        Assert.Equal(40, user.MoveSet[1].PowerPointsCurrent);
    }

    // ── X-items ─────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void XAttack_RaisesAttackStage()
    {
        var c = TestCreatures.Make();
        var (user, em) = Apply(
            Item(
                57,
                "x-attack",
                ItemCategory.BattleStatBoost,
                boostStat: StageStat.Attack,
                boostStages: 1
            ),
            c
        );

        Assert.Equal(1, user.Battle.Stages.Attack);
        var ev = em.Of<StatStageChanged>().Single();
        Assert.Equal("Attack", ev.Stat);
        Assert.Equal(1, ev.NewStage);
    }

    private static Item XAttack() =>
        Item(
            57,
            "x-attack",
            ItemCategory.BattleStatBoost,
            boostStat: StageStat.Attack,
            boostStages: 1
        );

    [Fact]
    public void XItem_AtMaxStage_UnderGen1_IsSpentAndNothingHappens()
    {
        var c = TestCreatures.Make();
        c.Battle.Stages.RaiseAttack(6);
        Assert.True(CanApply(XAttack(), c), "Gen 1 spends the item rather than refusing it");

        var (user, em) = Apply(XAttack(), c);

        Assert.Equal(6, user.Battle.Stages.Attack);
        Assert.Empty(em.Of<StatStageChanged>());
        Assert.Equal(user.Name, em.Of<ButNothingHappened>().Single().CreatureName);
    }

    [Fact]
    public void XItem_OnAStatAlreadyAt999_UnderGen1_IsSpentAndNothingHappens()
    {
        // pokered ItemUseXStat runs StatModifierUpEffect, whose .checkIf999 refuses 500 × 2 capped at 999.
        var c = TestCreatures.Make(attack: 500);
        c.Battle.Stages.RaiseAttack(2);
        Assert.True(CanApply(XAttack(), c), "Gen 1 spends the item rather than refusing it");

        var (user, em) = Apply(XAttack(), c);

        Assert.Equal(2, user.Battle.Stages.Attack);
        Assert.Empty(em.Of<StatStageChanged>());
        Assert.Equal(user.Name, em.Of<ButNothingHappened>().Single().CreatureName);
    }

    [Fact]
    public void XItem_BelowMaxStage_UnderRulesThatRefuseCapped_IsAccepted()
    {
        var c = TestCreatures.Make();
        c.Battle.Stages.RaiseAttack(5);
        Assert.True(CanApply(XAttack(), c, rules: new RulesRefusingNoEffectBoosters()));
    }

    [Fact]
    public void DireHit_FirstUse_UnderRulesThatRefuseARepeat_IsAccepted() =>
        Assert.True(
            CanApply(
                Item(56, "dire-hit", ItemCategory.BattleStatBoost, boostsCrit: true),
                TestCreatures.Make(),
                rules: new RulesRefusingNoEffectBoosters()
            )
        );

    [Fact]
    public void XItem_AtMaxStage_UnderRulesThatRefuseIt_IsRefused()
    {
        var c = TestCreatures.Make();
        c.Battle.Stages.RaiseAttack(6);
        Assert.False(CanApply(XAttack(), c, rules: new RulesRefusingNoEffectBoosters()));
    }

    [Fact]
    public void XItem_ReadsTheStageLimitFromTheRules()
    {
        var c = TestCreatures.Make();
        c.Battle.Stages.RaiseAttack(3);

        Assert.False(CanApply(XAttack(), c, rules: new RulesWithThreeStages()));
        var (user, _) = Apply(XAttack(), c, rules: TestAltProfile.Instance.BattleRules);
        Assert.Equal(3, user.Battle.Stages.Attack);
    }

    private sealed class RulesAnnouncingBoosterEffects : DelegatingBattleRules
    {
        public override bool BoosterItemAnnouncesEffect => true;
    }

    [Fact]
    public void DireHit_UnderGen1_SetsFocusEnergySilently()
    {
        var (user, em) = Apply(
            Item(56, "dire-hit", ItemCategory.BattleStatBoost, boostsCrit: true),
            TestCreatures.Make()
        );

        Assert.True(user.Battle.HasFocusEnergy);
        Assert.Empty(em.Of<FocusEnergyApplied>());
    }

    [Fact]
    public void DireHit_UnderRulesThatAnnounceIt_EmitsFocusEnergyApplied()
    {
        var (user, em) = Apply(
            Item(56, "dire-hit", ItemCategory.BattleStatBoost, boostsCrit: true),
            TestCreatures.Make(),
            rules: new RulesAnnouncingBoosterEffects()
        );

        Assert.Equal(user.Name, em.Of<FocusEnergyApplied>().Single().CreatureName);
    }

    [Fact]
    public void DireHit_WhenAlreadyFocused_UnderGen1_IsSpentWithNoEffect()
    {
        var c = TestCreatures.Make();
        c.Battle.HasFocusEnergy = true;

        var (user, em) = Apply(
            Item(56, "dire-hit", ItemCategory.BattleStatBoost, boostsCrit: true),
            c
        );

        Assert.True(user.Battle.HasFocusEnergy);
        Assert.Empty(em.Of<FocusEnergyApplied>());
    }

    [Fact]
    public void DireHit_WhenAlreadyFocused_UnderRulesThatRefuseIt_IsRefused()
    {
        var c = TestCreatures.Make();
        c.Battle.HasFocusEnergy = true;
        Assert.False(
            CanApply(
                Item(56, "dire-hit", ItemCategory.BattleStatBoost, boostsCrit: true),
                c,
                rules: new RulesRefusingNoEffectBoosters()
            )
        );
    }

    [Fact]
    public void DireHit_WhenAlreadyFocused_UnderRulesThatAnnounceIt_EmitsNothing()
    {
        var c = TestCreatures.Make();
        c.Battle.HasFocusEnergy = true;

        var (_, em) = Apply(
            Item(56, "dire-hit", ItemCategory.BattleStatBoost, boostsCrit: true),
            c,
            rules: new RulesAnnouncingBoosterEffects()
        );

        Assert.Empty(em.Of<FocusEnergyApplied>());
    }

    [Fact]
    public void GuardSpec_WhenAlreadyMisted_UnderRulesThatAnnounceIt_EmitsNothing()
    {
        var c = TestCreatures.Make();
        c.Battle.HasMist = true;

        var (_, em) = Apply(
            Item(55, "guard-spec", ItemCategory.BattleStatBoost, setsMist: true),
            c,
            rules: new RulesAnnouncingBoosterEffects()
        );

        Assert.Empty(em.Of<MistApplied>());
    }

    [Fact]
    public void GuardSpec_UnderGen1_SetsMistSilently()
    {
        var (user, em) = Apply(
            Item(55, "guard-spec", ItemCategory.BattleStatBoost, setsMist: true),
            TestCreatures.Make()
        );

        Assert.True(user.Battle.HasMist);
        Assert.Empty(em.Of<MistApplied>());
    }

    [Fact]
    public void GuardSpec_UnderRulesThatAnnounceIt_EmitsMistApplied()
    {
        var (user, em) = Apply(
            Item(55, "guard-spec", ItemCategory.BattleStatBoost, setsMist: true),
            TestCreatures.Make(),
            rules: new RulesAnnouncingBoosterEffects()
        );

        Assert.Equal(user.Name, em.Of<MistApplied>().Single().CreatureName);
    }

    [Fact]
    public void GuardSpec_WhenAlreadyMisted_UnderGen1_IsSpentWithNoEffect()
    {
        var c = TestCreatures.Make();
        c.Battle.HasMist = true;

        var (user, em) = Apply(
            Item(55, "guard-spec", ItemCategory.BattleStatBoost, setsMist: true),
            c
        );

        Assert.True(user.Battle.HasMist);
        Assert.Empty(em.Of<MistApplied>());
    }

    [Fact]
    public void GuardSpec_WhenAlreadyMisted_UnderRulesThatRefuseIt_IsRefused()
    {
        var c = TestCreatures.Make();
        c.Battle.HasMist = true;
        Assert.False(
            CanApply(
                Item(55, "guard-spec", ItemCategory.BattleStatBoost, setsMist: true),
                c,
                rules: new RulesRefusingNoEffectBoosters()
            )
        );
    }

    [Fact]
    public void XAccuracy_UnderGen1Rules_SetsTheBypassFlagInsteadOfRaisingTheStage()
    {
        var (user, em) = Apply(XAccuracy(), TestCreatures.Make());

        Assert.True(user.Battle.UsingXAccuracy);
        Assert.Equal(0, user.Battle.Stages.Accuracy);
        Assert.Empty(em.Of<StatStageChanged>());
    }

    [Fact]
    public void XAccuracy_UnderGen1Rules_WhenAlreadySet_StillApplies()
    {
        var c = TestCreatures.Make();
        c.Battle.UsingXAccuracy = true;
        Assert.True(CanApply(XAccuracy(), c));
    }

    [Fact]
    public void XAccuracy_WhenAlreadySet_UnderRulesThatRefuseARepeat_IsRefused()
    {
        var c = TestCreatures.Make();
        c.Battle.UsingXAccuracy = true;
        Assert.False(CanApply(XAccuracy(), c, rules: new RulesRefusingNoEffectBoosters()));
    }

    [Fact]
    public void XAccuracy_UnderRulesWithoutTheBypass_RaisesTheAccuracyStage()
    {
        var (user, em) = Apply(
            XAccuracy(),
            TestCreatures.Make(),
            rules: TestAltProfile.Instance.BattleRules
        );

        Assert.False(user.Battle.UsingXAccuracy);
        Assert.Equal(1, user.Battle.Stages.Accuracy);
        Assert.Equal("Accuracy", em.Of<StatStageChanged>().Single().Stat);
    }

    [Fact]
    public void XAccuracyFlag_ClearsOnThePerBattleReset()
    {
        var (user, _) = Apply(XAccuracy(), TestCreatures.Make());

        user.ResetBattleState();

        Assert.False(user.Battle.UsingXAccuracy);
    }

    // ── Revive (targets a fainted PARTY member, not the active creature) ──────────────────────────

    // Revive resolves against Party + TargetPartySlot rather than User, so it gets its own harness.
    private static (Party, RecordingEmitter) ApplyRevive(Item item, Party party, int slot)
    {
        var emitter = new RecordingEmitter();
        var effect = ItemEffects.For(item.Category)!;
        var ctx = new ItemEffectContext
        {
            User = party.Lead,
            Item = item,
            Rules = Gen1BattleRules.Instance,
            Party = party,
            TargetPartySlot = slot,
            Emitter = emitter,
        };
        Assert.True(effect.CanApply(ctx));
        effect.Apply(ctx);
        return (party, emitter);
    }

    private static bool CanApplyRevive(Item item, Party? party, int? slot) =>
        ItemEffects
            .For(item.Category)!
            .CanApply(
                new ItemEffectContext
                {
                    User = party?.Lead ?? TestCreatures.Make(),
                    Item = item,
                    Rules = Gen1BattleRules.Instance,
                    Party = party,
                    TargetPartySlot = slot,
                }
            );

    private static Item Revive50(int id = 62) =>
        Item(id, "revive", ItemCategory.Revive, revivePercent: 50);

    /// <summary>A synthetic 100%-revive item. No Gen 1 item has this value — the only full revive is Max Revive,
    /// which is Gen 2 and is deliberately absent from the catalog (see
    /// <c>ItemImportTests.Gen1BattleItemNames_ExcludesMaxRevive_TheItemsCatalogIsOneGenerationsContent</c>). It is
    /// kept as a fixture because the point of the test below is that <c>ReviveItemEffect</c> is driven by
    /// <c>RevivePercent</c> generically rather than hardcoding Gen 1's half — which is what lets a later
    /// generation's full revive be pure data.</summary>
    private static Item RevivePercent100(int id = 63) =>
        Item(id, "test-full-revive", ItemCategory.Revive, revivePercent: 100);

    // Builds a party whose LEAD is a live starter and whose bench member is fainted (HP 0). The revive targets
    // the bench member at slot 1, so the active creature (slot 0 / lead) is deliberately untouched.
    private static Party PartyWithFaintedBench(int benchMaxHp = 200)
    {
        var party = new Party(TestCreatures.Make("Lead"));
        var bench = TestCreatures.Make("Bench", hp: benchMaxHp);
        bench.Attributes.ReceiveDamage(benchMaxHp); // faint it
        party.Add(bench);
        return party;
    }

    [Fact]
    public void Revive_RestoresFaintedMemberToHalfMaxHp()
    {
        var party = PartyWithFaintedBench(benchMaxHp: 200);
        var (p, em) = ApplyRevive(Revive50(), party, slot: 1);

        var bench = p.Members[1];
        Assert.True(bench.IsAlive());
        Assert.Equal(100, bench.Attributes.HP);
        var ev = em.Of<Revived>().Single();
        Assert.Equal("Bench", ev.CreatureName);
        Assert.Equal(100, ev.HpAfter);
    }

    [Theory]
    [InlineData(false, 20)]
    [InlineData(true, 21)]
    public void Revive_RoundsHalfOfAnOddMaxHpDownUnlessTheRulesSayNot(bool alt, int expected)
    {
        var party = new Party(TestCreatures.Make("Lead"));
        var bench = TestCreatures.Make("Bench", hp: 41);
        bench.Attributes.ReceiveDamage(41);
        party.Add(bench);

        ApplyToPartyMember(
            Revive50(),
            party,
            targetSlot: 1,
            rules: alt ? TestAltProfile.Instance.BattleRules : null
        );

        Assert.Equal(expected, party.Members[1].Attributes.HP);
    }

    [Fact]
    public void Revive_BringsTheMemberBackStatusless()
    {
        // A member that fainted WHILE afflicted (the common way — burn/poison chip) comes back clean (Gen 1):
        // both the transient battle status and any carried status are cleared. (The emitted roster snapshot
        // showing this clean state is covered at the ItemAction/Battle level, not here — see
        // ItemActionBattleTests.UsingRevive_RestoresAFaintedBenchMemberAndConsumes — since PartyUpdated is now
        // emitted centrally by ItemAction for any party-targeting use, not by the effect itself.)
        var party = new Party(TestCreatures.Make("Lead"));
        var bench = TestCreatures.Make("Bench", hp: 200);
        bench.Battle.Status = StatusCondition.BadPoison;
        bench.Battle.ToxicCounter = 5;
        bench.CarriedStatus = new CarriedStatus(StatusCondition.BadPoison, 0);
        bench.Attributes.ReceiveDamage(200); // faint it while badly poisoned
        party.Add(bench);

        var (p, _) = ApplyRevive(Revive50(), party, slot: 1);

        Assert.Equal(StatusCondition.None, p.Members[1].Battle.Status);
        Assert.Equal(1, p.Members[1].Battle.ToxicCounter); // escalation reset to baseline
        Assert.Null(p.Members[1].CarriedStatus); // won't re-apply on a later send-in
    }

    [Fact]
    public void ReviveAtFullPercent_RestoresFaintedMemberToFullHp()
    {
        var party = PartyWithFaintedBench(benchMaxHp: 200);
        var (p, _) = ApplyRevive(RevivePercent100(), party, slot: 1);
        Assert.Equal(200, p.Members[1].Attributes.HP);
    }

    [Fact]
    public void Revive_LeavesTheRevivedMemberBenched()
    {
        var party = PartyWithFaintedBench();
        ApplyRevive(Revive50(), party, slot: 1);
        // Reviving does not switch it in — the lead is unchanged (a send-in is the separate forced-switch path).
        Assert.Equal(0, party.LeadIndex);
        Assert.Equal("Lead", party.Lead.Name);
    }

    [Fact]
    public void Revive_OnANonFaintedMember_HasNoEffect()
    {
        var party = new Party(TestCreatures.Make("Lead"));
        party.Add(TestCreatures.Make("Bench")); // healthy
        Assert.False(CanApplyRevive(Revive50(), party, slot: 1));
    }

    [Fact]
    public void Revive_WithAnOutOfRangeSlot_HasNoEffect()
    {
        var party = PartyWithFaintedBench();
        Assert.False(CanApplyRevive(Revive50(), party, slot: 5));
        Assert.False(CanApplyRevive(Revive50(), party, slot: null));
    }

    [Fact]
    public void Revive_WithNoParty_HasNoEffect() =>
        Assert.False(CanApplyRevive(Revive50(), party: null, slot: 0));
}

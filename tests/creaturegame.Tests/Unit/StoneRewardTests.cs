using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.DB;
using creaturegame.Evolution;
using creaturegame.Tests.TestSupport;

namespace creaturegame.Tests.Unit;

/// <summary>A picked <see cref="StoneRewardOption"/>: target picker, forced evolution, revive and decline.</summary>
public class StoneRewardTests
{
    private const int FireStone = 82;

    private static readonly PokemonEvolution[] Edges =
    [
        new()
        {
            FromSpeciesId = 37,
            ToSpeciesId = 38,
            Trigger = EvolutionTrigger.Stone,
            StoneItemId = FireStone,
        },
    ];

    private static readonly PokemonSpecies Ninetales = new()
    {
        Id = 38,
        Name = "ninetales",
        BaseHP = 73,
        BaseAttack = 76,
        BaseDefense = 75,
        BaseSpecial = 100,
        BaseSpeed = 100,
        Type1 = DamageType.Fire,
    };

    private static Creature Member(string name, int speciesId)
    {
        var member = new Creature(name)
        {
            SpeciesId = speciesId,
            Level = 5,
            BaseHP = 38,
            BaseAttack = 41,
            BaseDefense = 40,
            BaseSpecial = 65,
            BaseSpeed = 65,
        };
        member.CalculateStats();
        return member;
    }

    private static Task<EvolutionOutcome?> Resolve(
        Creature member,
        EvolutionContext trigger,
        bool revivesFainted
    )
    {
        var rules = Gen1EvolutionRules.Instance;
        EvolutionOutcome? outcome = rules.CheckEvolution(member, trigger, Edges) is null
            ? null
            : new EvolutionOutcome(
                Ninetales,
                [new LearnsetMove(5, new Attack { Id = 98, Name = "quick-attack" })],
                rules.CanBeCancelled(trigger),
                revivesFainted
            );
        return Task.FromResult(outcome);
    }

    private static async Task<RecordingEmitter> UseStoneAsync(
        ScriptedInput input,
        params Creature[] members
    ) => await UseStoneAsync(input, Gen1EvolutionRules.Instance.EvolvingRevivesFainted, members);

    private static async Task<RecordingEmitter> UseStoneAsync(
        ScriptedInput input,
        bool revivesFainted,
        params Creature[] members
    )
    {
        var state = new RunState(members[0]);
        foreach (var extra in members.Skip(1))
            state.Party.Add(extra);
        var emitter = new RecordingEmitter();
        var stone = new StoneRewardOption(
            FireStone,
            "fire-stone",
            members.Select(m => m.SpeciesId == 37).ToList()
        );
        await RewardResolution.OfferAndApplyAsync(
            new RewardChoice([stone]),
            "Battle",
            wallet: null,
            playerBag: null,
            new RunContext(
                state,
                emitter,
                input,
                new SeededRandomSource(1),
                (m, t) => Resolve(m, t, revivesFainted)
            )
        );
        return emitter;
    }

    [Fact]
    public async Task PickedStone_EvolvesTheTargetAtOnce_WithNoCancelPrompt()
    {
        var bulbasaur = Member("BULBASAUR", 1);
        var vulpix = Member("VULPIX", 37);

        var emitter = await UseStoneAsync(new ScriptedInput(), bulbasaur, vulpix);

        Assert.Equal((38, "NINETALES", 1), (vulpix.SpeciesId, vulpix.Name, bulbasaur.SpeciesId));
        Assert.Empty(emitter.Of<EvolutionOffered>());
        Assert.Empty(emitter.Of<EvolutionCancelled>());
        Assert.Equal(
            "fire-stone",
            Assert.Single(Assert.Single(emitter.Of<RewardGranted>()).ItemNames)
        );
        Assert.Equal(
            [false, true],
            Assert.Single(emitter.Of<StoneTargetRequired>()).Candidates.Select(c => c.Able)
        );

        var order = emitter.Events.ToList();
        int started = order.FindIndex(e => e is EvolutionStarted);
        int evolved = order.FindIndex(e => e is CreatureEvolved);
        int learned = order.FindIndex(e => e is MoveLearned { MoveName: "quick-attack" });
        int repainted = order.FindIndex(e => e is PartyUpdated);
        Assert.True(0 <= started && started < evolved && evolved < learned && learned < repainted);
    }

    // pokered evos_moves.asm: the max-HP gain is added to current HP, with no check for 0 HP.
    [Fact]
    public async Task PickedStone_OnAFaintedMember_RevivesItWithTheMaxHpGain()
    {
        var vulpix = Member("VULPIX", 37);
        int oldMax = vulpix.Attributes.MaxHP;
        vulpix.Attributes.HP = 0;

        await UseStoneAsync(new ScriptedInput(), vulpix);

        Assert.True(vulpix.Attributes.MaxHP > oldMax);
        Assert.Equal(vulpix.Attributes.MaxHP - oldMax, vulpix.Attributes.HP);
        Assert.True(vulpix.IsAlive());
    }

    [Fact]
    public async Task PickedStone_WhereTheRulesDoNotRevive_LeavesAFaintedMemberFainted()
    {
        var vulpix = Member("VULPIX", 37);
        vulpix.Attributes.HP = 0;

        await UseStoneAsync(new ScriptedInput(), revivesFainted: false, vulpix);

        Assert.Equal(38, vulpix.SpeciesId);
        Assert.Equal(0, vulpix.Attributes.HP);
    }

    [Theory]
    [InlineData(null)] // declined
    [InlineData(0)] // not able
    [InlineData(9)] // out of range
    public async Task PickedStone_WithoutAnAbleTarget_EvolvesNobody(int? slot)
    {
        var bulbasaur = Member("BULBASAUR", 1);
        var vulpix = Member("VULPIX", 37);

        var emitter = await UseStoneAsync(
            new ScriptedInput().UsesStoneOnSlot(slot),
            bulbasaur,
            vulpix
        );

        Assert.Equal((1, 37), (bulbasaur.SpeciesId, vulpix.SpeciesId));
        Assert.Empty(emitter.Of<EvolutionStarted>());
        Assert.Empty(emitter.Of<CreatureEvolved>());
    }
}

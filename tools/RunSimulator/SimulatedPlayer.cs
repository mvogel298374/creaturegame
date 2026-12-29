using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Items;

namespace RunSimulator;

/// <summary>A simple player (docs/ENCOUNTER_DESIGN.md §9).</summary>
internal sealed class SimulatedPlayer(
    IReadOnlyList<Item> items,
    Bag bag,
    Party party,
    IRandomSource rng,
    ITypeChart typeChart
) : IBattleInput
{
    private const double HealBelow = 0.35;
    private const int MaxTurnsPerBattle = 1000;

    private readonly AiBattleInput _moves = new(new Gen1TrainerAi(rng: rng, intelligence: 1.0));
    private Creature? _foe;
    private int _turns;

    public Task<PokemonAttack> ChooseMoveAsync(TurnContext context) =>
        _moves.ChooseMoveAsync(context);

    public async Task<TurnChoice> ChooseTurnActionAsync(TurnContext context)
    {
        if (!ReferenceEquals(_foe, context.Defender))
            (_foe, _turns) = (context.Defender, 0);
        if (++_turns > MaxTurnsPerBattle)
            throw new StuckBattleException(
                $"{Describe(context.Attacker)} against {Describe(context.Defender)}"
            );

        if (BestHit(context.Attacker, _foe!.Type1, _foe.Type2) <= 0 && BenchedAnswer() is { } index)
            return new SwitchTurnChoice(index);
        if (PickItem(context.Attacker) is { } item)
            return new ItemTurnChoice(item);
        return context.Attacker.CanSelectAnyMove(context.Rules)
            ? new MoveTurnChoice(await ChooseMoveAsync(context))
            : StruggleTurnChoice.Instance;
    }

    private static string Describe(Creature c) =>
        $"{c.Name} L{c.Level} {c.Attributes.HP}/{c.Attributes.MaxHP} HP ({string.Join(", ", c.MoveSet.Select(m => $"{m.Base.Name} {m.PowerPointsCurrent}"))})";

    private int? BenchedAnswer() =>
        Enumerable
            .Range(0, party.Count)
            .Where(i =>
                i != party.LeadIndex && party.Members[i].IsAlive() && Matchup(party.Members[i]) > 0
            )
            .OrderByDescending(i => Matchup(party.Members[i]))
            .Select(i => (int?)i)
            .FirstOrDefault();

    private Item? PickItem(Creature user)
    {
        int missing = user.Attributes.MaxHP - user.Attributes.HP;
        if (user.Attributes.HP < user.Attributes.MaxHP * HealBelow)
        {
            var heals = Held(ItemCategory.Healing).OrderBy(HealValue).ToList();
            return heals.FirstOrDefault(i => HealValue(i) >= missing) ?? heals.LastOrDefault();
        }
        return user.Battle.Status == StatusCondition.None
            ? null
            : Held(ItemCategory.StatusCure)
                .FirstOrDefault(i => i.CuresAllStatus || i.CuredStatus == user.Battle.Status);
    }

    private IEnumerable<Item> Held(ItemCategory category) =>
        items.Where(i => i.Category == category && bag.Has(i.Id)).OrderBy(i => i.Id);

    private static int HealValue(Item item) =>
        item.HealsAllHp ? int.MaxValue : item.HealAmount ?? 0;

    public Task<int?> ChooseMoveToForgetAsync(MoveReplacementContext context)
    {
        var known = context.Learner.MoveSet;
        double newScore = Score(context.NewMove, context.Learner);
        int weakest = Enumerable
            .Range(0, known.Count)
            .MinBy(i => Score(known[i].Base, context.Learner));
        return Task.FromResult<int?>(
            newScore > Score(known[weakest].Base, context.Learner) ? weakest : null
        );
    }

    private static double Score(Attack move, Creature user) =>
        LearnsetMoveSelector.MoveScore(move, user.Type1 ?? DamageType.Normal, user.Type2)
        * (move.NeverMisses ? 1.0 : move.Accuracy / 100.0);

    public Task<string> ChooseBiomeAsync(BiomeChoiceContext context) =>
        Task.FromResult(PickByTypes(context.Options, o => o.Types).Id);

    public Spot PickSpot(IReadOnlyList<Spot> offered) => PickByTypes(offered, s => s.Types);

    private T PickByTypes<T>(IReadOnlyList<T> offered, Func<T, IReadOnlyList<DamageType>> types) =>
        offered
            .OrderByDescending(o => types(o).Average(type => BestHit(party.Lead, type, null)))
            .ThenBy(_ => rng.Next(1000))
            .First();

    public Task<int> ChooseRewardAsync(RewardChoiceContext context) =>
        Task.FromResult(
            Enumerable.Range(0, context.Options.Count).MaxBy(i => Worth(context.Options[i]))
        );

    private int Worth(RewardOption option) =>
        option switch
        {
            StoneRewardOption => 5,
            ItemRewardOption i when CategoryOf(i.ItemId) == ItemCategory.Healing => 4,
            HealRewardOption => 3,
            MoveTeachRewardOption => 2,
            GoldRewardOption => 1,
            _ => 0,
        };

    private ItemCategory CategoryOf(int itemId) => items.First(i => i.Id == itemId).Category;

    public Task<ShopAction> ChooseShopActionAsync(ShopContext context)
    {
        int best = Enumerable
            .Range(0, context.Items.Count)
            .Where(i =>
                context.Items[i].Price <= context.Balance
                && CategoryOf(context.Items[i].ItemId) == ItemCategory.Healing
                && !bag.IsFull(context.Items[i].ItemId)
            )
            .OrderBy(i => context.Items[i].Price)
            .FirstOrDefault(-1);
        return Task.FromResult<ShopAction>(best < 0 ? LeaveShop.Instance : new BuyShopItem(best));
    }

    public Task<AcquisitionDecision> ChooseAcquisitionAsync(AcquisitionContext context) =>
        Task.FromResult(
            context.Party.IsFull ? AcquisitionDecision.Decline : AcquisitionDecision.Add()
        );

    public Task<int> ChooseLeadAsync(LeadChoiceContext context) =>
        Task.FromResult(
            Enumerable
                .Range(0, context.Party.Count)
                .MaxBy(i =>
                    context.Party.Members[i].Level * 1000 + BaseStats(context.Party.Members[i])
                )
        );

    public Task<int> ChooseSwitchInAsync(SwitchInContext context) =>
        Task.FromResult(
            Enumerable
                .Range(0, context.Party.Count)
                .Where(i => context.Party.Members[i].IsAlive())
                .MaxBy(i => Matchup(context.Party.Members[i]))
        );

    private double Matchup(Creature member) =>
        member.Level * (_foe is null ? 1.0 : BestHit(member, _foe.Type1, _foe.Type2));

    private double BestHit(Creature member, DamageType? type1, DamageType? type2) =>
        member
            .MoveSet.Where(m => m.Base.BaseDamage > 0 && m.PowerPointsCurrent > 0)
            .Select(m =>
                DamageCalculator.GetTypeEffectiveness(m.Base.DamageType, type1, type2, typeChart)
            )
            .DefaultIfEmpty(0)
            .Max();

    private static int BaseStats(Creature c) =>
        c.BaseHP + c.BaseAttack + c.BaseDefense + c.BaseSpecial + c.BaseSpeed;
}

internal sealed class StuckBattleException(string message) : Exception(message);
